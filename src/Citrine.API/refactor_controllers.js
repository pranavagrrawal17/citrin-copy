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
            
            // Replace Guid.Parse with int.Parse
            content = content.replace(/Guid\.Parse\(/g, 'int.Parse(');
            
            // Replace Guid.Empty with 0
            content = content.replace(/Guid\.Empty/g, '0');
            
            // Fix EmployeeController ?? Operator
            content = content.replace(/Id = request\.DepartmentId \?\? Guid\.NewGuid\(\)/g, 'Id = request.DepartmentId ?? 0');

            if (content !== original) {
                fs.writeFileSync(fullPath, content);
                console.log('Updated Controller:', fullPath);
            }
        }
    }
}

replaceInFiles(path.join(__dirname, '..'));
