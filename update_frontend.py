import re

html_path = 'src/Citrine.API/wwwroot/index.html'
app_path = 'src/Citrine.API/wwwroot/app.js'

with open(html_path, 'r') as f:
    html = f.read()

fields = [
    ("EmployeeCode", "text", "Employee Code"),
    ("OfficerFullName", "text", "Officer Full Name"),
    ("Designation", "text", "Designation"),
    ("RoleId", "number", "Role ID"),
    ("DepartmentName", "text", "Department Name"),
    ("SectionName", "text", "Section Name"),
    ("ManagerName", "text", "Manager Name"),
    ("ManagerId", "number", "Manager ID"),
    ("MobileNumber", "text", "Mobile Number"),
    ("Fax", "text", "Fax"),
    ("BranchId", "number", "Branch ID"),
    ("BranchName", "text", "Branch Name"),
    ("CompanyId", "number", "Company ID"),
    ("DOJ", "date", "Date of Joining (DOJ)"),
    ("DOB", "date", "Date of Birth (DOB)"),
    ("Address1", "text", "Address 1"),
    ("Address2", "text", "Address 2"),
    ("MobileNumber2", "text", "Mobile Number 2"),
    ("FatherName", "text", "Father Name"),
    ("MotherName", "text", "Mother Name"),
    ("KeyResponsibilities", "text", "Key Responsibilities"),
    ("AadhaarPath", "text", "Aadhaar Path"),
    ("AadhaarName", "text", "Aadhaar Name"),
    ("PanPath", "text", "Pan Path"),
    ("PanName", "text", "Pan Name"),
    ("ResumePath", "text", "Resume Path"),
    ("ResumeName", "text", "Resume Name"),
    ("TenthMarksheetPath", "text", "10th Marksheet Path"),
    ("TenthMarksheetName", "text", "10th Marksheet Name"),
    ("TwelfthMarksheetPath", "text", "12th Marksheet Path"),
    ("TwelfthMarksheetName", "text", "12th Marksheet Name"),
    ("GraduationMarksheetPath", "text", "Graduation Marksheet Path"),
    ("GraduationMarksheetName", "text", "Graduation Marksheet Name"),
    ("AdditionalCertificatePath", "text", "Additional Certificate Path"),
    ("AdditionalCertificateNames", "text", "Additional Certificate Names")
]

new_inputs = ""
for i in range(0, len(fields), 2):
    new_inputs += '                    <div class="form-row">\n'
    for f in fields[i:i+2]:
        new_inputs += f'''                        <div class="input-group">
                            <label for="new-emp-{f[0]}">{f[2]}</label>
                            <input type="{f[1]}" id="new-emp-{f[0]}" />
                        </div>\n'''
    new_inputs += '                    </div>\n'

# Find the end of the standard inputs (around <p id="add-employee-error")
insert_pos = html.find('<p id="add-employee-error"')
html = html[:insert_pos] + '                    <h4 style="margin: 15px 0 5px 0; border-bottom: 1px solid var(--border-color); padding-bottom: 5px;">Extended Details</h4>\n' + new_inputs + '                    ' + html[insert_pos:]

# For scrolling, make modal bigger and scrollable
html = html.replace('class="modal-content glass-card"', 'class="modal-content glass-card" style="max-height: 90vh; overflow-y: auto; max-width: 800px;"')

with open(html_path, 'w') as f:
    f.write(html)

# Now app.js
with open(app_path, 'r') as f:
    app_js = f.read()

payload_additions = ""
for f in fields:
    dom_id = f"new-emp-{f[0]}"
    payload_additions += f'                {f[0]}: document.getElementById("{dom_id}").value || null,\n'

payload_start = app_js.find('role: "Employee"')
payload_end = app_js.find('}', payload_start)

app_js = app_js[:payload_end] + ",\n" + payload_additions + app_js[payload_end:]

with open(app_path, 'w') as f:
    f.write(app_js)

print("Done generating fields")
