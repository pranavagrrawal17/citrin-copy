package com.citrine.enterprise.models;

public class ApplyLeaveRequest {
    public String leaveType;
    public String startDate;
    public String endDate;
    public String reason;

    public ApplyLeaveRequest(String leaveType, String startDate, String endDate, String reason) {
        this.leaveType = leaveType;
        this.startDate = startDate;
        this.endDate = endDate;
        this.reason = reason;
    }
}
