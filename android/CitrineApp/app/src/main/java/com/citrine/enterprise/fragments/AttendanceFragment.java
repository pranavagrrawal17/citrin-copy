package com.citrine.enterprise.fragments;

import android.Manifest;
import android.content.pm.PackageManager;
import android.location.Address;
import android.location.Geocoder;
import android.location.Location;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.view.*;
import android.widget.*;
import androidx.annotation.NonNull;
import androidx.core.app.ActivityCompat;
import androidx.core.content.ContextCompat;
import androidx.fragment.app.Fragment;
import com.google.android.gms.location.*;
import com.citrine.enterprise.R;
import com.citrine.enterprise.SessionManager;
import com.citrine.enterprise.models.AttendanceRecord;
import com.citrine.enterprise.models.CheckInRequest;
import com.citrine.enterprise.models.CheckOutRequest;
import com.citrine.enterprise.network.ApiClient;
import com.citrine.enterprise.network.ApiService;

import retrofit2.Call;
import retrofit2.Callback;
import retrofit2.Response;

import java.text.SimpleDateFormat;
import java.util.*;

public class AttendanceFragment extends Fragment {

    private static final int LOCATION_PERM_REQ = 200;

    private TextView tvClock, tvGpsStatus, tvClockInTime, tvLocationAddress;
    private Button btnClockToggle, btnCaptureSelfie;
    private ProgressBar progressBar;
    private View selfiePreview;
    private TextView tvSelfieHint;
    private ImageView ivSelfieIcon;

    private FusedLocationProviderClient fusedLocationClient;
    private Handler clockHandler;
    private Runnable clockRunnable;
    private boolean selfieCaptureDone = false;
    private AttendanceState state;
    private SessionManager session;

    @Override
    public View onCreateView(LayoutInflater inflater, ViewGroup container, Bundle savedInstanceState) {
        View view = inflater.inflate(R.layout.fragment_attendance, container, false);

        state = AttendanceState.getInstance();
        session = new SessionManager(requireContext());

        tvClock = view.findViewById(R.id.tv_clock);
        tvGpsStatus = view.findViewById(R.id.tv_gps_status);
        tvClockInTime = view.findViewById(R.id.tv_clock_in_time);
        tvLocationAddress = view.findViewById(R.id.tv_location_address);
        btnClockToggle = view.findViewById(R.id.btn_clock_toggle);
        btnCaptureSelfie = view.findViewById(R.id.btn_capture_selfie);
        progressBar = view.findViewById(R.id.progress_bar);
        tvSelfieHint = view.findViewById(R.id.tv_selfie_hint);
        ivSelfieIcon = view.findViewById(R.id.iv_selfie_icon);

        fusedLocationClient = LocationServices.getFusedLocationProviderClient(requireActivity());

        startLiveClock();
        updateClockUI();
        fetchLocation();
        fetchActiveRecord();

        btnCaptureSelfie.setOnClickListener(v -> captureSelfie());
        btnClockToggle.setOnClickListener(v -> toggleClock());

        return view;
    }

    private void fetchActiveRecord() {
        ApiService apiService = ApiClient.getClient(requireContext()).create(ApiService.class);
        apiService.getActiveRecord().enqueue(new Callback<AttendanceRecord>() {
            @Override
            public void onResponse(Call<AttendanceRecord> call, Response<AttendanceRecord> response) {
                if (response.isSuccessful() && response.body() != null) {
                    AttendanceRecord record = response.body();
                    state.clockIn(record.checkInTime, ""); // Store the active record state
                    updateClockUI();
                } else {
                    state.clockOut();
                    updateClockUI();
                }
            }
            @Override
            public void onFailure(Call<AttendanceRecord> call, Throwable t) {
                // Ignore failure on initial load
            }
        });
    }

    private void startLiveClock() {
        clockHandler = new Handler(Looper.getMainLooper());
        clockRunnable = new Runnable() {
            @Override
            public void run() {
                SimpleDateFormat sdf = new SimpleDateFormat("HH:mm:ss", Locale.getDefault());
                tvClock.setText(sdf.format(new Date()));
                clockHandler.postDelayed(this, 1000);
            }
        };
        clockHandler.post(clockRunnable);
    }

