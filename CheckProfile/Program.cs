using Microsoft.Data.SqlClient;

var connStr = "Server=103.174.103.61,5320;Database=ERP;User ID=sa;Password=cQE5@yT8vds#K6y;TrustServerCertificate=True;";
using var conn = new SqlConnection(connStr);
await conn.OpenAsync();

// Check Employees table in our Citrine DB to see how email vs username maps
var cmd = conn.CreateCommand();
cmd.CommandText = "SELECT TOP 10 Email FROM Employees ORDER BY Email";
using var reader = await cmd.ExecuteReaderAsync();
Console.WriteLine("=== Citrine Employees (our DB) Email field ===");
while (await reader.ReadAsync()) {
    Console.WriteLine($"  [{(reader.IsDBNull(0) ? "NULL" : reader.GetString(0))}]");
}
reader.Close();

// Show matching pattern
var cmd2 = conn.CreateCommand();
cmd2.CommandText = @"SELECT TOP 5 e.Email as CitrineEmail, u.Username, u.Email as CompanyEmail, u.ProfileImagePath
FROM Employees e 
LEFT JOIN tblUsersRegistration u ON u.Username = e.Email OR u.Email = e.Email
WHERE u.ProfileImagePath IS NOT NULL AND u.ProfileImagePath != ''";
using var r2 = await cmd2.ExecuteReaderAsync();
Console.WriteLine("\n=== Matched employees with profile images ===");
while (await r2.ReadAsync()) {
    Console.WriteLine($"  CitrineEmail=[{(r2.IsDBNull(0)?"NULL":r2.GetString(0))}] Username=[{(r2.IsDBNull(1)?"NULL":r2.GetString(1))}] Path=[{(r2.IsDBNull(3)?"NULL":r2.GetString(3))}]");
}
