const sql = require('mssql');

const config = {
    user: 'sa',
    password: 'cQE5@yT8vds#K6y',
    server: '103.174.103.61',
    port: 5320,
    database: 'ERP',
    options: {
        encrypt: true,
        trustServerCertificate: true
    }
};

async function checkSchema() {
    try {
        await sql.connect(config);
        const result = await sql.query(`
            SELECT COLUMN_NAME, DATA_TYPE 
            FROM INFORMATION_SCHEMA.COLUMNS 
            WHERE TABLE_NAME = 'tblUsersRegistration'
        `);
        console.log(result.recordset);
    } catch (err) {
        console.error(err);
    } finally {
        sql.close();
    }
}

checkSchema();
