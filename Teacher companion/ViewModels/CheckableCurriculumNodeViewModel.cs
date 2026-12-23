using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using Teacher_companion.Services;
using Teacher_companion.ViewModels;

public partial class CheckableCurriculumNodeViewModel : ObservableObject
{
	private readonly IErrorOverlayService _errorOverlayService;
	private bool? _isChecked = false;
	private bool _isUpdatingParentOrChildren = false;

	public CurriculumNodeViewModel OriginalNode { get; }

	public string Title => OriginalNode.Title;
	public int SessionId => OriginalNode.SessionId;
	public bool IsSession => OriginalNode.IsSession;

	public CheckableCurriculumNodeViewModel? Parent { get; set; }
	public ObservableCollection<CheckableCurriculumNodeViewModel> Children { get; } = new();

	public Action<int>? OnSessionChecked { get; set; }

	public CheckableCurriculumNodeViewModel(
		CurriculumNodeViewModel originalNode,
		CheckableCurriculumNodeViewModel? parent = null,
		IErrorOverlayService? errorOverlayService = null)
	{
		_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
		OriginalNode = originalNode;
		Parent = parent;

		foreach (var child in originalNode.Children)
		{
			Children.Add(new CheckableCurriculumNodeViewModel(child, this, _errorOverlayService));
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
				try
				{
					OnSessionChecked?.Invoke(SessionId);
				}
				catch (Exception ex)
				{
					Debug.WriteLine($"[CheckableCurriculumNodeViewModel] OnSessionChecked error: {ex.Message}");
					_errorOverlayService.ShowNotice(
						"Could not process the checked curriculum session.",
						details: ex.Message,
						title: "Curriculum Update Notice");
				}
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