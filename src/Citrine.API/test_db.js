const sql = require('mssql');
const config = {
    user: 'sa',
    password: 'Your_password123',
    server: 'localhost',
    database: 'CitrineDb',
    options: { encrypt: false, trustServerCertificate: true }
};
async function run() {
    try {
        await sql.connect(config);
        const res = await sql.query(`
            SELECT COLUMN_NAME, is_computed 
            FROM sys.columns 
            WHERE object_id = OBJECT_ID('tblLeaveBalance')
        `);
        console.table(res.recordset);
    } catch(e) { console.error(e); } finally { sql.close(); }
}
run();
