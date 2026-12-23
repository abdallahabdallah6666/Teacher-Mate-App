using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace Teacher_companion.Services
{
	/// <summary>
	/// Event arguments containing options and completion state for wizard UI handlers.
	/// </summary>
	public class WizardRequestEventArgs : EventArgs
	{
		public object? Options { get; }
		public TaskCompletionSource<string?> TaskCompletionSource { get; }

		public WizardRequestEventArgs(object? options, TaskCompletionSource<string?> taskCompletionSource)
		{
			Options = options;
			TaskCompletionSource = taskCompletionSource;
		}
	}

	public class WizardService : IWizardService
	{
		private readonly IErrorOverlayService _errorOverlayService;

		public WizardService(IErrorOverlayService? errorOverlayService = null)
		{
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
		}

		public event EventHandler<WizardRequestEventArgs>? OnShowRequested;

		public Task<string?> ShowWizardAsync(object? options = null)
		{
			var handler = OnShowRequested;

			// Prevent hanging await call if no UI subscriber is listening to the event
			if (handler == null)
			{
				return Task.FromResult<string?>(null);
			}

			// RunContinuationsAsynchronously prevents thread/UI context deadlocks when resolving the task
			var tcs = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
			var args = new WizardRequestEventArgs(options, tcs);

			try
			{
				handler.Invoke(this, args);
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[WizardService] OnShowRequested handler failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not open the wizard dialog.",
					details: ex.ToString(),
					title: "Wizard Error");
				tcs.TrySetException(ex);
			}

			return tcs.Task;
		}

		/// <summary>
		/// Strongly-typed helper overload for typed wizard options.
		/// </summary>
		public Task<string?> ShowWizardAsync<TOptions>(TOptions options) where TOptions : notnull
		{
			return ShowWizardAsync((object?)options);
		}
	}
}