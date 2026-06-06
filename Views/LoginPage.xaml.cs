using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;

namespace Citrine.Maui.Views
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class LoginPage : ContentPage
    {
        public LoginPage()
        {
            InitializeComponent();
            // ViewModel resolved via DI
            BindingContext = Microsoft.Extensions.DependencyInjection.ActivatorUtilities.CreateInstance<
                ViewModels.LoginViewModel>(Microsoft.Maui.Controls.Application.Current?.Handler?.MauiContext?.Services);
        }
    }
}
