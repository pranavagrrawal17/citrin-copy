using System;
using Microsoft.Data.SqlClient;

class Program
{
    static void Main()
    {
        string notifConn = "Server=103.174.103.61,5320;Database=ERP_Notifications;Persist Security Info=True;User ID=sa;Password=cQE5@yT8vds#K6y;MultipleActiveResultSets=True;TrustServerCertificate=True;";
        using (SqlConnection conn = new SqlConnection(notifConn))
        {
            conn.Open();
            SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM Notifications", conn);
            int count = (int)cmd.ExecuteScalar();
            Console.WriteLine($"Notification count: {count}");
        }
    }
}
