package com.citrine.enterprise.models;

public class CheckInRequest {
    public double latitude;
    public double longitude;
    public String address;
    public String selfieBase64;
    public String deviceInfo;
    public boolean isMockLocation;

    public CheckInRequest(double lat, double lng, String addr, String base64, String devInfo, boolean mock) {
        this.latitude = lat;
        this.longitude = lng;
        this.address = addr;
        this.selfieBase64 = base64;
        this.deviceInfo = devInfo;
        this.isMockLocation = mock;
    }
}
