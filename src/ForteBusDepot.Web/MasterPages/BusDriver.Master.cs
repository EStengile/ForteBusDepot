using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace ForteBusDepot.Web
{
    public partial class BusDriver : System.Web.UI.MasterPage
    {
        /// <summary>
        /// The sidebar identity chip previously carried a hard-coded name
        /// ("Sipho Dlamini") on every driver screen, which contradicted whichever
        /// driver was actually signed in. It is now filled from the signed-in
        /// driver's Users.FullName and cached in session so the lookup happens
        /// once per sign-in rather than on every page load.
        /// </summary>
        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;

            try
            {
                string fullName = ResolveDriverName();
                if (string.IsNullOrWhiteSpace(fullName)) return;

                driverDisplayName.InnerText = fullName;
                driverAvatarInitials.InnerText = Initials(fullName);
            }
            catch (SqlException)
            {
                // A failed name lookup must never stop a driver page from rendering;
                // the chip simply keeps its default text.
            }
        }

        private string ResolveDriverName()
        {
            object cached = Session["DriverFullName"];
            if (cached != null && !string.IsNullOrWhiteSpace(cached.ToString()))
                return cached.ToString();

            object sessionDriverId = Session["DriverID"];
            int driverId;
            if (sessionDriverId == null || !int.TryParse(sessionDriverId.ToString(), out driverId))
                return null;

            const string query = @"
                SELECT u.FullName
                FROM   Drivers d
                       INNER JOIN Users u ON d.UserID = u.UserID
                WHERE  d.DriverID = @DriverID";

            using (var con = new SqlConnection(ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@DriverID", SqlDbType.Int).Value = driverId;
                con.Open();

                object result = cmd.ExecuteScalar();
                if (result == null || result == DBNull.Value) return null;

                string fullName = Convert.ToString(result).Trim();
                Session["DriverFullName"] = fullName;
                return fullName;
            }
        }

        /// <summary>First letter of the first and last name, for the avatar circle.</summary>
        private static string Initials(string fullName)
        {
            string[] parts = fullName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "D";
            if (parts.Length == 1) return parts[0].Substring(0, 1).ToUpperInvariant();
            return (parts[0].Substring(0, 1) + parts[parts.Length - 1].Substring(0, 1)).ToUpperInvariant();
        }

        protected void btnLogout_Click(object sender, EventArgs e)
        {
            Auth.SignOut(Context);
            Response.Redirect("~/Login.aspx");
        }
    }
}
