using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Interactivity;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Teacher_companion.ViewModels;
using Teacher_companion.Views;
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

        public WindowService(IServiceProvider? serviceProvider = null)
        {
            _serviceProvider = serviceProvider;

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
                { typeof(DidacticGuideViewModel), () => new DidacticGuide() },
                { typeof(SchoolTextBooksViewModel), () => new SchoolTextBooks() },
                { typeof(MarksEntryViewModel), () => new MarksEntryWindow() },
                { typeof(RollCallViewModel), () => new RollCallWindow() },
                { typeof(TeachingCardsViewModel), () => new TeachingCardsWindow() },
                { typeof(AssessmentViewModel), () => new AssessmentWindow() },
                { typeof(AcademicCalendarSetupViewModel), () => new AcademicCalendarSetup() },
                { typeof(SyllabusSettingsViewModel), () => new SyllabusSettingsWindow() },
                { typeof(ResourceSettingsViewModel), () => new ResourceSettingsWindow() },
                { typeof(LessonsViewModel), () => new Lessons() },
                { typeof(WorksheetStudioViewModel), () => new WorksheetStudioView() },
                { typeof(ExamCreatorViewModel), () => new ExamCreator() },
                { typeof(ActivitiesViewModel), () => new Activities() },
                { typeof(AnnualDistribution3APViewModel), () => new Planner() },
                { typeof(AnnualDistribution4APViewModel), () => new Planner() },
                { typeof(AnnualDistribution5APViewModel), () => new Planner() },
                { typeof(ExtraHubViewModel), () => new ExtraHubWindow() },
                { typeof(CreditsViewModel), () => new CreditsWindow() },
                { typeof(AssistantAIViewModel), () => new AssistantAIWindow() },
                { typeof(UserGuideViewModel), () => new UserGuideWindow() },
                { typeof(SeatsPlanViewModel), () => new SeatsPlanWindow() }
            };
        }

        public void OpenWindow<T>() where T : class
        {
            var viewModelType = typeof(T);

            if (!_windowFactories.TryGetValue(viewModelType, out var factory))
            {
                throw new NotSupportedException($"Window for ViewModel type '{viewModelType.Name}' is not registered.");
            }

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
                _ = initializable.InitializeAsync();
            }
        }

        public void CloseCurrentWindow(object currentViewModel)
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

        private object CreateViewModelInstance(Type viewModelType)
        {
            try
            {
                return Activator.CreateInstance(viewModelType, this)
                    ?? throw new InvalidOperationException($"Failed to create an instance of {viewModelType.Name}.");
            }
            catch (MissingMethodException ex)
            {
                throw new InvalidOperationException(
                    $"ViewModel '{viewModelType.Name}' does not have a constructor accepting '{nameof(IWindowService)}'.", ex);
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