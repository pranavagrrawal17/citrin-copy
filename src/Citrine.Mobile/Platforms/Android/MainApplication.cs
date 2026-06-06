using Android.App;
using Android.Runtime;

namespace Citrine.Mobile;

[Application(UsesCleartextTraffic = true)]
public class MainApplication : MauiApplication
{
	public MainApplication(IntPtr handle, JniHandleOwnership ownership)
		: base(handle, ownership)
	{
	}

	protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    public override void OnCreate()
    {
        base.OnCreate();
        
        try
        {
            var options = new Firebase.FirebaseOptions.Builder()
                .SetApplicationId("1:641630688274:android:47cfedf726c1a0be84f4cb")
                .SetApiKey("AIzaSyDOOeC9BOOtUgS0-LpiRUpv1TXLqJH9lWI")
                .SetProjectId("citrine-enterprise")
                .SetGcmSenderId("641630688274")
                .Build();

            Firebase.FirebaseApp.InitializeApp(this, options);
        }
        catch (System.Exception ex)
        {
            Android.Util.Log.Error("CitrineApp", "MainApp Firebase Init Error: " + ex.Message);
        }
    }
}
