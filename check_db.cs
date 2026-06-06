using System;
using System.Data.SqlClient;

class Program
{
    static void Main()
    {
        string connStr = "Server=103.174.103.61,5320;Database=ERP;Persist Security Info=True;User ID=sa;Password=cQE5@yT8vds#K6y;MultipleActiveResultSets=True;TrustServerCertificate=True;";
        using (var conn = new SqlConnection(connStr))
        {
            conn.Open();
            using (var cmd = new SqlCommand("SELECT Id, FirstName, LastName, ManagerName, ManagerId FROM tblUsersRegistration WHERE FirstName = 'Rajkumar'", conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    Console.WriteLine($"Name: {reader["FirstName"]} {reader["LastName"]}, ManagerName: {reader["ManagerName"]}, ManagerId: {reader["ManagerId"]}");
                }
            }
        }
    }
}
