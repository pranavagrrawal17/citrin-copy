package com.citrine.enterprise;

import android.content.Context;
import android.content.SharedPreferences;

public class SessionManager {
    private static final String PREF_NAME = "CitrineSession";
    private static final String KEY_IS_LOGGED_IN = "isLoggedIn";
    private static final String KEY_EMAIL = "email";
    private static final String KEY_NAME = "name";
    private static final String KEY_ROLE = "role";
    private static final String KEY_DEPT = "department";
    private static final String KEY_TOKEN = "token";
    private static final String KEY_EMP_ID = "employeeId";

    private final SharedPreferences prefs;
    private final SharedPreferences.Editor editor;

    public SessionManager(Context context) {
        prefs = context.getSharedPreferences(PREF_NAME, Context.MODE_PRIVATE);
        editor = prefs.edit();
    }

    public void createSession(String email, String name, String role, String dept, String token, String empId) {
        editor.putBoolean(KEY_IS_LOGGED_IN, true);
        editor.putString(KEY_EMAIL, email);
        editor.putString(KEY_NAME, name);
        editor.putString(KEY_ROLE, role);
        editor.putString(KEY_DEPT, dept);
        editor.putString(KEY_TOKEN, token);
        editor.putString(KEY_EMP_ID, empId);
        editor.apply();
    }

    public boolean isLoggedIn() {
        return prefs.getBoolean(KEY_IS_LOGGED_IN, false);
    }

    public String getEmail() { return prefs.getString(KEY_EMAIL, ""); }
    public String getName() { return prefs.getString(KEY_NAME, "User"); }
    public String getRole() { return prefs.getString(KEY_ROLE, "Employee"); }
    public String getDept() { return prefs.getString(KEY_DEPT, ""); }
    public String getToken() { return prefs.getString(KEY_TOKEN, ""); }
    public String getEmpId() { return prefs.getString(KEY_EMP_ID, ""); }

    public String getInitials() {
        String name = getName();
        if (name == null || name.isEmpty()) return "U";
        String[] parts = name.trim().split("\\s+");
        if (parts.length >= 2) {
            return String.valueOf(parts[0].charAt(0)).toUpperCase() +
                   String.valueOf(parts[1].charAt(0)).toUpperCase();
        }
        return String.valueOf(name.charAt(0)).toUpperCase();
    }

    public boolean isAdmin() {
        return "Admin".equalsIgnoreCase(getRole()) || "admin".equalsIgnoreCase(getRole());
    }

    public void logout() {
        editor.clear();
        editor.apply();
    }
}
