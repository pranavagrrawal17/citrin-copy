package com.citrine.enterprise.fragments;

import android.app.AlertDialog;
import android.os.Bundle;
import android.text.TextUtils;
import android.view.LayoutInflater;
import android.view.View;
import android.view.ViewGroup;
import android.widget.*;
import androidx.fragment.app.Fragment;
import com.citrine.enterprise.R;
import com.citrine.enterprise.SessionManager;
import com.citrine.enterprise.models.*;
import com.citrine.enterprise.network.ApiClient;
import com.citrine.enterprise.network.ApiService;

import retrofit2.Call;
import retrofit2.Callback;
import retrofit2.Response;

import java.text.ParseException;
import java.text.SimpleDateFormat;
import java.util.*;

public class AdminFragment extends Fragment {

    private TextView tvAdminName, tvTotalEmployees, tvPresentToday, tvOnLeave, tvPendingLeaves;
    private LinearLayout trackingList, pendingLeavesList, auditLeavesList;
    private Button btnRefresh;
    private ApiService apiService;

    @Override
    public View onCreateView(LayoutInflater inflater, ViewGroup container, Bundle savedInstanceState) {
        View view = inflater.inflate(R.layout.fragment_admin, container, false);

        SessionManager session = new SessionManager(requireContext());
        apiService = ApiClient.getClient(requireContext()).create(ApiService.class);

        tvAdminName = view.findViewById(R.id.tv_admin_name);
        tvTotalEmployees = view.findViewById(R.id.tv_total_employees);
        tvPresentToday = view.findViewById(R.id.tv_present_today);
        tvOnLeave = view.findViewById(R.id.tv_on_leave);
        tvPendingLeaves = view.findViewById(R.id.tv_pending_leaves);
        
        trackingList = view.findViewById(R.id.tracking_list);
        pendingLeavesList = view.findViewById(R.id.pending_leaves_list);
        auditLeavesList = view.findViewById(R.id.audit_leaves_list);
        btnRefresh = view.findViewById(R.id.btn_refresh);

        tvAdminName.setText("Admin: " + session.getName());

        // Initial fetch
        refreshData(inflater);

        btnRefresh.setOnClickListener(v -> {
            Toast.makeText(requireContext(), "Refreshing admin data...", Toast.LENGTH_SHORT).show();
            refreshData(inflater);
        });

        return view;
    }

    private void refreshData(LayoutInflater inflater) {
        // 1. Fetch Tracking Data
        loadTrackingData(trackingList, inflater);

        // 2. Fetch API Data
        fetchAdminStatsAndLists(inflater);
    }

