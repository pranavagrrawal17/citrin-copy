package com.citrine.enterprise.fragments;

/**
 * Singleton to track in-memory attendance clock state across fragments.
 */
public class AttendanceState {
    private static AttendanceState instance;
    private boolean clockedIn = false;
    private String clockInTime = null;
    String clockInAddress = "Unknown location";

    public static synchronized AttendanceState getInstance() {
        if (instance == null) {
            instance = new AttendanceState();
        }
        return instance;
    }

    public boolean isClockedIn() { return clockedIn; }
    public String getClockInTime() { return clockInTime; }
    public String getClockInAddress() { return clockInAddress; }
    public void setClockInAddress(String address) { this.clockInAddress = address; }

    public void clockIn(String time, String address) {
        this.clockedIn = true;
        this.clockInTime = time;
        this.clockInAddress = address;
    }

    public void clockOut() {
        this.clockedIn = false;
        this.clockInTime = null;
        this.clockInAddress = "Unknown location";
    }
}
