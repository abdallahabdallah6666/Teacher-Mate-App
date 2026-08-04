using System;
using System.Threading.Tasks;

namespace Teacher_companion.Services
{
	public class WizardService : IWizardService
	{
		// Changé en object? pour accepter 'IEnumerable<string>', 'bool' ou 'string'
		public event Action<object?, TaskCompletionSource<string?>>? OnShowRequested;

		public Task<string?> ShowWizardAsync(object? options = null)
		{
			var tcs = new TaskCompletionSource<string?>();
			OnShowRequested?.Invoke(options, tcs);
			return tcs.Task;
		}
	}
}