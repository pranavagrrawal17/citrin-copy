const sql = require('mssql');
const config = { user: 'sa', password: 'cQE5@yT8vds#K6y', server: '103.174.103.61', port: 5320, database: 'ERP', options: { encrypt: true, trustServerCertificate: true } };

async function checkData() {
    try {
        await sql.connect(config);
        let res = await sql.query(`SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'tblLeaves'`);
        console.log("tblLeaves:", res.recordset.map(r => r.COLUMN_NAME));
        res = await sql.query(`SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'tblLeaveBalance'`);
        console.log("tblLeaveBalance:", res.recordset.map(r => r.COLUMN_NAME));
    } catch (err) { console.error(err); } finally { sql.close(); }
}
checkData();
