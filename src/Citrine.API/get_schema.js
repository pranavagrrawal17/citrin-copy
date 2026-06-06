const sql = require('mssql');
const config = {
    user: 'sa',
    password: 'cQE5@yT8vds#K6y',
    server: '103.174.103.61',
    port: 5320,
    database: 'ERP',
    options: { encrypt: true, trustServerCertificate: true }
};

async function getEmployeesWithDob() {
    try {
        await sql.connect(config);
        const result = await sql.query(`
            SELECT TOP 5 FirstName, LastName, DOB, Username
            FROM tblUsersRegistration 
            WHERE DOB IS NOT NULL AND IsActive = 1
        `);
        console.log(result.recordset);
    } catch (err) {
        console.error(err);
    } finally {
        sql.close();
    }
}
getEmployeesWithDob();
