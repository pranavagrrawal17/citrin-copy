package com.citrine.enterprise.models;

public class CheckOutRequest {
    public double latitude;
    public double longitude;
    public String address;
    public String selfieBase64;
    public boolean isMockLocation;

    public CheckOutRequest(double lat, double lng, String addr, String base64, boolean mock) {
        this.latitude = lat;
        this.longitude = lng;
        this.address = addr;
        this.selfieBase64 = base64;
        this.isMockLocation = mock;
    }
}