    private void fetchAdminStatsAndLists(LayoutInflater inflater) {
        // Fetch Employees
        apiService.getEmployees().enqueue(new Callback<List<Employee>>() {
            @Override
            public void onResponse(Call<List<Employee>> call, Response<List<Employee>> employeesResponse) {
                if (employeesResponse.isSuccessful() && employeesResponse.body() != null) {
                    List<Employee> employees = employeesResponse.body();
                    tvTotalEmployees.setText(String.valueOf(employees.size()));
                    
                    // Fetch Today Check-ins
                    apiService.getTodayCheckins().enqueue(new Callback<List<AttendanceRecord>>() {
                        @Override
                        public void onResponse(Call<List<AttendanceRecord>> call2, Response<List<AttendanceRecord>> checkinsResponse) {
                            if (checkinsResponse.isSuccessful() && checkinsResponse.body() != null) {
                                List<AttendanceRecord> checkins = checkinsResponse.body();
                                tvPresentToday.setText(String.valueOf(checkins.size()));
                            } else {
                                tvPresentToday.setText("0");
                            }
                        }

                        @Override
                        public void onFailure(Call<List<AttendanceRecord>> call2, Throwable t) {
                            tvPresentToday.setText("0");
                        }
                    });
                } else {
                    tvTotalEmployees.setText("-");
                }
            }

            @Override
            public void onFailure(Call<List<Employee>> call, Throwable t) {
                tvTotalEmployees.setText("-");
            }
        });

        // Fetch Pending Leaves
        apiService.getPendingLeaves().enqueue(new Callback<List<LeaveRecord>>() {
            @Override
            public void onResponse(Call<List<LeaveRecord>> call, Response<List<LeaveRecord>> response) {
                if (response.isSuccessful() && response.body() != null) {
                    List<LeaveRecord> pending = response.body();
                    tvPendingLeaves.setText(String.valueOf(pending.size()));
                    renderPendingLeaves(pending, pendingLeavesList, inflater);
                } else {
                    tvPendingLeaves.setText("0");
                    pendingLeavesList.removeAllViews();
                    showEmptyState(pendingLeavesList, "No pending leave requests", inflater);
                }
            }

            @Override
            public void onFailure(Call<List<LeaveRecord>> call, Throwable t) {
                tvPendingLeaves.setText("-");
                pendingLeavesList.removeAllViews();
                showEmptyState(pendingLeavesList, "Error loading pending leaves", inflater);
            }
        });

        // Fetch All Leaves (Audit Trail)
        apiService.getAllLeaves().enqueue(new Callback<List<LeaveRecord>>() {
            @Override
            public void onResponse(Call<List<LeaveRecord>> call, Response<List<LeaveRecord>> response) {
                if (response.isSuccessful() && response.body() != null) {
                    List<LeaveRecord> allLeaves = response.body();
                    renderAuditLeaves(allLeaves, auditLeavesList, inflater);
                    
                    // Calculate who is currently on leave today
                    int onLeaveCount = 0;
                    SimpleDateFormat sdf = new SimpleDateFormat("yyyy-MM-dd", Locale.getDefault());
                    String todayStr = sdf.format(new Date());
                    try {
                        Date today = sdf.parse(todayStr);
                        for (LeaveRecord leave : allLeaves) {
                            if ("Approved".equalsIgnoreCase(leave.status) && leave.startDate != null && leave.endDate != null) {
                                String cleanStart = leave.startDate.split("T")[0];
                                String cleanEnd = leave.endDate.split("T")[0];
                                Date start = sdf.parse(cleanStart);
                                Date end = sdf.parse(cleanEnd);
                                if (today != null && start != null && end != null && !today.before(start) && !today.after(end)) {
                                    onLeaveCount++;
                                }
                            }
                        }
                    } catch (ParseException e) {
                        e.printStackTrace();
                    }
                    tvOnLeave.setText(String.valueOf(onLeaveCount));
                } else {
                    tvOnLeave.setText("0");
                    auditLeavesList.removeAllViews();
                    showEmptyState(auditLeavesList, "No audit logs found", inflater);
                }
            }

            @Override
            public void onFailure(Call<List<LeaveRecord>> call, Throwable t) {
                tvOnLeave.setText("-");
                auditLeavesList.removeAllViews();
                showEmptyState(auditLeavesList, "Error loading audit trail", inflater);
            }
        });
    }

    private void renderPendingLeaves(List<LeaveRecord> leaves, LinearLayout container, LayoutInflater inflater) {
        container.removeAllViews();
        if (leaves.isEmpty()) {
            showEmptyState(container, "No pending leave requests", inflater);
            return;
        }

        for (LeaveRecord leave : leaves) {
            View item = inflater.inflate(R.layout.item_pending_leave, container, false);
            TextView tvName = item.findViewById(R.id.tv_emp_name);
            TextView tvDept = item.findViewById(R.id.tv_emp_dept);
            TextView tvType = item.findViewById(R.id.tv_leave_type);
            TextView tvDates = item.findViewById(R.id.tv_leave_dates);
            TextView tvReason = item.findViewById(R.id.tv_leave_reason);
            Button btnApprove = item.findViewById(R.id.btn_approve);
            Button btnReject = item.findViewById(R.id.btn_reject);

            tvName.setText(leave.employeeName != null ? leave.employeeName : "Unknown Employee");
            tvDept.setText(leave.departmentName != null ? leave.departmentName : "General");
            tvType.setText(leave.leaveType);
            
            String from = leave.startDate != null ? leave.startDate.split("T")[0] : "";
            String to = leave.endDate != null ? leave.endDate.split("T")[0] : "";
            tvDates.setText(from + " → " + to);
            tvReason.setText("\"" + (leave.reason != null ? leave.reason : "No reason provided") + "\"");

            btnApprove.setOnClickListener(v -> actionLeave(leave.id, true, null, inflater));
            btnReject.setOnClickListener(v -> showRejectReasonDialog(leave.id, inflater));

            container.addView(item);
        }
    }

