using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
	public class ViewModelBase : ObservableObject
	{
		protected IErrorOverlayService ErrorOverlay { get; }

		public ViewModelBase(IErrorOverlayService? errorOverlayService = null)
		{
			ErrorOverlay = errorOverlayService ?? ErrorOverlayService.Instance;
		}

		// ==========================================
		// EXISTING METHODS (Kept for backwards compatibility)
		// Zero changes needed in child ViewModels calling these!
		// ==========================================

		protected async Task RunDbAsync(Action<AppDbContext> dbAction)
		{
			await Task.Run(() =>
			{
				using var db = new AppDbContext();
				dbAction(db);
			});
		}

		protected async Task<T> RunDbAsync<T>(Func<AppDbContext, T> dbFunc)
		{
			return await Task.Run(() =>
			{
				using var db = new AppDbContext();
				return dbFunc(db);
			});
		}

		// ==========================================
		// NEW OPTIONAL OVERLOADS (For native EF Core async calls)
		// Use these when writing new features or refactoring later.
		// ==========================================

		protected async Task RunDbAsync(Func<AppDbContext, Task> dbAction)
		{
			await using var db = new AppDbContext();
			await dbAction(db);
		}

		protected async Task<T> RunDbAsync<T>(Func<AppDbContext, Task<T>> dbFunc)
		{
			await using var db = new AppDbContext();
			return await dbFunc(db);
		}

		// ==========================================
		// ERROR OVERLAY & RETRY HELPERS
		// ==========================================

		protected Task<bool> RunDbWithRetryAsync(
			Func<AppDbContext, Task> dbAction,
			string userMessage)
		{
			return ErrorOverlay.RunWithBlockingRetryAsync(
				operation: () => RunDbAsync(dbAction),
				userMessage: userMessage);
		}

		protected async Task<(bool Ok, T Value)> RunDbWithRetryAsync<T>(
			Func<AppDbContext, Task<T>> dbFunc,
			string userMessage,
			T defaultValue = default!)
		{
			T result = defaultValue;

			bool ok = await ErrorOverlay.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					result = await RunDbAsync(dbFunc);
				},
				userMessage: userMessage);

			return (ok, result);
		}

		protected void ShowNotice(string message, string? details = null, string title = "Notice")
		{
			ErrorOverlay.ShowNotice(message, details, title);
		}

		protected bool TryRunUi(Action action, string userMessage, string title = "Action Error", string? logPrefix = null)
		{
			try
			{
				action();
				return true;
			}
			catch (Exception ex)
			{
				if (!string.IsNullOrWhiteSpace(logPrefix))
				{
					Debug.WriteLine($"[{logPrefix}] {userMessage}: {ex.Message}");
				}

				ErrorOverlay.ShowNotice(userMessage, details: ex.ToString(), title: title);
				return false;
			}
		}
	}
}