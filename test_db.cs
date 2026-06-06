using System;
using Microsoft.Data.SqlClient;

class Program
{
    static void Main()
    {
        string connStr = "Server=103.174.103.61,5320;Database=ERP;Persist Security Info=True;User ID=sa;Password=cQE5@yT8vds#K6y;MultipleActiveResultSets=True;TrustServerCertificate=True;Connection Timeout=5;";
        try
        {
            using var connection = new SqlConnection(connStr);
            connection.Open();
            Console.WriteLine("SUCCESS! The database password cQE5@yT8vds#K6y is CORRECT!");
        }
        catch (Exception ex)
        {
            Console.WriteLine("ERROR: " + ex.Message);
        }
    }
}
