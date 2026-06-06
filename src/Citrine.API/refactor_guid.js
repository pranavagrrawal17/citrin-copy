const fs = require('fs');
const path = require('path');

function replaceInFiles(dir) {
    const files = fs.readdirSync(dir);
    for (const file of files) {
        const fullPath = path.join(dir, file);
        if (fs.statSync(fullPath).isDirectory()) {
            if (!fullPath.includes('obj') && !fullPath.includes('bin') && !fullPath.includes('.git') && !fullPath.includes('Migrations')) {
                replaceInFiles(fullPath);
            }
        } else if (fullPath.endsWith('.cs')) {
            let content = fs.readFileSync(fullPath, 'utf8');
            let original = content;
            
            // Replace Guid Id with int Id
            content = content.replace(/public Guid Id /g, 'public int Id ');
            content = content.replace(/public Guid\? Id /g, 'public int? Id ');
            
            // Replace Guid EmployeeId with int EmployeeId
            content = content.replace(/public Guid EmployeeId /g, 'public int EmployeeId ');
            content = content.replace(/public Guid\? EmployeeId /g, 'public int? EmployeeId ');
            
            // Replace Guid DepartmentId
            content = content.replace(/public Guid DepartmentId /g, 'public int DepartmentId ');
            content = content.replace(/public Guid\? DepartmentId /g, 'public int? DepartmentId ');
            
            // Replace ManagerId (wait it's already int?)
            
            // Interfaces and Methods
            content = content.replace(/Task<([A-Za-z]+)\?> GetByIdAsync\(Guid id\)/g, 'Task<$1?> GetByIdAsync(int id)');
            content = content.replace(/Task<([A-Za-z]+)\?> GetByIdWithBalanceAsync\(Guid id\)/g, 'Task<$1?> GetByIdWithBalanceAsync(int id)');
            content = content.replace(/Guid employeeId/g, 'int employeeId');
            content = content.replace(/System.Guid id/g, 'int id');
            content = content.replace(/Guid id/g, 'int id');
            content = content.replace(/Guid\? id/g, 'int? id');
            
            // Specific model fields
            content = content.replace(/public Guid UserId/g, 'public int UserId');
            content = content.replace(/public Guid\? ManagerApprovedById/g, 'public int? ManagerApprovedById');
            content = content.replace(/public Guid\? HRApprovedById/g, 'public int? HRApprovedById');
            content = content.replace(/public Guid\? ApprovedById/g, 'public int? ApprovedById');
            content = content.replace(/public Guid LeaveRequestId/g, 'public int LeaveRequestId');

            // Remove Guid.NewGuid() initializations for Id
            content = content.replace(/= Guid\.NewGuid\(\);/g, '');

            if (content !== original) {
                fs.writeFileSync(fullPath, content);
                console.log('Updated:', fullPath);
            }
        }
    }
}

replaceInFiles(path.join(__dirname, '..'));
