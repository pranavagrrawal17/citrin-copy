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

async function testConnection() {
    try {
        console.log(`Connecting to SQL Server at ${config.server}:${config.port}...`);
        let pool = await sql.connect(config);
        console.log("Connection successful!");
        let result = await pool.request().query("SELECT @@VERSION AS version");
        console.dir(result.recordset);
        pool.close();
    } catch (err) {
        console.error("Connection failed:", err.message);
        if (err.originalError) {
            console.error("Details:", err.originalError.message);
        }
    }
}

testConnection();
