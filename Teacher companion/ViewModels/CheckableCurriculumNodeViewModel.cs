using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using Teacher_companion.ViewModels;

public partial class CheckableCurriculumNodeViewModel : ObservableObject
{
	private bool? _isChecked = false;

	// Reference to your original immutable node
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
		set
		{
			if (SetProperty(ref _isChecked, value))
			{
				// Cascade checks down to all children
				if (value.HasValue)
				{
					foreach (var child in Children)
					{
						child.SetIsCheckedFromParent(value.Value);
					}
				}

				// Propagate tri-state upward to parent
				Parent?.UpdateParentCheckState();

				// Trigger session logic if a session leaf is checked
				if (value == true && IsSession && SessionId > 0)
				{
					OnSessionChecked?.Invoke(SessionId);
				}
			}
		}
	}

	private void SetIsCheckedFromParent(bool value)
	{
		_isChecked = value;
		OnPropertyChanged(nameof(IsChecked));

		foreach (var child in Children)
		{
			child.SetIsCheckedFromParent(value);
		}

		if (value && IsSession && SessionId > 0)
		{
			OnSessionChecked?.Invoke(SessionId);
		}
	}

	private void UpdateParentCheckState()
	{
		bool allChecked = Children.All(c => c.IsChecked == true);
		bool allUnchecked = Children.All(c => c.IsChecked == false);

		if (allChecked)
			_isChecked = true;
		else if (allUnchecked)
			_isChecked = false;
		else
			_isChecked = null;

		OnPropertyChanged(nameof(IsChecked));
		Parent?.UpdateParentCheckState();
	}
}