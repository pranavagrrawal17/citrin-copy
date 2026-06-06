namespace Citrine.Mobile;

public partial class MainPage : ContentPage
{
	public MainPage()
	{
		InitializeComponent();
	}

    protected override void OnAppearing()
    {
        base.OnAppearing();
        
        MainThread.BeginInvokeOnMainThread(async () => 
        {
            try
            {
                var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
                if (status != PermissionStatus.Granted)
                {
                    await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
                }
            }
            catch
            {
                // Ignore permission request crash on startup
            }
        });
    }

    private System.Threading.CancellationTokenSource? _timeoutCts;

    private void OnNavigating(object sender, WebNavigatingEventArgs e)
    {
        LoadingIndicator.IsVisible = true;
        LoadingIndicator.IsRunning = true;

        _timeoutCts?.Cancel();
        _timeoutCts = new System.Threading.CancellationTokenSource();
        var token = _timeoutCts.Token;

        Task.Delay(10000, token).ContinueWith(t =>
        {
            if (!t.IsCanceled)
            {
                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    if (LoadingIndicator.IsRunning)
                    {
                        LoadingIndicator.IsRunning = false;
                        LoadingIndicator.IsVisible = false;

                        await DisplayAlert("Timeout", 
                            $"Connection to {e.Url} timed out after 10 seconds. Please check if the company server is online or if you need VPN/Wi-Fi configuration.", 
                            "Retry");
                        
                        MainWebView.Reload();
                    }
                });
            }
        });
    }

    private void OnNavigated(object sender, WebNavigatedEventArgs e)
    {
        _timeoutCts?.Cancel();
        LoadingIndicator.IsRunning = false;
        LoadingIndicator.IsVisible = false;

        if (e.Result != WebNavigationResult.Success)
        {
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                await DisplayAlert("Connection Failed", 
                    $"Unable to reach the server at {e.Url}.\n\nPlease ensure your device has internet access and the company server is active and reachable.", 
                    "Retry");
                
                // Reload the WebView when they click Retry
                MainWebView.Reload();
            });
        }
    }
}

#if ANDROID
public class CustomWebChromeClient : Android.Webkit.WebChromeClient
{
    public override void OnGeolocationPermissionsShowPrompt(string origin, Android.Webkit.GeolocationPermissions.ICallback callback)
    {
        callback.Invoke(origin, true, false);
    }
}
#endif
