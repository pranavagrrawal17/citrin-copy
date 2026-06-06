package com.citrine.enterprise.fragments;

import android.app.AlertDialog;
import android.os.Bundle;
import android.view.*;
import android.widget.*;
import androidx.fragment.app.Fragment;
import com.citrine.enterprise.R;
import com.citrine.enterprise.models.ApplyLeaveRequest;
import com.citrine.enterprise.models.LeaveRecord;
import com.citrine.enterprise.network.ApiClient;
import com.citrine.enterprise.network.ApiService;

import retrofit2.Call;
import retrofit2.Callback;
import retrofit2.Response;

import java.text.SimpleDateFormat;
import java.util.*;

public class LeaveFragment extends Fragment {

    private final List<LeaveRecord> leaveRecords = new ArrayList<>();

    @Override
    public View onCreateView(LayoutInflater inflater, ViewGroup container, Bundle savedInstanceState) {
        View view = inflater.inflate(R.layout.fragment_leave, container, false);

        LinearLayout leaveList = view.findViewById(R.id.leave_list);
        TextView tvBalance = view.findViewById(R.id.tv_leave_balance);
        Button btnApply = view.findViewById(R.id.btn_apply_leave);

        tvBalance.setText("Annual: 12 days  |  Sick: 8 days  |  Personal: 3 days");

        btnApply.setOnClickListener(v -> showApplyLeaveDialog(leaveList, inflater));

        fetchLeaves(leaveList, inflater);

        return view;
    }

    private void fetchLeaves(LinearLayout container, LayoutInflater inflater) {
        ApiService apiService = ApiClient.getClient(requireContext()).create(ApiService.class);
        apiService.getMyLeaves().enqueue(new Callback<List<LeaveRecord>>() {
            @Override
            public void onResponse(Call<List<LeaveRecord>> call, Response<List<LeaveRecord>> response) {
                if (response.isSuccessful() && response.body() != null) {
                    leaveRecords.clear();
                    leaveRecords.addAll(response.body());
                    renderLeaveList(container, inflater);
                }
            }

            @Override
            public void onFailure(Call<List<LeaveRecord>> call, Throwable t) {
                Toast.makeText(requireContext(), "Failed to fetch leaves", Toast.LENGTH_SHORT).show();
            }
        });
    }

    private void renderLeaveList(LinearLayout container, LayoutInflater inflater) {
        container.removeAllViews();
        for (LeaveRecord record : leaveRecords) {
            View item = inflater.inflate(R.layout.item_leave, container, false);
            ((TextView) item.findViewById(R.id.tv_leave_type)).setText(record.leaveType);
            
            String from = record.startDate != null ? record.startDate.split("T")[0] : "";
            String to = record.endDate != null ? record.endDate.split("T")[0] : "";
            ((TextView) item.findViewById(R.id.tv_leave_dates)).setText(from + " → " + to);
            
            TextView statusView = item.findViewById(R.id.tv_leave_status);
            statusView.setText(record.status);
            
            Button btnCancel = item.findViewById(R.id.btn_cancel_leave);
            
            if ("Approved".equalsIgnoreCase(record.status)) {
                statusView.setBackgroundTintList(
                        requireContext().getColorStateList(R.color.green_accent));
            } else if ("PendingManager".equalsIgnoreCase(record.status) || "Pending".equalsIgnoreCase(record.status)) {
                statusView.setBackgroundTintList(
                        requireContext().getColorStateList(R.color.orange_accent));
                btnCancel.setVisibility(View.VISIBLE);
                btnCancel.setOnClickListener(v -> cancelLeave(record.id, container, inflater));
            } else {
                statusView.setBackgroundTintList(
                        requireContext().getColorStateList(R.color.red_accent));
            }
            container.addView(item);
        }
    }

    private void cancelLeave(String leaveId, LinearLayout container, LayoutInflater inflater) {
        new AlertDialog.Builder(requireContext())
            .setTitle("Cancel Leave")
            .setMessage("Are you sure you want to cancel this leave application?")
            .setPositiveButton("Yes", (dialog, which) -> {
                ApiService apiService = ApiClient.getClient(requireContext()).create(ApiService.class);
                apiService.cancelLeave(leaveId).enqueue(new Callback<Void>() {
                    @Override
                    public void onResponse(Call<Void> call, Response<Void> response) {
                        if (response.isSuccessful()) {
                            Toast.makeText(requireContext(), "Leave cancelled successfully", Toast.LENGTH_SHORT).show();
                            fetchLeaves(container, inflater);
                        } else {
                            Toast.makeText(requireContext(), "Failed to cancel leave", Toast.LENGTH_SHORT).show();
                        }
                    }

                    @Override
                    public void onFailure(Call<Void> call, Throwable t) {
                        Toast.makeText(requireContext(), "Network Error", Toast.LENGTH_SHORT).show();
                    }
                });
            })
            .setNegativeButton("No", null)
            .show();
    }

    private void showApplyLeaveDialog(LinearLayout container, LayoutInflater inflater) {
        View dialogView = inflater.inflate(R.layout.dialog_apply_leave, null);
        Spinner spinnerType = dialogView.findViewById(R.id.spinner_leave_type);
        EditText etFromDate = dialogView.findViewById(R.id.et_from_date);
        EditText etToDate = dialogView.findViewById(R.id.et_to_date);
        EditText etReason = dialogView.findViewById(R.id.et_reason);

        String[] types = {"Annual Leave", "Sick Leave", "Personal Leave", "Emergency Leave"};
        ArrayAdapter<String> adapter = new ArrayAdapter<>(requireContext(),
                android.R.layout.simple_spinner_item, types);
        adapter.setDropDownViewResource(android.R.layout.simple_spinner_dropdown_item);
        spinnerType.setAdapter(adapter);

        SimpleDateFormat sdf = new SimpleDateFormat("yyyy-MM-dd", Locale.getDefault());
        etFromDate.setText(sdf.format(new Date()));
        etToDate.setText(sdf.format(new Date()));

        new AlertDialog.Builder(requireContext())
                .setTitle("Apply for Leave")
                .setView(dialogView)
                .setPositiveButton("Submit", (dialog, which) -> {
                    String type = spinnerType.getSelectedItem().toString();
                    String from = etFromDate.getText().toString();
                    String to = etToDate.getText().toString();
                    String reason = etReason.getText().toString();

                    ApiService apiService = ApiClient.getClient(requireContext()).create(ApiService.class);
                    ApplyLeaveRequest request = new ApplyLeaveRequest(type, from, to, reason);
                    
                    apiService.applyLeave(request).enqueue(new Callback<LeaveRecord>() {
                        @Override
                        public void onResponse(Call<LeaveRecord> call, Response<LeaveRecord> response) {
                            if (response.isSuccessful()) {
                                Toast.makeText(requireContext(), "Leave request submitted!", Toast.LENGTH_SHORT).show();
                                fetchLeaves(container, inflater);
                            } else {
                                Toast.makeText(requireContext(), "Failed to apply leave", Toast.LENGTH_SHORT).show();
                            }
                        }

                        @Override
                        public void onFailure(Call<LeaveRecord> call, Throwable t) {
                            Toast.makeText(requireContext(), "Network Error", Toast.LENGTH_SHORT).show();
                        }
                    });
                })
                .setNegativeButton("Cancel", null)
                .show();
    }
}
