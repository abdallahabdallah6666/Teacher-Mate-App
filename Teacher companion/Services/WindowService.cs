using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Teacher_companion.Data;
using Teacher_companion.ViewModels;
using Teacher_companion.Views;

namespace Teacher_companion.Services
{
    public class WindowService : IWindowService
    {
        private readonly Dictionary<Type, Func<Window>> _windowFactories;

        public WindowService()
        {
            // Register your windows here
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
                { typeof(SeatsPlanViewModel), () => new SeatsPlanWindow() }
            };
        }

        public void OpenWindow<T>() where T : class
        {
            var viewModelType = typeof(T);

            if (_windowFactories.TryGetValue(viewModelType, out var factory))
            {
                Window newWindow = factory();

                // Create ViewModel instance dynamically
                var viewModel = Activator.CreateInstance(viewModelType, this);

                newWindow.DataContext = viewModel;

                // === GLOBAL ACTIVITY HOOKS (Resets auto-lock on any mouse move or key press) ===
                newWindow.AddHandler(InputElement.PointerMovedEvent, (sender, e) =>
                {
                    App.AutoLockService.ResetActivity();
                }, Avalonia.Interactivity.RoutingStrategies.Bubble, true);

                newWindow.AddHandler(InputElement.KeyDownEvent, (sender, e) =>
                {
                    App.AutoLockService.ResetActivity();
                }, Avalonia.Interactivity.RoutingStrategies.Bubble, true);
                // ==============================================================================

                newWindow.Show();

                // Specific initialization logic
                if (viewModel is ClassSelectionViewModel classViewModel)
                {
                    _ = classViewModel.InitializeAsync();
                }
            }
            else
            {
                throw new NotSupportedException($"Window for {viewModelType.Name} is not registered.");
            }
        }

        public void CloseCurrentWindow(object currentViewModel)
        {
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                foreach (var window in desktop.Windows)
                {
                    if (window.DataContext == currentViewModel)
                    {
                        window.Close();
                        break;
                    }
                }
            }
        }
    }
}