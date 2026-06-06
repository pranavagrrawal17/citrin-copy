using System;
using System.Data.SqlClient;

class Program
{
    static void Main()
    {
        string connStr = "Server=103.174.103.61,5320;Database=ERP;User ID=sa;Password=cQE5@yT8vds#K6y;TrustServerCertificate=True;";
        using (SqlConnection conn = new SqlConnection(connStr))
        {
            conn.Open();
            SqlCommand cmd = new SqlCommand("SELECT top 1 * FROM tblUsersRegistration", conn);
            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    Console.WriteLine($"{reader.GetName(i)} - {reader.GetFieldType(i)}");
                }
            }
        }
    }
}
