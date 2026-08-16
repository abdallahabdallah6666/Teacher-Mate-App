using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;

namespace Teacher_companion
{
    public partial class WizardOverlay : UserControl
    {
        private int _currentStep = 1;
        private string _selectedGrade = "";
        private bool _isGradesOnly = false;
        private AppDbContext? _databaseService;
        private TaskCompletionSource<string?>? _tcs;

        public WizardOverlay()
        {
            InitializeComponent();

            if (App.WizardService is WizardService service)
            {
                service.OnShowRequested += (sender, args) =>
                {
                    // Access properties from WizardRequestEventArgs
                    _tcs = args.TaskCompletionSource;

                    // Detect if caller requested "GradesOnly" mode
                    bool gradesOnly = false;
                    var options = args.Options;

                    if (options is bool b)
                    {
                        gradesOnly = b;
                    }
                    else if (options is string s && s.Equals("GradesOnly", StringComparison.OrdinalIgnoreCase))
                    {
                        gradesOnly = true;
                    }

                    Dispatcher.UIThread.Post(() => this.StartWizard(gradesOnly));
                };
            }

            VoidOverlay.PointerPressed += (s, e) =>
            {
                if (e.Source == VoidOverlay)
                {
                    _tcs?.TrySetResult(null);
                    IsVisible = false;
                }
            };
        }

        public void InitializeService(AppDbContext databaseService) => _databaseService = databaseService;

        public void StartWizard(bool gradesOnly = false)
        {
            _databaseService = App.DbContext;

            _currentStep = 1;
            _selectedGrade = "";
            _isGradesOnly = gradesOnly;
            IsVisible = true;

            LoadStepData();
        }

        private async void LoadStepData()
        {
            if (CardsGrid == null) return;

            // Fetch data on a background thread using self-contained DbContext instances
            var items = (_currentStep == 1)
                ? await Task.Run(() =>
                {
                    using var db = new AppDbContext();
                    return db.GetAllGrades();
                })
                : await Task.Run(() =>
                {
                    using var db = new AppDbContext();
                    return db.GetClassesByGrade(_selectedGrade);
                });

            CardsGrid.ItemsSource = items;
        }

        public void OnCardClicked(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is string selectedItem)
            {
                if (_currentStep == 1)
                {
                    _selectedGrade = selectedItem;

                    // Save selected grade in singleton state
                    if (App.ClassData != null)
                    {
                        App.ClassData.SelectedGrade = _selectedGrade;
                    }

                    // If "GradesOnly" mode (e.g. Lessons), stop at Step 1
                    if (_isGradesOnly)
                    {
                        IsVisible = false;
                        _tcs?.TrySetResult(_selectedGrade);
                        return;
                    }

                    // Standard 2-step mode: proceed to class selection
                    _currentStep = 2;
                    LoadStepData();
                }
                else
                {
                    if (App.ClassData != null)
                    {
                        // Extract numeric grade safely ("Grade 3AP" or "Grade 3" -> "3")
                        string digitPart = new string(_selectedGrade.Where(char.IsDigit).ToArray());

                        if (int.TryParse(digitPart, out int targetGradeInteger))
                        {
                            using var db = new AppDbContext();
                            var classroom = db.Classrooms
                                .FirstOrDefault(c => c.Grade == targetGradeInteger && c.Name == selectedItem);

                            if (classroom != null)
                            {
                                App.ClassData.SelectedClassroomId = classroom.Id;
                                App.ClassData.FullClassroomDisplayLabel = $"{_selectedGrade} - {classroom.Name}";
                            }
                        }
                    }

                    IsVisible = false;
                    _tcs?.TrySetResult(selectedItem);
                }
            }
        }
    }
}