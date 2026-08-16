using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;

namespace Teacher_companion.ViewModels;

public partial class SyllabusNodeViewModel : ObservableObject
{
    public string Title { get; set; } = string.Empty;

    public int OriginalId { get; set; }

    public NodeType Type { get; set; }

    [ObservableProperty]
    private bool _isSelected = true;

    [ObservableProperty]
    private bool _isStandardForTrimestre = true;

    public ObservableCollection<SyllabusNodeViewModel> Children { get; set; } = new();

    public SyllabusNodeViewModel? Parent { get; set; }

    // Automatically propagate selection changes down to child nodes
    partial void OnIsSelectedChanged(bool value)
    {
        foreach (var child in Children)
        {
            if (child.IsSelected != value)
            {
                child.IsSelected = value;
            }
        }
    }
}

public enum NodeType
{
    Sequence,
    Section,
    Session
}