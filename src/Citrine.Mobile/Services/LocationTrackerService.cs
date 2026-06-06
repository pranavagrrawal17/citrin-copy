using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Devices.Sensors;
using Citrine.Shared.Models;

namespace Citrine.Mobile.Services;

public class LocationTrackerService : ILocationTrackerService
{
    private readonly IApiService _apiService;
    private HubConnection? _hubConnection;
    private CancellationTokenSource? _cts;
    private bool _isTracking;

    private static readonly string HubUrl = "http://192.168.29.36:5050/hubs/location";

    public bool IsTracking => _isTracking;

    public LocationTrackerService(IApiService apiService)
    {
        _apiService = apiService;
    }

    public async Task StartTrackingAsync()
    {
        if (_isTracking) return;

        try
        {
            // Build SignalR Hub Connection
            _hubConnection = new HubConnectionBuilder()
                .WithUrl(HubUrl, options =>
                {
                    options.AccessTokenProvider = () => Task.FromResult<string?>(_apiService.AuthToken);
                })
                .WithAutomaticReconnect()
                .Build();

            await _hubConnection.StartAsync();

            _cts = new CancellationTokenSource();
            _isTracking = true;

            // Start periodic tracking loop
            _ = Task.Run(() => TrackingLoopAsync(_cts.Token));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to start location hub connection: {ex.Message}");
            _isTracking = false;
        }
    }

    public async Task StopTrackingAsync()
    {
        if (!_isTracking) return;

        try
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;

            if (_hubConnection != null)
            {
                await _hubConnection.StopAsync();
                await _hubConnection.DisposeAsync();
                _hubConnection = null;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error stopping location tracker: {ex.Message}");
        }
        finally
        {
            _isTracking = false;
        }
    }

    private async Task TrackingLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                // Request fine location
                var request = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10));
                var location = await Geolocation.Default.GetLocationAsync(request, token);

                if (location != null && _hubConnection != null && _hubConnection.State == HubConnectionState.Connected)
                {
                    var publishDto = new LocationPublishDto
                    {
                        Latitude = location.Latitude,
                        Longitude = location.Longitude,
                        Speed = location.Speed,
                        Timestamp = Citrine.Shared.Utils.TimeHelper.GetIstTime(),
                        BatteryLevel = Battery.Default.ChargeLevel,
                        IsIdle = false, // Simple mock state or motion checker
                        IsMockLocation = location.IsFromMockProvider
                    };

                    // Send location to Admin group via SignalR Hub
                    await _hubConnection.SendAsync("UpdateLocation", publishDto, token);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in background location tracker loop: {ex.Message}");
            }

            // Sleep/delay for 30 seconds before next ping
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(30), token);
            }
            catch (TaskCanceledException)
            {
                break;
            }
        }
    }
}
