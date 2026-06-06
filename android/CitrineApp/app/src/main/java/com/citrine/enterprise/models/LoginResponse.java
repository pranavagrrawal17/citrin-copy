package com.citrine.enterprise.models;

public class LoginResponse {
    private String token;
    private String refreshToken;
    private String email;
    private String role;
    private String userId;
    private String firstName;
    private String lastName;

    public String getToken() { return token; }
    public String getEmail() { return email; }
    public String getRole() { return role; }
    public String getUserId() { return userId; }
    public String getFirstName() { return firstName; }
    public String getLastName() { return lastName; }
}
