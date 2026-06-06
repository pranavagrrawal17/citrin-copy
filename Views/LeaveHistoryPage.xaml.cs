using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;

namespace Citrine.Maui.Views
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class LeaveHistoryPage : ContentPage
    {
        public LeaveHistoryPage()
        {
            InitializeComponent();
            // Resolve viewmodel via DI container
            BindingContext = App.Current.Services.GetService<ViewModels.LeaveHistoryViewModel>();
        }
    }
}