    private void updateClockUI() {
        if (state.isClockedIn()) {
            btnClockToggle.setText("CLOCK OUT");
            btnClockToggle.setBackgroundTintList(
                    requireContext().getColorStateList(R.color.red_accent));
            tvClockInTime.setVisibility(View.VISIBLE);
            tvClockInTime.setText("Clocked in at: " + state.getClockInTime());
        } else {
            btnClockToggle.setText("CLOCK IN");
            btnClockToggle.setBackgroundTintList(
                    requireContext().getColorStateList(R.color.purple_primary));
            tvClockInTime.setVisibility(View.GONE);
        }
    }

    private void fetchLocation() {
        if (ContextCompat.checkSelfPermission(requireContext(),
                Manifest.permission.ACCESS_FINE_LOCATION) == PackageManager.PERMISSION_GRANTED) {
            tvGpsStatus.setText("📍 Acquiring GPS coordinates...");
            fusedLocationClient.getLastLocation().addOnSuccessListener(location -> {
                if (location != null) {
                    reverseGeocode(location);
                } else {
                    // Request fresh location
                    requestFreshLocation();
                }
            }).addOnFailureListener(e -> {
                tvGpsStatus.setText("⚠️ GPS unavailable. Enable location services.");
            });
        } else {
            tvGpsStatus.setText("⚠️ Location permission required for attendance");
            ActivityCompat.requestPermissions(requireActivity(),
                    new String[]{Manifest.permission.ACCESS_FINE_LOCATION,
                            Manifest.permission.ACCESS_COARSE_LOCATION},
                    LOCATION_PERM_REQ);
        }
    }

    private void requestFreshLocation() {
        LocationRequest locationRequest = new LocationRequest.Builder(
                Priority.PRIORITY_HIGH_ACCURACY, 5000)
                .setWaitForAccurateLocation(false)
                .setMinUpdateIntervalMillis(2000)
                .setMaxUpdates(1)
                .build();

        if (ContextCompat.checkSelfPermission(requireContext(),
                Manifest.permission.ACCESS_FINE_LOCATION) != PackageManager.PERMISSION_GRANTED) return;

        fusedLocationClient.requestLocationUpdates(locationRequest, new LocationCallback() {
            @Override
            public void onLocationResult(@NonNull LocationResult locationResult) {
                fusedLocationClient.removeLocationUpdates(this);
                Location location = locationResult.getLastLocation();
                if (location != null) reverseGeocode(location);
            }
        }, Looper.getMainLooper());
    }

