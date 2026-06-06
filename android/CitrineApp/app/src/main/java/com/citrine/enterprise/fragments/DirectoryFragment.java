package com.citrine.enterprise.fragments;

import android.content.Intent;
import android.os.Bundle;
import android.text.Editable;
import android.text.TextWatcher;
import android.view.*;
import android.widget.*;
import androidx.fragment.app.Fragment;
import com.citrine.enterprise.EmployeeDetailsActivity;
import com.citrine.enterprise.R;
import com.citrine.enterprise.models.Employee;
import com.citrine.enterprise.network.ApiClient;
import com.citrine.enterprise.network.ApiService;

import java.util.*;

import retrofit2.Call;
import retrofit2.Callback;
import retrofit2.Response;

public class DirectoryFragment extends Fragment {

    private final List<Employee> employees = new ArrayList<>();
    private LinearLayout employeeList;
    private LayoutInflater inflater2;
    private final List<Employee> filtered = new ArrayList<>();

    @Override
    public View onCreateView(LayoutInflater inflater, ViewGroup container, Bundle savedInstanceState) {
        View view = inflater.inflate(R.layout.fragment_directory, container, false);
        employeeList = view.findViewById(R.id.employee_list);
        inflater2 = inflater;

        fetchEmployees();

        EditText etSearch = view.findViewById(R.id.et_search);
        etSearch.addTextChangedListener(new TextWatcher() {
            public void beforeTextChanged(CharSequence s, int st, int c, int a) {}
            public void onTextChanged(CharSequence s, int st, int b, int c) {
                filterList(s.toString());
            }
            public void afterTextChanged(Editable s) {}
        });

        return view;
    }

    private void fetchEmployees() {
        ApiService apiService = ApiClient.getClient(requireContext()).create(ApiService.class);
        apiService.getEmployees().enqueue(new Callback<List<Employee>>() {
            @Override
            public void onResponse(Call<List<Employee>> call, Response<List<Employee>> response) {
                if (response.isSuccessful() && response.body() != null) {
                    employees.clear();
                    employees.addAll(response.body());
                    filtered.clear();
                    filtered.addAll(employees);
                    renderList();
                }
            }

            @Override
            public void onFailure(Call<List<Employee>> call, Throwable t) {
                if (getContext() != null) {
                    Toast.makeText(getContext(), "Failed to fetch directory", Toast.LENGTH_SHORT).show();
                }
            }
        });
    }

    private void filterList(String query) {
        filtered.clear();
        for (Employee emp : employees) {
            String name = (emp.firstName + " " + (emp.lastName != null ? emp.lastName : "")).toLowerCase();
            String dept = emp.department != null ? emp.department.toLowerCase() : "";
            String role = emp.role != null ? emp.role.toLowerCase() : "";
            if (query.isEmpty() || name.contains(query.toLowerCase())
                    || dept.contains(query.toLowerCase())
                    || role.contains(query.toLowerCase())) {
                filtered.add(emp);
            }
        }
        renderList();
    }

    private void renderList() {
        employeeList.removeAllViews();
        for (Employee emp : filtered) {
            View item = inflater2.inflate(R.layout.item_employee, employeeList, false);
            
            String name = emp.firstName + " " + (emp.lastName != null ? emp.lastName : "");
            String initials = String.valueOf(emp.firstName.charAt(0));
            if (emp.lastName != null && !emp.lastName.isEmpty()) {
                initials += emp.lastName.charAt(0);
            }
            
            ((TextView) item.findViewById(R.id.tv_initials)).setText(initials);
            ((TextView) item.findViewById(R.id.tv_name)).setText(name);
            ((TextView) item.findViewById(R.id.tv_role)).setText((emp.role != null ? emp.role : "Employee") + " · " + (emp.department != null ? emp.department : "General"));
            ((TextView) item.findViewById(R.id.tv_email)).setText(emp.email);
            
            item.setOnClickListener(v -> {
                Intent intent = new Intent(requireContext(), EmployeeDetailsActivity.class);
                intent.putExtra("employeeId", emp.id);
                startActivity(intent);
            });
            
            employeeList.addView(item);
        }
    }
}
