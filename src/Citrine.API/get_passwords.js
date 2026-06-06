const sql = require('mssql');
const config = {
    user: 'sa',
    password: 'cQE5@yT8vds#K6y',
    server: '103.174.103.61',
    port: 5320,
    database: 'ERP',
    options: { encrypt: true, trustServerCertificate: true }
};

async function getPasswords() {
    try {
        await sql.connect(config);
        const result = await sql.query(`
            SELECT TOP 5 Username, Email, Password, FirstName 
            FROM tblUsersRegistration 
            WHERE FirstName LIKE '%Rajkumar%'
        `);
        console.log(result.recordset);
    } catch (err) {
        console.error(err);
    } finally {
        sql.close();
    }
}
getPasswords();
