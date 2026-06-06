using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;

namespace Citrine.Maui.Views
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class ApplyLeavePage : ContentPage
    {
        public ApplyLeavePage()
        {
            InitializeComponent();
            BindingContext = new ViewModels.ApplyLeaveViewModel(App.Current.Services.GetService<IApiService>());
        }
    }
}
