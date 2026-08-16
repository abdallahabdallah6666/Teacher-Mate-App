using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Teacher_companion.ViewModels
{
    public partial class PDFCustomizerViewModel : ViewModelBase
    {
        [ObservableProperty]
        private string documentText = string.Empty;
    }
}