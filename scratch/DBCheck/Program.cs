using System;
using Microsoft.Data.SqlClient;

string connStr = "Server=103.174.103.61,5320;Database=ERP;Persist Security Info=True;User ID=sa;Password=cQE5@yT8vds#K6y;MultipleActiveResultSets=True;TrustServerCertificate=True;";

string[] tables = new[] { "tblUsersRegistration", "tblBranches", "tblLeaves", "tblLeaveBalance", "AttendanceRecords", "LocationLogs" };

using (var connection = new SqlConnection(connStr))
{
    connection.Open();
    foreach(var table in tables) 
    {
        Console.WriteLine($"\n--- Columns for {table} ---");
        string query = "SELECT COLUMN_NAME, DATA_TYPE FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = @Table";
        using (var command = new SqlCommand(query, connection))
        {
            command.Parameters.AddWithValue("@Table", table);
            using (var reader = command.ExecuteReader())
            {
                if (!reader.HasRows) Console.WriteLine("(Table not found)");
                while (reader.Read())
                {
                    Console.WriteLine($"- {reader["COLUMN_NAME"]} ({reader["DATA_TYPE"]})");
                }
            }
        }
    }
}
