using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Web.UI;
using ForteBusDepot.Core.Payments;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// UC - Pay for a Ticket (card, simulated gateway).
    ///
    /// Sits between Book a Ticket and the boarding pass. A card booking is saved as
    /// PaymentStatus = 'Pending', which holds the seat; this page takes the card
    /// details and only an approved payment turns the ticket 'Paid'. The boarding
    /// pass page refuses to draw the QR code for an unpaid ticket, so the QR code
    /// cannot exist before the payment does.
    ///
    /// SIMULATED - NO PAYMENT PROVIDER IS CONNECTED
    /// --------------------------------------------
    /// The checks are the ones a real gateway's form performs before it sends anything
    /// (Luhn check digit, expiry in the future, CVV length). Any number that passes is
    /// approved, except the documented test number 4000 0000 0000 0002, which is
    /// declined so the alternate flow can be demonstrated.
    ///
    /// NO CARD DATA IS STORED. Only the brand and the last four digits go into
    /// Tickets.PaymentReference, as on any printed card slip. The full number and the
    /// CVV are never written to the database, the audit log or view state.
    /// </summary>
    public partial class CardPayment : System.Web.UI.Page
    {
        /// <summary>Test card that is always declined (alternate flow: payment declined).</summary>
        private const string DeclineTestCard = CardValidator.DeclineTestCard;

        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        private string Reference
        {
            get
            {
                string value = Request.QueryString["ref"];
                return value == null ? string.Empty : value.Trim();
            }
        }

        private string SignedInEmail
        {
            get { return Convert.ToString(Session["Email"]); }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(SignedInEmail))
            {
                // Ends the request here, so no button handler runs without a signed-in passenger.
                Response.Redirect("~/Login.aspx");
                return;
            }

            if (IsPostBack) return;

            try { LoadTicket(); }
            catch (SqlException)
            {
                ShowMissing("Your booking could not be loaded just now. Please try again in a moment.");
            }
        }

        // ------------------------------------------------------------------
        //  LOADING
        // ------------------------------------------------------------------

        private void LoadTicket()
        {
            if (Reference.Length == 0)
            {
                ShowMissing("No booking was specified. Open the ticket from My Tickets.");
                return;
            }

            const string query = @"
                SELECT t.SeatNumber, t.TicketPrice, t.PaymentStatus, t.TicketReference,
                       p.Email, r.StartLocation, r.EndLocation,
                       s.DepartureDate, s.DepartureTime
                FROM   Tickets    t
                       INNER JOIN Passengers p ON p.PassengerID = t.PassengerID
                       INNER JOIN Schedules  s ON s.ScheduleID  = t.ScheduleID
                       INNER JOIN Routes     r ON r.RouteID     = s.RouteID
                WHERE  t.TicketReference = @Reference";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@Reference", SqlDbType.VarChar, 20).Value = Reference;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        ShowMissing("That booking was not found. It may have been cancelled.");
                        return;
                    }

                    if (!string.Equals(Convert.ToString(reader["Email"]), SignedInEmail,
                                       StringComparison.OrdinalIgnoreCase))
                    {
                        ShowMissing("That booking belongs to another passenger.");
                        return;
                    }

                    // Already paid: there is nothing to pay, so go straight to the pass.
                    if (string.Equals(Convert.ToString(reader["PaymentStatus"]), "Paid",
                                      StringComparison.OrdinalIgnoreCase))
                    {
                        GoToPass(false);
                        return;
                    }

                    DateTime date = Convert.ToDateTime(reader["DepartureDate"]);
                    var departure = (TimeSpan)reader["DepartureTime"];

                    litRoute.Text = Server.HtmlEncode(Convert.ToString(reader["StartLocation"]).Trim() + " to "
                                                     + Convert.ToString(reader["EndLocation"]).Trim());
                    litWhen.Text = Server.HtmlEncode(date.ToString("dddd dd MMMM", CultureInfo.CurrentCulture)
                                                    + ", departs " + departure.ToString(@"hh\:mm"));
                    litSeat.Text = Server.HtmlEncode(Convert.ToString(reader["SeatNumber"]));
                    litRef.Text = Server.HtmlEncode(Convert.ToString(reader["TicketReference"]));
                    litAmount.Text = "R " + Convert.ToDecimal(reader["TicketPrice"])
                                         .ToString("0.00", CultureInfo.InvariantCulture);

                    if (string.IsNullOrWhiteSpace(txtCardName.Text))
                        txtCardName.Text = Convert.ToString(Session["FullName"]);

                    pnlPay.Visible = true;
                }
            }
        }

        // ------------------------------------------------------------------
        //  PAY
        // ------------------------------------------------------------------

        protected void btnPay_Click(object sender, EventArgs e)
        {
            // Collapse any run of spaces (including non-breaking spaces pasted from
            // elsewhere) to one, so "Neo  Dinwayo" and "Neo Dinwayo" are the same name.
            string name = Regex.Replace(txtCardName.Text ?? string.Empty, @"[\s\u00A0]+", " ").Trim();
            string number = CardValidator.Normalise(txtCardNumber.Text);
            string expiry = (txtExpiry.Text ?? string.Empty).Trim();
            string cvv = (txtCvv.Text ?? string.Empty).Trim();

            string problem = CardValidator.Validate(name, number, expiry, cvv, DateTime.Today);
            if (problem != null) { Retry(problem); return; }

            if (number == DeclineTestCard)
            {
                AuditLog.Write("Card payment declined (simulated) for ticket " + Reference);
                Retry("Your bank declined this payment. No money was taken and your seat is still held. "
                    + "Try another card, or pay cash at the depot.");
                return;
            }

            string brand = CardValidator.BrandOf(number);
            string last4 = number.Substring(number.Length - 4);
            string paymentRef = "SIM-" + DateTime.Now.ToString("yyMMddHHmmss", CultureInfo.InvariantCulture)
                              + "-" + brand + "-" + last4;

            try
            {
                // One statement: only an unpaid ticket owned by the signed-in passenger
                // can be marked paid. A double click or a second tab matches no row.
                const string update = @"
                    UPDATE t
                       SET t.PaymentStatus    = 'Paid',
                           t.PaymentMethod    = 'Card (simulated)',
                           t.PaymentReference = @PaymentRef,
                           t.PaidAt           = GETDATE()
                      FROM Tickets t
                           INNER JOIN Passengers p ON p.PassengerID = t.PassengerID
                     WHERE t.TicketReference = @Reference
                       AND p.Email = @Email
                       AND ISNULL(t.PaymentStatus, '') <> 'Paid'";

                int rows;
                using (var con = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand(update, con))
                {
                    cmd.Parameters.Add("@PaymentRef", SqlDbType.VarChar, 50).Value = paymentRef;
                    cmd.Parameters.Add("@Reference", SqlDbType.VarChar, 20).Value = Reference;
                    cmd.Parameters.Add("@Email", SqlDbType.VarChar, 100).Value = SignedInEmail;
                    con.Open();
                    rows = cmd.ExecuteNonQuery();
                }

                if (rows == 0)
                {
                    // Either it was paid a moment ago (show the pass) or it no longer exists.
                    LoadTicket();
                    if (pnlPay.Visible) Retry("The payment could not be recorded. Please try again.");
                    return;
                }

                AuditLog.Write("Ticket " + Reference + " paid by card (simulated), " + brand + " ending " + last4);
                GoToPass(true);
            }
            catch (SqlException)
            {
                Retry("The payment could not be recorded. No money was taken - please try again.");
            }
        }

        // ------------------------------------------------------------------
        //  ALTERNATIVES
        // ------------------------------------------------------------------

        /// <summary>Keeps the booking but switches it to cash; the seat stays held.</summary>
        protected void btnPayLater_Click(object sender, EventArgs e)
        {
            try
            {
                ExecuteForOwner(@"
                    UPDATE t SET t.PaymentMethod = 'Cash at depot'
                      FROM Tickets t INNER JOIN Passengers p ON p.PassengerID = t.PassengerID
                     WHERE t.TicketReference = @Reference AND p.Email = @Email
                       AND ISNULL(t.PaymentStatus, '') <> 'Paid'");
                GoToPass(false);
            }
            catch (SqlException)
            {
                Retry("That change could not be saved. Please try again.");
            }
        }

        /// <summary>
        /// Removes an unpaid booking so the seat is released. Only an unpaid, unused
        /// ticket can be removed, so no payment or boarding record is ever lost.
        /// </summary>
        protected void btnCancel_Click(object sender, EventArgs e)
        {
            try
            {
                int rows = ExecuteForOwner(@"
                    DELETE t
                      FROM Tickets t INNER JOIN Passengers p ON p.PassengerID = t.PassengerID
                     WHERE t.TicketReference = @Reference AND p.Email = @Email
                       AND ISNULL(t.PaymentStatus, '') <> 'Paid'
                       AND ISNULL(t.BoardingStatus, '') <> 'Boarded'");

                if (rows > 0) AuditLog.Write("Unpaid ticket " + Reference + " cancelled by the passenger");
                Response.Redirect("~/PassengerPages/BookTicket.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (SqlException)
            {
                Retry("The booking could not be cancelled. Please try again.");
            }
        }

        private int ExecuteForOwner(string sql)
        {
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@Reference", SqlDbType.VarChar, 20).Value = Reference;
                cmd.Parameters.Add("@Email", SqlDbType.VarChar, 100).Value = SignedInEmail;
                con.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        // ------------------------------------------------------------------
        //  HELPERS
        // ------------------------------------------------------------------

        private void GoToPass(bool justPaid)
        {
            Response.Redirect("~/PassengerPages/BoardingPass.aspx?ref=" + Server.UrlEncode(Reference)
                              + (justPaid ? "&paid=1" : string.Empty), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        /// <summary>Shows the problem and redraws the form. The CVV is never sent back.</summary>
        private void Retry(string message)
        {
            lblMessage.Text = Server.HtmlEncode(message);
            lblMessage.Visible = true;
            txtCvv.Text = string.Empty;
            try { LoadTicket(); }
            catch (SqlException) { /* the message above already explains the failure */ }
        }

        private void ShowMissing(string message)
        {
            pnlPay.Visible = false;
            pnlMissing.Visible = true;
            litMissing.Text = Server.HtmlEncode(message);
        }
    }
}
