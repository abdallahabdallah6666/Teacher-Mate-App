using System.Threading.Tasks;

namespace Teacher_companion.Services
{
	public interface IWizardService
	{
		Task<string?> ShowWizardAsync(object? options = null);
	}
}