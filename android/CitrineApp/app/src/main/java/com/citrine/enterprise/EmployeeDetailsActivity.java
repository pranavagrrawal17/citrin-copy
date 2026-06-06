package com.citrine.enterprise;

import android.os.Bundle;
import android.view.LayoutInflater;
import android.view.View;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.TextView;
import android.widget.Toast;

import androidx.appcompat.app.AppCompatActivity;

import com.citrine.enterprise.models.AttendanceRecord;
import com.citrine.enterprise.models.Employee;
import com.citrine.enterprise.models.LeaveRecord;
import com.citrine.enterprise.network.ApiClient;
import com.citrine.enterprise.network.ApiService;

import java.util.List;

import retrofit2.Call;
import retrofit2.Callback;
import retrofit2.Response;

public class EmployeeDetailsActivity extends AppCompatActivity {

    private String employeeId;
    private ApiService apiService;

    private TextView tvName, tvRole, tvEmail, tvPhone, tvJoined;
    private LinearLayout attendanceContainer, leaveContainer;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.activity_employee_details);

        employeeId = getIntent().getStringExtra("employeeId");
        if (employeeId == null || employeeId.isEmpty()) {
            Toast.makeText(this, "No Employee ID provided", Toast.LENGTH_SHORT).show();
            finish();
            return;
        }

        apiService = ApiClient.getClient(this).create(ApiService.class);

        ImageView ivBack = findViewById(R.id.iv_back);
        ivBack.setOnClickListener(v -> finish());

        tvName = findViewById(R.id.tv_emp_name);
        tvRole = findViewById(R.id.tv_emp_role);
        tvEmail = findViewById(R.id.tv_emp_email);
        tvPhone = findViewById(R.id.tv_emp_phone);
        tvJoined = findViewById(R.id.tv_emp_joined);

        attendanceContainer = findViewById(R.id.attendance_container);
        leaveContainer = findViewById(R.id.leave_container);

        fetchEmployeeDetails();
        fetchAttendanceHistory();
        fetchLeaveHistory();
    }

    private void fetchEmployeeDetails() {
        apiService.getEmployeeDetails(employeeId).enqueue(new Callback<Employee>() {
            @Override
            public void onResponse(Call<Employee> call, Response<Employee> response) {
                if (response.isSuccessful() && response.body() != null) {
                    Employee emp = response.body();
                    tvName.setText(emp.firstName + " " + emp.lastName);
                    tvRole.setText((emp.role != null ? emp.role : "Employee") + " • " + (emp.department != null ? emp.department : "N/A"));
                    tvEmail.setText("Email: " + (emp.email != null ? emp.email : "N/A"));
                    tvPhone.setText("Phone: " + (emp.phoneNumber != null ? emp.phoneNumber : "N/A"));
                    tvJoined.setText("Joined: " + (emp.joinedDate != null ? emp.joinedDate.split("T")[0] : "N/A"));
                }
            }

            @Override
            public void onFailure(Call<Employee> call, Throwable t) {
                Toast.makeText(EmployeeDetailsActivity.this, "Failed to load details", Toast.LENGTH_SHORT).show();
            }
        });
    }

    private void fetchAttendanceHistory() {
        apiService.getEmployeeAttendanceHistory(employeeId).enqueue(new Callback<List<AttendanceRecord>>() {
            @Override
            public void onResponse(Call<List<AttendanceRecord>> call, Response<List<AttendanceRecord>> response) {
                if (response.isSuccessful() && response.body() != null) {
                    attendanceContainer.removeAllViews();
                    LayoutInflater inflater = LayoutInflater.from(EmployeeDetailsActivity.this);
                    for (AttendanceRecord record : response.body()) {
                        View item = inflater.inflate(R.layout.item_tracking, attendanceContainer, false);
                        
                        String checkIn = record.checkInTime != null ? record.checkInTime.replace("T", " ").substring(0, 16) : "N/A";
                        String checkOut = record.checkOutTime != null ? record.checkOutTime.replace("T", " ").substring(0, 16) : "Active";
                        
                        ((TextView) item.findViewById(R.id.tv_employee_name)).setText("Attendance Record");
                        ((TextView) item.findViewById(R.id.tv_coordinates)).setText("📡 Check-in: " + checkIn + "\n📡 Check-out: " + checkOut);
                        ((TextView) item.findViewById(R.id.tv_speed)).setText(record.status != null ? record.status : "");
                        ((TextView) item.findViewById(R.id.tv_battery)).setText("");
                        ((TextView) item.findViewById(R.id.tv_time_ago)).setText("");
                        ((TextView) item.findViewById(R.id.tv_emp_initials)).setText("✔");
                        
                        attendanceContainer.addView(item);
                    }
                }
            }

            @Override
            public void onFailure(Call<List<AttendanceRecord>> call, Throwable t) {}
        });
    }

    private void fetchLeaveHistory() {
        apiService.getEmployeeLeaveHistory(employeeId).enqueue(new Callback<List<LeaveRecord>>() {
            @Override
            public void onResponse(Call<List<LeaveRecord>> call, Response<List<LeaveRecord>> response) {
                if (response.isSuccessful() && response.body() != null) {
                    leaveContainer.removeAllViews();
                    LayoutInflater inflater = LayoutInflater.from(EmployeeDetailsActivity.this);
                    for (LeaveRecord record : response.body()) {
                        View item = inflater.inflate(R.layout.item_leave, leaveContainer, false);
                        
                        ((TextView) item.findViewById(R.id.tv_leave_type)).setText(record.leaveType);
                        
                        String from = record.startDate != null ? record.startDate.split("T")[0] : "";
                        String to = record.endDate != null ? record.endDate.split("T")[0] : "";
                        ((TextView) item.findViewById(R.id.tv_leave_dates)).setText(from + " → " + to);
                        
                        TextView statusView = item.findViewById(R.id.tv_leave_status);
                        statusView.setText(record.status);
                        
                        if ("Approved".equalsIgnoreCase(record.status)) {
                            statusView.setBackgroundTintList(getColorStateList(R.color.green_accent));
                        } else if (record.status.startsWith("Pending")) {
                            statusView.setBackgroundTintList(getColorStateList(R.color.orange_accent));
                        } else {
                            statusView.setBackgroundTintList(getColorStateList(R.color.red_accent));
                        }
                        
                        leaveContainer.addView(item);
                    }
                }
            }

            @Override
            public void onFailure(Call<List<LeaveRecord>> call, Throwable t) {}
        });
    }
}