    private void showRejectReasonDialog(String leaveId, LayoutInflater inflater) {
        View dialogView = inflater.inflate(R.layout.dialog_apply_leave, null);
        // We reuse dialog_apply_leave but remove everything except the reason EditText for simplicity,
        // or we can just construct a simple EditText programmatically. Let's construct one programmatically for simplicity.
        final EditText etReason = new EditText(requireContext());
        etReason.setHint("Enter rejection reason...");
        etReason.setPadding(40, 40, 40, 40);

        new AlertDialog.Builder(requireContext())
                .setTitle("Reject Leave Request")
                .setView(etReason)
                .setPositiveButton("Reject", (dialog, which) -> {
                    String reason = etReason.getText().toString().trim();
                    if (TextUtils.isEmpty(reason)) {
                        reason = "Rejected by manager";
                    }
                    actionLeave(leaveId, false, reason, inflater);
                })
                .setNegativeButton("Cancel", null)
                .show();
    }

    private void actionLeave(String leaveId, boolean approve, String reason, LayoutInflater inflater) {
        ApproveLeaveRequest request = new ApproveLeaveRequest(leaveId, approve, reason);
        apiService.actionLeave(request).enqueue(new Callback<LeaveRecord>() {
            @Override
            public void onResponse(Call<LeaveRecord> call, Response<LeaveRecord> response) {
                if (response.isSuccessful()) {
                    String status = approve ? "approved" : "rejected";
                    Toast.makeText(requireContext(), "Leave request " + status + " successfully!", Toast.LENGTH_SHORT).show();
                    refreshData(inflater);
                } else {
                    Toast.makeText(requireContext(), "Failed to action leave request", Toast.LENGTH_SHORT).show();
                }
            }

            @Override
            public void onFailure(Call<LeaveRecord> call, Throwable t) {
                Toast.makeText(requireContext(), "Network Error", Toast.LENGTH_SHORT).show();
            }
        });
    }

