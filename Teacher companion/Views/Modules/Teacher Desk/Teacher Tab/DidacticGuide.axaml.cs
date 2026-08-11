using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Teacher_companion.ViewModels;

namespace Teacher_companion;

public partial class DidacticGuide : Window
{
    public DidacticGuide()
    {
        InitializeComponent();

        DataContextChanged += (s, e) =>
        {
            if (DataContext is DidacticGuideViewModel vm)
            {
                vm.PropertyChanged += (sender, args) =>
                {
                    if (args.PropertyName == nameof(DidacticGuideViewModel.CurrentPageBitmap))
                    {
                        // Reset scroll position to top-left when page changes
                        PageScrollViewer.Offset = new Vector(0, 0);
                    }
                };
            }
        };
    }
}