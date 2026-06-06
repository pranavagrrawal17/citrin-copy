using System;
using System.Data.SqlClient;

var connectionString = "Server=103.174.103.61,5320;Database=ERP;User ID=sa;Password=cQE5@yT8vds#K6y;MultipleActiveResultSets=True;TrustServerCertificate=True;";
using (var connection = new SqlConnection(connectionString))
{
    connection.Open();
    var command = connection.CreateCommand();
    command.CommandText = "SELECT COLUMN_NAME, DATA_TYPE FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'tblUsersRegistration'";
    using (var reader = command.ExecuteReader())
    {
        while (reader.Read())
        {
            Console.WriteLine($"{reader.GetString(0)} ({reader.GetString(1)})");
        }
    }
}
