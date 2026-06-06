using Android.App;
using Android.Content.PM;
using Android.OS;

namespace Citrine.Mobile;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, Exported = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        
        try 
        {
            Plugin.Firebase.Core.Platforms.Android.CrossFirebase.Initialize(this, () => this);
        }
        catch (System.Exception ex)
        {
            Android.Util.Log.Error("CitrineApp", "MainActivity Firebase Init Error: " + ex.Message);
        }
    }
    
}
