namespace Teacher_companion.Services
{
	public interface IWindowService
	{
		void OpenWindow<T>() where T : class;
		void CloseCurrentWindow(object currentViewModel);
	}
}