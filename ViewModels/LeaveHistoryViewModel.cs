using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Citrine.Maui.Services;

namespace Citrine.Maui.ViewModels
{
    public partial class LeaveHistoryViewModel : ObservableObject
    {
        private readonly IApiService _apiService;
        private readonly IPreferences _preferences;

        public LeaveHistoryViewModel(IApiService apiService, IPreferences preferences)
        {
            _apiService = apiService;
            _preferences = preferences;
            LoadCommand = new AsyncRelayCommand(LoadLeaveHistoryAsync);
            // Load automatically when ViewModel is instantiated
            LoadCommand.Execute(null);
        }

        [ObservableProperty]
        private ObservableCollection<LeaveRecordDto> leaveRecords = new();

        public IAsyncRelayCommand LoadCommand { get; }

        private async Task LoadLeaveHistoryAsync()
        {
            var token = _preferences.Get("AuthToken", string.Empty);
            if (string.IsNullOrEmpty(token)) return;
            var records = await _apiService.GetLeaveHistoryAsync(token);
            LeaveRecords.Clear();
            foreach (var r in records)
                LeaveRecords.Add(r);
        }
    }
}
