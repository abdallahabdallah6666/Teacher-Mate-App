using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using System;
using System.Collections.Generic;
using Teacher_companion.Models;
using Teacher_companion.ViewModels;

namespace Teacher_companion
{
	public partial class AssessmentWindow : Window
	{
		public AssessmentWindow()
		{
			InitializeComponent();
		}

		protected override void OnOpened(EventArgs e)
		{
			base.OnOpened(e);

			if (DataContext is AssessmentViewModel vm)
			{
				vm.OnDataMatrixPopulated += Vm_OnDataMatrixPopulated;
				BuildDynamicMatrixColumns(vm);
			}
		}

		protected override void OnClosed(EventArgs e)
		{
			if (DataContext is AssessmentViewModel vm)
			{
				vm.OnDataMatrixPopulated -= Vm_OnDataMatrixPopulated;
			}
			base.OnClosed(e);
		}

		private void Vm_OnDataMatrixPopulated(object? sender, EventArgs e)
		{
			if (sender is AssessmentViewModel vm)
			{
				Avalonia.Threading.Dispatcher.UIThread.Post(() => BuildDynamicMatrixColumns(vm));
			}
		}

		private void BuildDynamicMatrixColumns(AssessmentViewModel vm)
		{
			if (AssessmentMatrix == null) return;

			// Clear old calendar dynamic date columns (leave index 0 intact)
			while (AssessmentMatrix.Columns.Count > 1)
			{
				AssessmentMatrix.Columns.RemoveAt(AssessmentMatrix.Columns.Count - 1);
			}

			// Generate columns from structural active timeline records list
			foreach (DateTime lessonDate in vm.ActiveLessonDates)
			{
				string dateKey = lessonDate.ToString("dd/MM");

				var column = new DataGridTemplateColumn
				{
					Header = dateKey,
					Width = new DataGridLength(80),

					CellTemplate = new FuncDataTemplate<CriterionScorecardRow>((row, nameScope) =>
					{
						var textBlock = new TextBlock
						{
							VerticalAlignment = VerticalAlignment.Center,
							HorizontalAlignment = HorizontalAlignment.Center
						};

						textBlock.Bind(TextBlock.TextProperty, new Binding($"GradesByDate[{dateKey}]"));
						return textBlock;
					}),

					CellEditingTemplate = new FuncDataTemplate<CriterionScorecardRow>((row, nameScope) =>
					{
						var comboBox = new ComboBox
						{
							ItemsSource = new List<string> { "A", "B", "C", "D" },
							HorizontalAlignment = HorizontalAlignment.Stretch,
							VerticalAlignment = VerticalAlignment.Center
						};

						comboBox.Bind(ComboBox.SelectedItemProperty, new Binding($"GradesByDate[{dateKey}]") { Mode = BindingMode.TwoWay });

						// Event notification captures updates for the unique (Pupil, Criterion, Date) intersection instantly
						comboBox.SelectionChanged += (sender, args) =>
						{
							if (comboBox.SelectedItem is string selectedGrade && vm.SelectedPupil != null)
							{
								vm.UpdateCriterionGhostSave(vm.SelectedPupil.Id, row.CriterionId, dateKey, selectedGrade);
							}
						};

						return comboBox;
					})
				};

				AssessmentMatrix.Columns.Add(column);
			}
		}
	}
}