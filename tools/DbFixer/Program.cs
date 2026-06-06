using System;
using Microsoft.Data.SqlClient;

class Program
{
    static void Main()
    {
        string connStr = "Server=103.174.103.61,5320;Database=ERP;Persist Security Info=True;User ID=sa;Password=cQE5@yT8vds#K6y;MultipleActiveResultSets=True;TrustServerCertificate=True;";
        
        using (var conn = new SqlConnection(connStr))
        {
            conn.Open();
            
            // Set Amit Yadav to Manager (Role = 1)
            using (var cmd = new SqlCommand("UPDATE Employees SET Role = 1 WHERE FirstName = 'Amit' AND LastName = 'Yadav'", conn))
            {
                int rows = cmd.ExecuteNonQuery();
                Console.WriteLine($"Updated {rows} Amit Yadavs to Manager (Role = 1)");
            }
        }
    }
}
