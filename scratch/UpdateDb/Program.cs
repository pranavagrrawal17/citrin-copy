using System;
using System.Data.SqlClient;

class Program
{
    static void Main()
    {
        var connectionString = "Server=103.174.103.61,5320;Database=ERP;Persist Security Info=True;User ID=sa;Password=cQE5@yT8vds#K6y;MultipleActiveResultSets=True;TrustServerCertificate=True;";
        using (var connection = new SqlConnection(connectionString))
        {
            connection.Open();
            var updateCommand = new SqlCommand(@"
                WITH CTE AS (
                    SELECT TOP 5 WorkLocation 
                    FROM tblUsersRegistration 
                    WHERE (RoleId != 1 AND RoleId != 3 AND RoleId != 4) -- Non-admins
                    AND Username IS NOT NULL 
                    AND Username != ''
                )
                UPDATE CTE SET WorkLocation = 1;
            ", connection);
            updateCommand.ExecuteNonQuery();

            var selectCommand = new SqlCommand(@"
                SELECT Username, Email, FirstName 
                FROM tblUsersRegistration 
                WHERE WorkLocation = 1;
            ", connection);
            
            using (var reader = selectCommand.ExecuteReader())
            {
                Console.WriteLine("The following users have been set to 'Out of Office' (WorkLocation = 1):");
                while (reader.Read())
                {
                    Console.WriteLine($"- Username: {reader["Username"]}, Email: {reader["Email"]}, Name: {reader["FirstName"]}");
                }
            }
        }
    }
}
