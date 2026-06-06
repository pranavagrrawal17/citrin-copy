package com.citrine.enterprise;

import android.content.Intent;
import android.os.Bundle;
import android.view.MenuItem;
import androidx.annotation.NonNull;
import androidx.appcompat.app.AppCompatActivity;
import androidx.fragment.app.Fragment;

import com.citrine.enterprise.fragments.AdminFragment;
import com.citrine.enterprise.fragments.AttendanceFragment;
import com.citrine.enterprise.fragments.DashboardFragment;
import com.citrine.enterprise.fragments.DirectoryFragment;
import com.citrine.enterprise.fragments.LeaveFragment;
import com.google.android.material.bottomnavigation.BottomNavigationView;

public class MainActivity extends AppCompatActivity {

    private SessionManager sessionManager;
    private BottomNavigationView bottomNavigationView;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        
        sessionManager = new SessionManager(this);
        if (!sessionManager.isLoggedIn()) {
            startActivity(new Intent(this, LoginActivity.class));
            finish();
            return;
        }

        setContentView(R.layout.activity_main);

        bottomNavigationView = findViewById(R.id.bottom_navigation);
        
        // Setup bottom navigation listener
        bottomNavigationView.setOnItemSelectedListener(item -> {
            Fragment selectedFragment = null;
            
            int itemId = item.getItemId();
            if (itemId == R.id.nav_dashboard) {
                selectedFragment = new DashboardFragment();
            } else if (itemId == R.id.nav_attendance) {
                selectedFragment = new AttendanceFragment();
            } else if (itemId == R.id.nav_leave) {
                selectedFragment = new LeaveFragment();
            } else if (itemId == R.id.nav_directory) {
                selectedFragment = new DirectoryFragment();
            } else if (itemId == R.id.nav_admin) {
                selectedFragment = new AdminFragment();
            }

            if (selectedFragment != null) {
                getSupportFragmentManager().beginTransaction()
                        .replace(R.id.fragment_container, selectedFragment)
                        .commit();
            }
            return true;
        });

        // Setup role-based access for Admin tab
        String role = sessionManager.getRole();
        if ("Admin".equals(role) || "Manager".equals(role)) {
            bottomNavigationView.getMenu().findItem(R.id.nav_admin).setVisible(true);
        } else {
            bottomNavigationView.getMenu().findItem(R.id.nav_admin).setVisible(false);
        }

        // Set default fragment
        if (savedInstanceState == null) {
            bottomNavigationView.setSelectedItemId(R.id.nav_dashboard);
        }
    }
}
