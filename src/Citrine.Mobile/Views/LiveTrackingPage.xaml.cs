using System;
using System.Linq;
using System.Text.Json;
using Microsoft.Maui.Controls;
using Citrine.Mobile.ViewModels;

namespace Citrine.Mobile.Views;

public partial class LiveTrackingPage : ContentPage
{
    private readonly LiveTrackingViewModel _viewModel;
    private bool _isMapReady = false;

    public LiveTrackingPage(LiveTrackingViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        
        telemetryMapWebView.Navigated += (s, e) => 
        {
            _isMapReady = true;
            UpdateMapMarkers();
        };

        _viewModel.ActiveTracks.CollectionChanged += (s, e) =>
        {
            if (_isMapReady)
            {
                MainThread.BeginInvokeOnMainThread(UpdateMapMarkers);
            }
        };

        LoadMapHtml();
    }

    private void LoadMapHtml()
    {
        var html = @"
<!DOCTYPE html>
<html>
<head>
    <meta name='viewport' content='width=device-width, initial-scale=1.0, maximum-scale=1.0, user-scalable=no' />
    <link rel='stylesheet' href='https://unpkg.com/leaflet@1.9.4/dist/leaflet.css' />
    <script src='https://unpkg.com/leaflet@1.9.4/dist/leaflet.js'></script>
    <style>
        body, html { margin: 0; padding: 0; height: 100%; background: #1E1E2E; }
        #map { height: 100vh; width: 100vw; }
        .custom-div-icon {
            background: #55E6C1;
            border: 2px solid #FFFFFF;
            color: #12121A;
            font-weight: bold;
            text-align: center;
            border-radius: 50%;
            line-height: 24px;
            font-size: 12px;
            box-shadow: 0 0 10px rgba(85,230,193,0.5);
        }
    </style>
</head>
<body>
    <div id='map'></div>
    <script>
        var map = L.map('map', { zoomControl: false }).setView([20.5937, 78.9629], 4);
        L.tileLayer('https://{s}.basemaps.cartocdn.com/dark_all/{z}/{x}/{y}{r}.png', {
            attribution: '© OpenStreetMap contributors',
            maxZoom: 19
        }).addTo(map);

        var markers = {};
        
        function updateMarkers(tracksJson) {
            var tracks = JSON.parse(tracksJson);
            
            // Remove old markers
            for (var id in markers) {
                map.removeLayer(markers[id]);
            }
            markers = {};
            
            var bounds = [];
            
            tracks.forEach(t => {
                var initial = t.EmployeeName ? t.EmployeeName.substring(0,2).toUpperCase() : '??';
                var icon = L.divIcon({
                    className: 'custom-div-icon',
                    html: initial,
                    iconSize: [28, 28],
                    iconAnchor: [14, 14]
                });
                var marker = L.marker([t.Location.Latitude, t.Location.Longitude], {icon: icon})
                    .bindPopup('<b>' + t.EmployeeName + '</b><br/>' + t.BatteryDisplay)
                    .addTo(map);
                markers[t.EmployeeId] = marker;
                bounds.push([t.Location.Latitude, t.Location.Longitude]);
            });
            
            if (bounds.length > 0) {
                map.fitBounds(bounds, { padding: [30, 30], maxZoom: 15 });
            }
        }
    </script>
</body>
</html>";
        telemetryMapWebView.Source = new HtmlWebViewSource { Html = html };
    }

    private void UpdateMapMarkers()
    {
        var tracks = _viewModel.ActiveTracks.ToList();
        var json = JsonSerializer.Serialize(tracks);
        // Escape json for JS string
        var escaped = json.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("'", "\\'");
        telemetryMapWebView.EvaluateJavaScriptAsync($"updateMarkers('{escaped}');");
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.StartListeningCommand.ExecuteAsync(null);
    }

    protected override async void OnDisappearing()
    {
        base.OnDisappearing();
        await _viewModel.StopListeningCommand.ExecuteAsync(null);
    }

    private async void OnReturnToConsole(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//AdminDashboardPage");
    }
}
