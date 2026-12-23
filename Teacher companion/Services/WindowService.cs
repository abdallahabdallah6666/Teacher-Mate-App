using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Interactivity;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Teacher_companion.ViewModels;
using Teacher_companion.Views;
using Teacher_companion.Views.Modules;
using Teacher_companion.Views.Modules.Extra;

namespace Teacher_companion.Services
{
	/// <summary>
	/// Optional interface for ViewModels requiring asynchronous startup logic upon window creation.
	/// </summary>
	public interface IAsyncInitializable
	{
		Task InitializeAsync();
	}

	public class WindowService : IWindowService
	{
		private readonly Dictionary<Type, Func<Window>> _windowFactories;
		private readonly IServiceProvider? _serviceProvider;
		private readonly IErrorOverlayService _errorOverlayService;

		public WindowService(
			IServiceProvider? serviceProvider = null,
			IErrorOverlayService? errorOverlayService = null)
		{
			_serviceProvider = serviceProvider;
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;

			_windowFactories = new Dictionary<Type, Func<Window>>
			{
				{ typeof(SettingsHubViewModel), () => new SettingsHubWindow() },
				{ typeof(TeacherDeskViewModel), () => new TeacherDeskWindow() },
				{ typeof(AccountSettingsViewModel), () => new AccountSettingsWindow() },
				{ typeof(SecuritySettingsViewModel), () => new SecuritySettingsWindow() },
				{ typeof(StorageSettingsViewModel), () => new StorageSettingsWindow() },
				{ typeof(ClassSelectionViewModel), () => new ClassSelectionWindow() },
				{ typeof(PupilClassDataViewModel), () => new PupilClassDataWindow() },
				{ typeof(LaunchViewModel), () => new LaunchWindow() },
				{ typeof(GeneralSettingsViewModel), () => new GeneralSettingsWindow() },
				{ typeof(DataManagementSettingsViewModel), () => new DataManagementSettingsWindow() },
				{ typeof(PlannerViewModel), () => new Planner() },
				{ typeof(SchoolTextBooksViewModel), () => new SchoolTextBooks() },
				{ typeof(MarksEntryViewModel), () => new MarksEntryWindow() },
				{ typeof(RollCallViewModel), () => new RollCallWindow() },
				{ typeof(TeachingCardsViewModel), () => new TeachingCardsWindow() },
				{ typeof(AcademicCalendarSetupViewModel), () => new AcademicCalendarSetup() },
				{ typeof(SyllabusSettingsViewModel), () => new SyllabusSettingsWindow() },
				{ typeof(ResourceSettingsViewModel), () => new ResourceSettingsWindow() },
				{ typeof(LessonsViewModel), () => new Lessons() },
				{ typeof(WorksheetStudioViewModel), () => new WorksheetStudioView() },
				{ typeof(ExamCreatorViewModel), () => new ExamCreatorView() },
				{ typeof(ActivitiesViewModel), () => new Activities() },
				{ typeof(ExtraHubViewModel), () => new ExtraHubWindow() },
				{ typeof(CreditsViewModel), () => new CreditsWindow() },
				{ typeof(AssistantAIViewModel), () => new AssistantAIWindow() },
				{ typeof(UserGuideViewModel), () => new UserGuideWindow() },
				{ typeof(GalleryViewModel), () => new GalleryWindow() },
				{ typeof(LicenseScreenViewModel), () => new LicenseScreen() },
				{ typeof(SeatsPlanViewModel), () => new SeatsPlanWindow() }
			};
		}

		public void OpenWindow<T>() where T : class
		{
			var viewModelType = typeof(T);

			if (!_windowFactories.TryGetValue(viewModelType, out var factory))
			{
				var ex = new NotSupportedException($"Window for ViewModel type '{viewModelType.Name}' is not registered.");
				Debug.WriteLine($"[WindowService] {ex.Message}");
				_errorOverlayService.ShowNotice(
					$"Cannot open '{viewModelType.Name}' because its window is not registered.",
					details: ex.ToString(),
					title: "Navigation Error");
				throw ex;
			}

			try
			{
				Window newWindow = factory();

				// Instantiate ViewModel via DI if available, falling back to Activator
				object? viewModel = _serviceProvider?.GetService(viewModelType)
					?? CreateViewModelInstance(viewModelType);

				newWindow.DataContext = viewModel;

				AttachActivityHooks(newWindow);

				newWindow.Show();

				// Polymorphic async initialization check (eliminates type-checking branches)
				if (viewModel is IAsyncInitializable initializable)
				{
					_ = ObserveInitializationAsync(initializable, viewModelType);
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[WindowService] Failed to open '{viewModelType.Name}': {ex.Message}");
				_errorOverlayService.ShowNotice(
					$"Could not open {viewModelType.Name}.",
					details: ex.ToString(),
					title: "Window Error");
				throw;
			}
		}

		public void CloseCurrentWindow(object currentViewModel)
		{
			if (currentViewModel == null) return;

			try
			{
				if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
				{
					foreach (var window in desktop.Windows)
					{
						if (ReferenceEquals(window.DataContext, currentViewModel))
						{
							window.Close();
							break;
						}
					}
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[WindowService] Failed to close window: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not close the current window cleanly.",
					details: ex.ToString(),
					title: "Window Notice");
			}
		}

		private async Task ObserveInitializationAsync(IAsyncInitializable initializable, Type viewModelType)
		{
			try
			{
				await initializable.InitializeAsync().ConfigureAwait(false);
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[WindowService] Async init failed for '{viewModelType.Name}': {ex.Message}");
				_errorOverlayService.ShowNotice(
					$"Failed to finish initializing {viewModelType.Name}.",
					details: ex.ToString(),
					title: "Initialization Error");
			}
		}

		private object CreateViewModelInstance(Type viewModelType)
		{
			// Prefer (IWindowService, IErrorOverlayService) when available
			var twoArgCtor = viewModelType.GetConstructor(
				new[] { typeof(IWindowService), typeof(IErrorOverlayService) });

			if (twoArgCtor != null)
			{
				return twoArgCtor.Invoke(new object[] { this, _errorOverlayService });
			}

			// Fallback to (IWindowService) for ViewModels without overlay injection
			var oneArgCtor = viewModelType.GetConstructor(new[] { typeof(IWindowService) });
			if (oneArgCtor != null)
			{
				return oneArgCtor.Invoke(new object[] { this });
			}

			try
			{
				return Activator.CreateInstance(viewModelType, this, _errorOverlayService)
					?? throw new InvalidOperationException($"Failed to create an instance of {viewModelType.Name}.");
			}
			catch (MissingMethodException ex)
			{
				throw new InvalidOperationException(
					$"ViewModel '{viewModelType.Name}' does not have a compatible constructor accepting '{nameof(IWindowService)}' (and optional '{nameof(IErrorOverlayService)}').",
					ex);
			}
		}

		private static void AttachActivityHooks(Window window)
		{
			window.AddHandler(InputElement.PointerMovedEvent,
				(s, e) => App.AutoLockService.ResetActivity(), RoutingStrategies.Bubble, handledEventsToo: true);

			window.AddHandler(InputElement.KeyDownEvent,
				(s, e) => App.AutoLockService.ResetActivity(), RoutingStrategies.Bubble, handledEventsToo: true);
		}
	}
}