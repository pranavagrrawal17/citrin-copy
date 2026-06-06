package com.citrine.enterprise.fragments;

import android.content.Intent;
import android.os.Bundle;
import android.view.*;
import android.widget.*;
import androidx.fragment.app.Fragment;
import com.citrine.enterprise.LoginActivity;
import com.citrine.enterprise.R;
import com.citrine.enterprise.SessionManager;
import java.text.SimpleDateFormat;
import java.util.*;

public class DashboardFragment extends Fragment {

    @Override
    public View onCreateView(LayoutInflater inflater, ViewGroup container, Bundle savedInstanceState) {
        View view = inflater.inflate(R.layout.fragment_dashboard, container, false);

        SessionManager session = new SessionManager(requireContext());

        TextView tvWelcome = view.findViewById(R.id.tv_welcome_name);
        TextView tvDept = view.findViewById(R.id.tv_dept);
        TextView tvEmail = view.findViewById(R.id.tv_email);
        TextView tvInitials = view.findViewById(R.id.tv_initials);
        TextView tvDate = view.findViewById(R.id.tv_date);
        TextView tvStatus = view.findViewById(R.id.tv_status);
        TextView tvEmpId = view.findViewById(R.id.tv_emp_id);
        Button btnLogout = view.findViewById(R.id.btn_logout);

        tvWelcome.setText("Welcome, " + session.getName() + "!");
        tvDept.setText(session.getDept() + " · " + session.getRole());
        tvEmail.setText(session.getEmail());
        tvInitials.setText(session.getInitials());
        tvEmpId.setText("ID: " + session.getEmpId());

        SimpleDateFormat sdf = new SimpleDateFormat("EEEE, d MMMM yyyy", Locale.getDefault());
        tvDate.setText(sdf.format(new Date()));

        // Check attendance status
        AttendanceState state = AttendanceState.getInstance();
        if (state.isClockedIn()) {
            tvStatus.setText("● Clocked In");
            tvStatus.setTextColor(getResources().getColor(R.color.green_accent, null));
        } else {
            tvStatus.setText("○ Not Clocked In");
            tvStatus.setTextColor(getResources().getColor(R.color.text_secondary, null));
        }

        btnLogout.setOnClickListener(v -> {
            session.logout();
            startActivity(new Intent(requireContext(), LoginActivity.class));
            requireActivity().finish();
        });

        return view;
    }
}
