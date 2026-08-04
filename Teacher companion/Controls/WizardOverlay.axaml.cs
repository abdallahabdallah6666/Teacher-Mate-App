using Avalonia.Controls;
using Avalonia.Interactivity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;
using Avalonia.Threading;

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
				service.OnShowRequested += (options, tcs) => {
					_tcs = tcs;

					// Détecte automatiquement si le caller demande le mode "GradesOnly"
					bool gradesOnly = false;
					if (options is bool b)
					{
						gradesOnly = b;
					}
					else if (options is string s && s.Equals("GradesOnly", StringComparison.OrdinalIgnoreCase))
					{
						gradesOnly = true;
					}

					this.StartWizard(gradesOnly);
				};
			}

			VoidOverlay.PointerPressed += (s, e) => {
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

		private void LoadStepData()
		{
			if (_databaseService == null || CardsGrid == null) return;

			CardsGrid.ItemsSource = (_currentStep == 1)
				? _databaseService.GetAllGrades()
				: _databaseService.GetClassesByGrade(_selectedGrade);
		}

		public void OnCardClicked(object sender, RoutedEventArgs e)
		{
			if (sender is Button button && button.DataContext is string selectedItem)
			{
				if (_currentStep == 1)
				{
					_selectedGrade = selectedItem;

					// Sauvegarde le niveau sélectionné dans le singleton
					if (App.ClassData != null)
					{
						App.ClassData.SelectedGrade = _selectedGrade;
					}

					// Si c'est le mode "GradesOnly" (Lessons), on s'arrête à l'étape 1
					if (_isGradesOnly)
					{
						IsVisible = false;
						_tcs?.TrySetResult(_selectedGrade);
						return;
					}

					// Sinon, mode normal 2 étapes : passe à la sélection de la classe
					_currentStep = 2;
					LoadStepData();
				}
				else
				{
					if (_databaseService != null && App.ClassData != null)
					{
						string numberPart = _selectedGrade.Replace("Grade ", "").Trim();
						if (int.TryParse(numberPart, out int targetGradeInteger))
						{
							var classroom = _databaseService.Classrooms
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