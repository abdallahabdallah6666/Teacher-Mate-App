using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using Teacher_companion.ViewModels;

public partial class CheckableCurriculumNodeViewModel : ObservableObject
{
	private bool? _isChecked = false;
	private bool _isUpdatingParentOrChildren = false;

	public CurriculumNodeViewModel OriginalNode { get; }

	public string Title => OriginalNode.Title;
	public int SessionId => OriginalNode.SessionId;
	public bool IsSession => OriginalNode.IsSession;

	public CheckableCurriculumNodeViewModel? Parent { get; set; }
	public ObservableCollection<CheckableCurriculumNodeViewModel> Children { get; } = new();

	public Action<int>? OnSessionChecked { get; set; }

	public CheckableCurriculumNodeViewModel(CurriculumNodeViewModel originalNode, CheckableCurriculumNodeViewModel? parent = null)
	{
		OriginalNode = originalNode;
		Parent = parent;

		foreach (var child in originalNode.Children)
		{
			Children.Add(new CheckableCurriculumNodeViewModel(child, this));
		}
	}

	public bool? IsChecked
	{
		get => _isChecked;
		set => SetIsChecked(value, updateParent: true, updateChildren: true);
	}

	private void SetIsChecked(bool? value, bool updateParent, bool updateChildren)
	{
		if (_isChecked == value || _isUpdatingParentOrChildren)
			return;

		_isUpdatingParentOrChildren = true;

		try
		{
			bool? oldValue = _isChecked;
			_isChecked = value;
			OnPropertyChanged(nameof(IsChecked));

			// 1. Cascade down to children
			if (updateChildren && value.HasValue)
			{
				foreach (var child in Children)
				{
					child.SetIsChecked(value.Value, updateParent: false, updateChildren: true);
				}
			}

			// 2. Propagate up to parent
			if (updateParent)
			{
				Parent?.UpdateParentCheckState();
			}

			// 3. Trigger callback only when state becomes true (prevent duplicates)
			if (value == true && oldValue != true && IsSession && SessionId > 0)
			{
				OnSessionChecked?.Invoke(SessionId);
			}
		}
		finally
		{
			_isUpdatingParentOrChildren = false;
		}
	}

	private void UpdateParentCheckState()
	{
		if (Children.Count == 0)
			return;

		bool allChecked = Children.All(c => c.IsChecked == true);
		bool allUnchecked = Children.All(c => c.IsChecked == false);

		bool? targetState = allChecked ? true : allUnchecked ? false : null;

		// Set state for parent, but do NOT push back down to children
		SetIsChecked(targetState, updateParent: true, updateChildren: false);
	}
}