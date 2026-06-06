package com.citrine.enterprise.models;

public class ApproveLeaveRequest {
    public String leaveRequestId;
    public boolean approve;
    public String rejectionReason;

    public ApproveLeaveRequest(String leaveRequestId, boolean approve, String rejectionReason) {
        this.leaveRequestId = leaveRequestId;
        this.approve = approve;
        this.rejectionReason = rejectionReason;
    }
}
