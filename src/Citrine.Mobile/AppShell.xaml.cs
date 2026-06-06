using Microsoft.Maui.Controls;
using Citrine.Mobile.Views;

namespace Citrine.Mobile;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        
        // Register transient routes not in TabBar
        Routing.RegisterRoute("AddEmployeePage", typeof(Views.AddEmployeePage));
        Routing.RegisterRoute("EmployeeDetailsPage", typeof(Views.EmployeeDetailsPage));
    }
}
