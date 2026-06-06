using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Citrine.Mobile.Services;
using Citrine.Shared.Models;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Controls;

namespace Citrine.Mobile.ViewModels;

public partial class LiveTrackingViewModel : BaseViewModel
{
    private HubConnection? _hubConnection;

    private static readonly string HubUrl = "http://192.168.29.36:5050/hubs/location";

    [ObservableProperty]
    private string _connectionState = "Disconnected";

    [ObservableProperty]
    private string _stateColor = "#FF7675"; // Coral

    public ObservableCollection<MapPinDto> ActiveTracks { get; } = new();

    public LiveTrackingViewModel(IApiService apiService) : base(apiService)
    {
        Title = "Live Tracking Board";
    }

    [RelayCommand]
    public async Task StartListeningAsync()
    {
        if (_hubConnection != null && _hubConnection.State == HubConnectionState.Connected) return;

        IsBusy = true;
        ConnectionState = "Connecting...";
        StateColor = "#FFEAA7"; // Yellow

        try
        {
            _hubConnection = new HubConnectionBuilder()
                .WithUrl(HubUrl, options =>
                {
                    options.AccessTokenProvider = () => Task.FromResult<string?>(ApiService.AuthToken);
                })
                .WithAutomaticReconnect()
                .Build();

            _hubConnection.On<LocationPublishDto>("ReceiveLocationUpdate", (location) =>
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    UpdateEmployeeTrack(location);
                });
            });

            await _hubConnection.StartAsync();
            ConnectionState = "Connected (Live)";
            StateColor = "#55E6C1"; // Mint Green
        }
        catch (Exception ex)
        {
            ConnectionState = $"Error: {ex.Message}";
            StateColor = "#FF7675";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task StopListeningAsync()
    {
        if (_hubConnection != null)
        {
            await _hubConnection.StopAsync();
            await _hubConnection.DisposeAsync();
            _hubConnection = null;
        }
        ConnectionState = "Disconnected";
        StateColor = "#FF7675";
    }

    private void UpdateEmployeeTrack(LocationPublishDto location)
    {
        for (int i = 0; i < ActiveTracks.Count; i++)
        {
            if (ActiveTracks[i].EmployeeId == location.EmployeeId)
            {
                ActiveTracks[i] = new MapPinDto(location);
                return;
            }
        }
        ActiveTracks.Add(new MapPinDto(location));
    }

    [RelayCommand]
    private async Task OpenMapAsync(string coordinatesDisplay)
    {
        if (string.IsNullOrEmpty(coordinatesDisplay)) return;
        try
        {
            // coordinatesDisplay is something like "Lat: 28.12, Lon: 77.12"
            var parts = coordinatesDisplay.Split(new[] { "Lat:", ", Lon:" }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                string latStr = parts[0].Trim();
                string lonStr = parts[1].Trim();
                await Microsoft.Maui.ApplicationModel.Launcher.OpenAsync($"https://www.google.com/maps/search/?api=1&query={latStr},{lonStr}");
            }
            else
            {
                await Microsoft.Maui.ApplicationModel.Launcher.OpenAsync($"https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString(coordinatesDisplay)}");
            }
        }
        catch { }
    }
}

public class MapPinDto
{
    private readonly LocationPublishDto _dto;

    public MapPinDto(LocationPublishDto dto)
    {
        _dto = dto;
    }

    public int EmployeeId => _dto.EmployeeId;
    public string EmployeeName => _dto.EmployeeName;
    public string BatteryDisplay => _dto.BatteryDisplay;
    public string SpeedDisplay => _dto.SpeedDisplay;
    public string TimeDisplay => _dto.TimeDisplay;
    public string CoordinatesDisplay => _dto.CoordinatesDisplay;
    public Location Location => new Location(_dto.Latitude, _dto.Longitude);
}