    private void reverseGeocode(Location location) {
        String coords = String.format(Locale.getDefault(), "%.5f, %.5f",
                location.getLatitude(), location.getLongitude());
        tvGpsStatus.setText("📍 GPS: " + coords);
        tvLocationAddress.setVisibility(View.VISIBLE);

        try {
            Geocoder geocoder = new Geocoder(requireContext(), Locale.getDefault());
            List<Address> addresses = geocoder.getFromLocation(
                    location.getLatitude(), location.getLongitude(), 1);
            if (addresses != null && !addresses.isEmpty()) {
                Address addr = addresses.get(0);
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i <= addr.getMaxAddressLineIndex(); i++) {
                    sb.append(addr.getAddressLine(i));
                    if (i < addr.getMaxAddressLineIndex()) sb.append(", ");
                }
                String addressStr = sb.toString();
                tvLocationAddress.setText(addressStr);
                // Store for attendance
                state.clockInAddress = addressStr;
            } else {
                tvLocationAddress.setText(coords);
            }
        } catch (Exception e) {
            tvLocationAddress.setText(coords);
        }
    }

    private void captureSelfie() {
        btnCaptureSelfie.setEnabled(false);
        ivSelfieIcon.setVisibility(View.GONE);
        tvSelfieHint.setText("Processing selfie...");

        new Handler(Looper.getMainLooper()).postDelayed(() -> {
            selfieCaptureDone = true;
            tvSelfieHint.setText("✅ Selfie captured successfully");
            btnCaptureSelfie.setText("RETAKE SELFIE");
            btnCaptureSelfie.setEnabled(true);
            ivSelfieIcon.setImageResource(R.drawable.ic_check_circle);
            ivSelfieIcon.setVisibility(View.VISIBLE);
        }, 1500);
    }

    private void toggleClock() {
        if (!selfieCaptureDone && !state.isClockedIn()) {
            Toast.makeText(requireContext(),
                    "Please capture a selfie first", Toast.LENGTH_SHORT).show();
            return;
        }

        progressBar.setVisibility(View.VISIBLE);
        btnClockToggle.setEnabled(false);

        ApiService apiService = ApiClient.getClient(requireContext()).create(ApiService.class);
        double lat = 0.0; // In a real app we parse from GPS
        double lng = 0.0;
        String address = tvLocationAddress.getText().toString();

        if (!state.isClockedIn()) {
            // Clock IN
            CheckInRequest request = new CheckInRequest(lat, lng, address, "base64selfie", "AndroidApp", false);
            apiService.checkIn(request).enqueue(new Callback<AttendanceRecord>() {
                @Override
                public void onResponse(Call<AttendanceRecord> call, Response<AttendanceRecord> response) {
                    progressBar.setVisibility(View.GONE);
                    btnClockToggle.setEnabled(true);
                    if (response.isSuccessful() && response.body() != null) {
                        state.clockIn(response.body().checkInTime, address);
                        Toast.makeText(requireContext(), "✅ Clocked In", Toast.LENGTH_SHORT).show();
                        updateClockUI();
                    } else {
                        Toast.makeText(requireContext(), "Clock In Failed", Toast.LENGTH_SHORT).show();
                    }
                }
                @Override
                public void onFailure(Call<AttendanceRecord> call, Throwable t) {
                    progressBar.setVisibility(View.GONE);
                    btnClockToggle.setEnabled(true);
                    Toast.makeText(requireContext(), "Network Error", Toast.LENGTH_SHORT).show();
                }
            });
        } else {
            // Clock OUT
            CheckOutRequest request = new CheckOutRequest(lat, lng, address, "base64selfie", false);
            apiService.checkOut(request).enqueue(new Callback<AttendanceRecord>() {
                @Override
                public void onResponse(Call<AttendanceRecord> call, Response<AttendanceRecord> response) {
                    progressBar.setVisibility(View.GONE);
                    btnClockToggle.setEnabled(true);
                    if (response.isSuccessful()) {
                        state.clockOut();
                        selfieCaptureDone = false;
                        tvSelfieHint.setText("📸 Tap to capture selfie");
                        ivSelfieIcon.setImageResource(R.drawable.ic_camera);
                        ivSelfieIcon.setVisibility(View.VISIBLE);
                        btnCaptureSelfie.setText("CAPTURE SELFIE");
                        Toast.makeText(requireContext(), "✅ Clocked Out Successfully", Toast.LENGTH_SHORT).show();
                        updateClockUI();
                    } else {
                        Toast.makeText(requireContext(), "Clock Out Failed", Toast.LENGTH_SHORT).show();
                    }
                }
                @Override
                public void onFailure(Call<AttendanceRecord> call, Throwable t) {
                    progressBar.setVisibility(View.GONE);
                    btnClockToggle.setEnabled(true);
                    Toast.makeText(requireContext(), "Network Error", Toast.LENGTH_SHORT).show();
                }
            });
        }
    }

    @Override
    public void onRequestPermissionsResult(int requestCode, @NonNull String[] permissions, @NonNull int[] grantResults) {
        super.onRequestPermissionsResult(requestCode, permissions, grantResults);
        if (requestCode == LOCATION_PERM_REQ &&
                grantResults.length > 0 && grantResults[0] == PackageManager.PERMISSION_GRANTED) {
            fetchLocation();
        }
    }

    @Override
    public void onDestroyView() {
        super.onDestroyView();
        if (clockHandler != null) clockHandler.removeCallbacks(clockRunnable);
    }
}
