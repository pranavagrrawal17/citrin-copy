package com.citrine.enterprise.network;

import com.citrine.enterprise.models.LoginRequest;
import com.citrine.enterprise.models.LoginResponse;

import retrofit2.Call;
import retrofit2.http.Body;
import retrofit2.http.POST;
import retrofit2.http.GET;
import com.citrine.enterprise.models.CheckInRequest;
import com.citrine.enterprise.models.CheckOutRequest;
import com.citrine.enterprise.models.AttendanceRecord;

public interface ApiService {
    
    @POST("auth/login")
    Call<LoginResponse> login(@Body LoginRequest request);

    @GET("attendance/active")
    Call<AttendanceRecord> getActiveRecord();

    @POST("attendance/check-in")
    Call<AttendanceRecord> checkIn(@Body CheckInRequest request);

    @POST("attendance/check-out")
    Call<AttendanceRecord> checkOut(@Body CheckOutRequest request);

    @GET("attendance/today")
    Call<java.util.List<AttendanceRecord>> getTodayCheckins();

    @GET("leave/my-leaves")
    Call<java.util.List<com.citrine.enterprise.models.LeaveRecord>> getMyLeaves();

    @POST("leave/apply")
    Call<com.citrine.enterprise.models.LeaveRecord> applyLeave(@Body com.citrine.enterprise.models.ApplyLeaveRequest request);

    @retrofit2.http.DELETE("leave/{id}")
    Call<Void> cancelLeave(@retrofit2.http.Path("id") String id);

    @GET("attendance/employee/{id}/history")
    Call<java.util.List<AttendanceRecord>> getEmployeeAttendanceHistory(@retrofit2.http.Path("id") String employeeId);

    @GET("leave/employee/{id}/history")
    Call<java.util.List<com.citrine.enterprise.models.LeaveRecord>> getEmployeeLeaveHistory(@retrofit2.http.Path("id") String employeeId);

    @GET("employee/{id}")
    Call<com.citrine.enterprise.models.Employee> getEmployeeDetails(@retrofit2.http.Path("id") String employeeId);

    @GET("employee")
    Call<java.util.List<com.citrine.enterprise.models.Employee>> getEmployees();

    @GET("leave/pending")
    Call<java.util.List<com.citrine.enterprise.models.LeaveRecord>> getPendingLeaves();

    @GET("leave/all")
    Call<java.util.List<com.citrine.enterprise.models.LeaveRecord>> getAllLeaves();

    @POST("leave/action")
    Call<com.citrine.enterprise.models.LeaveRecord> actionLeave(@Body com.citrine.enterprise.models.ApproveLeaveRequest request);
}
