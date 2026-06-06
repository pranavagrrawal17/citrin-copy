using System;
using Microsoft.Data.SqlClient;

class Program
{
    static void Main()
    {
        string connStr = "Server=103.174.103.61,5320;Database=ERP;User ID=sa;Password=cQE5@yT8vds#K6y;TrustServerCertificate=True;";
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            conn.Open();
            
            Console.WriteLine("--- Users in tblUsersRegistration with FirstName 'TestEF' ---");
            using (SqlCommand cmd = new SqlCommand("SELECT FirstName, Email, BranchId, BranchName FROM tblUsersRegistration WHERE FirstName = 'TestEF'", conn))
            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    var branchId = reader["BranchId"];
                    var branchName = reader["BranchName"];
                    Console.WriteLine($"Name: {reader["FirstName"]}, Email: {reader["Email"]}, BranchId: {(branchId == DBNull.Value ? "NULL" : branchId.ToString())}, BranchName: {(branchName == DBNull.Value ? "NULL" : branchName.ToString())}");
                }
            }
        }
    }
}
