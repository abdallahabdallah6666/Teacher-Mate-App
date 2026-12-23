using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Teacher_companion.Services;

public partial class CheckableCurriculumNode : ObservableObject
{
	private readonly IErrorOverlayService _errorOverlayService;

	private bool? _isChecked = false;
	private bool _isUpdatingInternally;

	public CheckableCurriculumNode(IErrorOverlayService? errorOverlayService = null)
	{
		_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
	}

	public string Title { get; set; } = string.Empty;
	public object? RawEntity { get; set; }
	public CheckableCurriculumNode? Parent { get; set; }
	public ObservableCollection<CheckableCurriculumNode> Children { get; } = new();

	public bool? IsChecked
	{
		get => _isChecked;
		set
		{
			if (SetProperty(ref _isChecked, value))
			{
				if (!_isUpdatingInternally)
				{
					_isUpdatingInternally = true;

					// Push state DOWN to all descendants
					if (value.HasValue)
					{
						SetChildrenChecked(value.Value);
					}

					// Push state UP to parent
					Parent?.EvaluateParentState();

					_isUpdatingInternally = false;
				}
			}
		}
	}

	private void SetChildrenChecked(bool value)
	{
		foreach (var child in Children)
		{
			child._isUpdatingInternally = true;
			child.IsChecked = value;
			child.SetChildrenChecked(value);
			child._isUpdatingInternally = false;
		}
	}

	private void EvaluateParentState()
	{
		_isUpdatingInternally = true;

		bool allChecked = Children.All(c => c.IsChecked == true);
		bool allUnchecked = Children.All(c => c.IsChecked == false);

		if (allChecked)
			IsChecked = true;
		else if (allUnchecked)
			IsChecked = false;
		else
			IsChecked = null; // Indeterminate state

		_isUpdatingInternally = false;

		// Continue cascading up the hierarchy
		Parent?.EvaluateParentState();
	}
}