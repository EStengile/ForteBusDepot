using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// The passenger's own tickets, and the way in to each boarding pass.
    ///
    /// CHANGE SPECIFICATION v2.0 ADDENDUM A, sections A1 and A3
    /// -------------------------------------------------------
    /// Booking redirects straight to the new pass, but a passenger coming back the next
    /// morning needs a way to find it again - without being asked for a reference they
    /// would have to go and look up. The list is keyed off the signed-in email, so
    /// nothing is typed.
    ///
    /// Upcoming trips first, because a pass is something you need shortly before you
    /// travel; past trips stay listed underneath as a record.
    /// </summary>
    public partial class MyTickets : System.Web.UI.Page
    {
        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;

            string email = Convert.ToString(Session["Email"]);
            if (string.IsNullOrWhiteSpace(email))
            {
                Response.Redirect("~/Login.aspx");
                return;
            }

            try { LoadTickets(email); }
            catch (SqlException)
            {
                ShowEmpty("Your tickets could not be loaded just now. Please try again in a moment.");
            }
        }

        private void LoadTickets(string email)
        {
            const string query = @"
                SELECT t.TicketReference, t.SeatNumber, t.PaymentStatus, t.BoardingStatus,
                       r.StartLocation, r.EndLocation,
                       s.DepartureDate, s.DepartureTime
                FROM   Tickets    t
                       INNER JOIN Passengers p ON p.PassengerID = t.PassengerID
                       INNER JOIN Schedules  s ON s.ScheduleID  = t.ScheduleID
                       INNER JOIN Routes     r ON r.RouteID     = s.RouteID
                WHERE  p.Email = @Email
                  AND  t.TicketReference IS NOT NULL
                ORDER BY CASE WHEN s.DepartureDate >= CAST(GETDATE() AS DATE) THEN 0 ELSE 1 END,
                         s.DepartureDate, s.DepartureTime";

            var table = new DataTable();

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@Email", SqlDbType.VarChar, 100).Value = email;
                using (var adapter = new SqlDataAdapter(cmd)) adapter.Fill(table);
            }

            if (table.Rows.Count == 0)
            {
                ShowEmpty("You have no tickets yet. Once you book a trip its boarding pass will appear here.");
                return;
            }

            // The display columns are built here rather than in the markup, so the
            // template stays readable and the formatting is testable in one place.
            table.Columns.Add("Journey", typeof(string));
            table.Columns.Add("WhenText", typeof(string));
            table.Columns.Add("IsPaid", typeof(bool));
            table.Columns.Add("IsBoarded", typeof(bool));

            foreach (DataRow row in table.Rows)
            {
                DateTime date = Convert.ToDateTime(row["DepartureDate"]);
                var departure = (TimeSpan)row["DepartureTime"];

                row["Journey"] = Convert.ToString(row["StartLocation"]).Trim() + " to "
                               + Convert.ToString(row["EndLocation"]).Trim();

                string whenText = date.ToString("ddd dd MMM", CultureInfo.CurrentCulture)
                                + ", departs " + departure.ToString(@"hh\:mm");

                if (date.Date < DateTime.Today) whenText += "  ·  past trip";
                row["WhenText"] = whenText;

                row["IsPaid"] = string.Equals(Convert.ToString(row["PaymentStatus"]), "Paid",
                                              StringComparison.OrdinalIgnoreCase);
                row["IsBoarded"] = string.Equals(Convert.ToString(row["BoardingStatus"]), "Boarded",
                                                 StringComparison.OrdinalIgnoreCase);
            }

            rptTickets.DataSource = table;
            rptTickets.DataBind();
        }

        private void ShowEmpty(string message)
        {
            rptTickets.Visible = false;
            pnlEmpty.Visible = true;
            litEmpty.Text = Server.HtmlEncode(message);
        }
    }
}
