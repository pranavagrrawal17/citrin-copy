using System.Data.SqlClient;

var connectionString = "Server=103.174.103.61,5320;Database=ERP;Persist Security Info=True;User ID=sa;Password=cQE5@yT8vds#K6y;MultipleActiveResultSets=True;TrustServerCertificate=True;";
using (var connection = new SqlConnection(connectionString))
{
    connection.Open();
    var command = new SqlCommand("IF COL_LENGTH('tblUsersRegistration', 'WorkLocation') IS NULL BEGIN ALTER TABLE tblUsersRegistration ADD WorkLocation INT NOT NULL DEFAULT 0; END", connection);
    command.ExecuteNonQuery();
    Console.WriteLine("Added WorkLocation column!");
}
