using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Citrine.Maui.Services;

namespace Citrine.Maui.ViewModels
{
    public partial class ApplyLeaveViewModel : ObservableObject
    {
        private readonly IApiService _apiService;
        private readonly IPreferences _preferences;

        public ApplyLeaveViewModel(IApiService apiService, IPreferences preferences)
        {
            _apiService = apiService;
            _preferences = preferences;
            ApplyLeaveCommand = new AsyncRelayCommand(ApplyLeaveAsync);
            LoadLeaveTypesCommand = new AsyncRelayCommand(LoadLeaveTypesAsync);
        }

        // Collections / Selected items
        [ObservableProperty]
        private ObservableCollection<LeaveTypeDto> leaveTypes = new();

        [ObservableProperty]
        private LeaveTypeDto selectedLeaveType;

        // Dates
        [ObservableProperty]
        private System.DateTime startDate = System.DateTime.Today;

        [ObservableProperty]
        private System.DateTime endDate = System.DateTime.Today;

        // Reason text
        [ObservableProperty]
        private string reason;

        // Commands
        public IAsyncRelayCommand ApplyLeaveCommand { get; }
        public IAsyncRelayCommand LoadLeaveTypesCommand { get; }

        private async Task LoadLeaveTypesAsync()
        {
            var token = _preferences.Get("AuthToken", string.Empty);
            if (string.IsNullOrEmpty(token)) return;
            var types = await _apiService.GetLeaveTypesAsync(token);
            LeaveTypes.Clear();
            foreach (var t in types)
                LeaveTypes.Add(t);
        }

        private async Task ApplyLeaveAsync()
        {
            var token = _preferences.Get("AuthToken", string.Empty);
            if (string.IsNullOrEmpty(token) || SelectedLeaveType == null) return;

            var request = new LeaveApplyDto
            {
                EmployeeId = 0, // will be resolved server‑side from token
                LeaveTypeId = SelectedLeaveType.Id,
                StartDate = StartDate.ToString("yyyy-MM-dd"),
                EndDate = EndDate.ToString("yyyy-MM-dd"),
                Reason = Reason,
                DocumentPath = string.Empty
            };

            var success = await _apiService.ApplyLeaveAsync(request, token);
            if (success)
            {
                // Navigate back to dashboard after successful submission
                await Shell.Current.GoToAsync("//DashboardPage");
            }
            // else you could expose an error message via a property (out of scope for now)
        }
    }
}