    private void renderAuditLeaves(List<LeaveRecord> leaves, LinearLayout container, LayoutInflater inflater) {
        container.removeAllViews();
        if (leaves.isEmpty()) {
            showEmptyState(container, "No audit logs found", inflater);
            return;
        }

        // Sort leaves descending (latest first if possible, or just default order)
        for (LeaveRecord leave : leaves) {
            View item = inflater.inflate(R.layout.item_audit_leave, container, false);
            TextView tvName = item.findViewById(R.id.tv_emp_name);
            TextView tvType = item.findViewById(R.id.tv_leave_type);
            TextView tvDates = item.findViewById(R.id.tv_leave_dates);
            TextView tvStatus = item.findViewById(R.id.tv_status);
            TextView tvActionedBy = item.findViewById(R.id.tv_actioned_by);

            tvName.setText(leave.employeeName != null ? leave.employeeName : "Unknown Employee");
            tvType.setText(leave.leaveType);

            String from = leave.startDate != null ? leave.startDate.split("T")[0] : "";
            String to = leave.endDate != null ? leave.endDate.split("T")[0] : "";
            tvDates.setText(from + " → " + to);

            tvStatus.setText(leave.status);

            // Style status badge
            if ("Approved".equalsIgnoreCase(leave.status)) {
                tvStatus.setBackgroundTintList(requireContext().getColorStateList(R.color.green_accent));
            } else if ("Rejected".equalsIgnoreCase(leave.status)) {
                tvStatus.setBackgroundTintList(requireContext().getColorStateList(R.color.red_accent));
            } else {
                tvStatus.setBackgroundTintList(requireContext().getColorStateList(R.color.orange_accent));
            }

            // Set actioned by message with detailed action name
            if (!TextUtils.isEmpty(leave.actionedBy)) {
                if ("Approved".equalsIgnoreCase(leave.status)) {
                    tvActionedBy.setText("Approved by " + leave.actionedBy);
                    tvActionedBy.setTextColor(requireContext().getColor(R.color.green_accent));
                } else if ("Rejected".equalsIgnoreCase(leave.status)) {
                    String reasonText = !TextUtils.isEmpty(leave.rejectionReason) ? " (" + leave.rejectionReason + ")" : "";
                    tvActionedBy.setText("Rejected by " + leave.actionedBy + reasonText);
                    tvActionedBy.setTextColor(requireContext().getColor(R.color.red_accent));
                } else {
                    tvActionedBy.setText("Actioned by " + leave.actionedBy);
                    tvActionedBy.setTextColor(requireContext().getColor(R.color.text_secondary));
                }
                tvActionedBy.setVisibility(View.VISIBLE);
            } else {
                if ("Approved".equalsIgnoreCase(leave.status) || "Rejected".equalsIgnoreCase(leave.status)) {
                    // Fallback for cases where actionedBy is empty but status is final
                    tvActionedBy.setText(leave.status + " (System)");
                    tvActionedBy.setTextColor(requireContext().getColor(R.color.text_secondary));
                    tvActionedBy.setVisibility(View.VISIBLE);
                } else {
                    tvActionedBy.setVisibility(View.GONE);
                }
            }

            container.addView(item);
        }
    }

    private void showEmptyState(LinearLayout container, String message, LayoutInflater inflater) {
        TextView tvEmpty = new TextView(requireContext());
        tvEmpty.setText(message);
        tvEmpty.setTextColor(requireContext().getColor(R.color.text_secondary));
        tvEmpty.setTextSize(13);
        tvEmpty.setPadding(0, 20, 0, 20);
        container.addView(tvEmpty);
    }

    private void loadTrackingData(LinearLayout container, LayoutInflater inflater) {
        container.removeAllViews();
        String[][] tracks = {
            {"Alice Johnson", "28.6139° N, 77.2090° E", "12 km/h", "🔋 87%", "2m ago"},
            {"Bob Chen", "28.6145° N, 77.2095° E", "0 km/h", "🔋 62%", "5m ago"},
            {"Carol Smith", "28.6130° N, 77.2085° E", "3 km/h", "🔋 91%", "1m ago"},
            {"David Park", "28.6150° N, 77.2100° E", "25 km/h", "🔋 45%", "8m ago"},
            {"Eva Martinez", "28.6125° N, 77.2080° E", "0 km/h", "🔋 78%", "3m ago"},
        };

        for (String[] track : tracks) {
            View item = inflater.inflate(R.layout.item_tracking, container, false);
            ((TextView) item.findViewById(R.id.tv_employee_name)).setText(track[0]);
            ((TextView) item.findViewById(R.id.tv_coordinates)).setText("📡 " + track[1]);
            ((TextView) item.findViewById(R.id.tv_speed)).setText(track[2]);
            ((TextView) item.findViewById(R.id.tv_battery)).setText(track[3]);
            ((TextView) item.findViewById(R.id.tv_time_ago)).setText(track[4]);

            // Initials
            String[] parts = track[0].split(" ");
            String initials = parts.length >= 2
                    ? String.valueOf(parts[0].charAt(0)) + parts[1].charAt(0)
                    : String.valueOf(track[0].charAt(0));
            ((TextView) item.findViewById(R.id.tv_emp_initials)).setText(initials);

            container.addView(item);
        }
    }
}
