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
            
            // Fix BaseApiController UserId
            content = content.replace(/protected Guid UserId/g, 'protected int UserId');
            // Fix LocationHub UserId
            content = content.replace(/var userId = Guid\.Parse/g, 'var userId = int.Parse');
            content = content.replace(/Guid employeeId/g, 'int employeeId');
            
            // Controller parameters
            content = content.replace(/Guid id/g, 'int id');
            content = content.replace(/Guid\? id/g, 'int? id');
            content = content.replace(/Guid leaveId/g, 'int leaveId');

            if (content !== original) {
                fs.writeFileSync(fullPath, content);
                console.log('Updated:', fullPath);
            }
        }
    }
}

replaceInFiles(path.join(__dirname, '..'));
