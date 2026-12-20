using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Web;

namespace ForteBusDepot.Web
{
    public static class AuditLog
    {
        public static void Write(string action)
        {
            try
            {
                int userId;
                object sessionUserId = HttpContext.Current == null || HttpContext.Current.Session == null
                    ? null : HttpContext.Current.Session["UserID"];
                int? actorId = sessionUserId != null && int.TryParse(sessionUserId.ToString(), out userId) ? (int?)userId : null;

                using (var connection = new SqlConnection(ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString))
                using (var command = new SqlCommand(@"INSERT INTO dbo.AuditLogs (UserID, ActionPerformed, ActionDate)
                    VALUES (@UserID, @ActionPerformed, GETDATE())", connection))
                {
                    command.Parameters.AddWithValue("@UserID", (object)actorId ?? DBNull.Value);
                    command.Parameters.AddWithValue("@ActionPerformed", action ?? "System activity");
                    connection.Open();
                    command.ExecuteNonQuery();
                }
            }
            catch (SqlException)
            {
                // Auditing must never make a completed user action fail.
            }
        }
    }
}
