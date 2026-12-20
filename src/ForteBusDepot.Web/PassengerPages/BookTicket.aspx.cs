using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;
using ForteBusDepot.Web;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// UC - Book a ticket.
    ///
    /// CHANGE SPECIFICATION v1.0 Part 5.1 - REPAIR
    /// -------------------------------------------
    /// The Sprint 1 page could not save a single ticket. Three faults, all fixed here:
    ///   1. The INSERT declared @Price but never added the parameter, so every save
    ///      threw before reaching the database.
    ///   2. @PassengerID was passed as DBNull into a NOT NULL column - it read
    ///      Session["PassengerID"], which nothing ever sets.
    ///   3. Nothing checked whether the seat was already sold or the bus already full.
    ///
    /// CHANGE SPECIFICATION v2.0 ADDENDUM A, sections A1 and A3
    /// -------------------------------------------------------
    /// The page also stopped asking for things the system knows. It used to collect
    /// name, phone, email, seat number and price by hand. Now:
    ///   * the passenger record is found-or-created from the signed-in user;
    ///   * the seat is the next one free, changeable from a list of seats that are
    ///     actually available - a taken seat is not offered, so it cannot be chosen;
    ///   * the fare comes from SystemSettings.DefaultTicketPrice;
    ///   * the reference and the boarding-pass signature are generated.
    /// Nothing on this screen is an identifier the passenger has to know.
    ///
    /// The whole booking runs in ONE transaction. A ticket without a passenger, or a
    /// passenger created for a booking that then failed, would both be worse than a
    /// clean refusal.
    /// </summary>
    public partial class BookTicket : System.Web.UI.Page
    {
        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        private decimal _fare;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;

            if (string.IsNullOrWhiteSpace(Convert.ToString(Session["Email"])))
            {
                Response.Redirect("~/Login.aspx");
                return;
            }

            try
            {
                LoadTrips();
                RefreshTripDetail();
                UpdatePaymentNote();
            }
            catch (SqlException)
            {
                Fail("Trips could not be loaded just now. Please try again in a moment.");
            }
        }

        protected void ddlTrip_SelectedIndexChanged(object sender, EventArgs e)
        {
            try { RefreshTripDetail(); }
            catch (SqlException) { Fail("That trip could not be checked. Please try again."); }
        }

        protected void ddlPayment_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdatePaymentNote();
        }

        private void UpdatePaymentNote()
        {
            // The simulated-payment warning is shown only when it applies. Addendum A
            // section A3 requires it to be visible on screen, not buried in a document.
            bool card = ddlPayment.SelectedValue == "CARD";
            pnlSimulated.Visible = card;
            pnlCashNote.Visible = !card;
            btnBook.Text = card ? "Continue to payment" : "Book and hold my seat";
        }

        // ------------------------------------------------------------------
        //  LOADING
        // ------------------------------------------------------------------

        private void LoadTrips()
        {
            const string query = @"
                SELECT s.ScheduleID, r.RouteName, r.StartLocation, r.EndLocation,
                       s.DepartureDate, s.DepartureTime
                FROM   Schedules s
                       INNER JOIN Routes r ON r.RouteID = s.RouteID
                WHERE  ISNULL(s.Status,'Scheduled') = 'Scheduled'
                  AND  s.DepartureDate >= CAST(GETDATE() AS DATE)
                ORDER BY s.DepartureDate, s.DepartureTime";

            using (var con = new SqlConnection(ConnectionString))
            using (var adapter = new SqlDataAdapter(query, con))
            {
                var table = new DataTable();
                adapter.Fill(table);

                ddlTrip.Items.Clear();

                foreach (DataRow row in table.Rows)
                {
                    DateTime date = Convert.ToDateTime(row["DepartureDate"]);
                    var departure = (TimeSpan)row["DepartureTime"];

                    string text = Convert.ToString(row["StartLocation"]).Trim() + " to "
                                + Convert.ToString(row["EndLocation"]).Trim() + "  -  "
                                + date.ToString("ddd dd MMM", CultureInfo.CurrentCulture) + ", "
                                + departure.ToString(@"hh\:mm");

                    ddlTrip.Items.Add(new ListItem(text,
                        Convert.ToString(row["ScheduleID"], CultureInfo.InvariantCulture)));
                }
            }

            if (ddlTrip.Items.Count == 0)
            {
                pnlBooking.Visible = false;
                Fail("There are no upcoming trips to book at the moment. Please check back soon.");
            }
        }

        /// <summary>
        /// Re-reads seats and fare for the chosen trip. Only free seats are listed, and
        /// the first is pre-selected - so the common case is "accept what is offered".
        /// </summary>
        private void RefreshTripDetail()
        {
            int scheduleId;
            if (!int.TryParse(ddlTrip.SelectedValue, out scheduleId) || scheduleId <= 0) return;

            using (var con = new SqlConnection(ConnectionString))
            {
                con.Open();

                int capacity = TicketService.GetCapacity(con, null, scheduleId);
                string[] free = TicketService.GetAvailableSeats(con, null, scheduleId);
                _fare = TicketService.GetDefaultPrice(con, null);

                ddlSeat.Items.Clear();
                foreach (string seat in free) ddlSeat.Items.Add(new ListItem(seat, seat));

                litFare.Text = "R " + _fare.ToString("0.00", CultureInfo.InvariantCulture);

                if (capacity <= 0)
                {
                    lblTripHint.Text = "The bus on this trip has no seating capacity recorded, so seats "
                                     + "cannot be allocated. Please choose another trip.";
                    lblSeatHint.Text = string.Empty;
                    btnBook.Enabled = false;
                    return;
                }

                if (free.Length == 0)
                {
                    lblTripHint.Text = "This trip is fully booked.";
                    lblSeatHint.Text = string.Empty;
                    btnBook.Enabled = false;
                    return;
                }

                btnBook.Enabled = true;
                lblTripHint.Text = string.Format(CultureInfo.CurrentCulture,
                    "{0} of {1} seats still free.", free.Length, capacity);
                lblSeatHint.Text = "Seat " + free[0] + " has been picked for you - change it if you prefer.";
            }
        }

        // ------------------------------------------------------------------
        //  BOOKING
        // ------------------------------------------------------------------

        protected void btnBook_Click(object sender, EventArgs e)
        {
            Page.Validate();
            if (!Page.IsValid) { Fail("Please correct the highlighted fields."); return; }

            int scheduleId;
            if (!int.TryParse(ddlTrip.SelectedValue, out scheduleId) || scheduleId <= 0)
            { Fail("Choose a trip first."); return; }

            string seat = ddlSeat.SelectedValue;
            if (string.IsNullOrWhiteSpace(seat)) { Fail("Choose a seat."); return; }

            string email = Convert.ToString(Session["Email"]);
            string fullName = Convert.ToString(Session["FullName"]);
            // Card bookings are saved unpaid and finished on the card payment screen;
            // the boarding pass (and its QR code) only appears once that payment succeeds.
            bool payingByCard = ddlPayment.SelectedValue == "CARD";

            try
            {
                string reference = SaveBooking(scheduleId, seat, email, fullName, payingByCard);
                if (reference == null) return;   // SaveBooking has explained why

                AuditLog.Write("Ticket " + reference + " booked on schedule " + scheduleId);
                string next = payingByCard ? "~/PassengerPages/CardPayment.aspx?ref="
                                           : "~/PassengerPages/BoardingPass.aspx?ref=";
                Response.Redirect(next + Server.UrlEncode(reference), false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
            {
                // UX_Tickets_Schedule_Seat: someone else booked this seat in the same instant.
                Fail("Seat " + seat + " was taken a moment ago. Pick another - the list has been refreshed.");
                RefreshTripDetail();
            }
            catch (SqlException)
            {
                Fail("The booking could not be saved. Nothing has been charged - please try again.");
            }
        }

        /// <summary>
        /// Returns the new ticket reference, or null when the booking was refused (in
        /// which case the reason is already on screen). Everything is inside one
        /// transaction, so a refusal leaves no trace.
        /// </summary>
        private string SaveBooking(int scheduleId, string seat, string email, string fullName, bool payingByCard)
        {
            using (var con = new SqlConnection(ConnectionString))
            {
                con.Open();

                using (SqlTransaction tx = con.BeginTransaction())
                {
                    try
                    {
                        int capacity = TicketService.GetCapacity(con, tx, scheduleId);
                        int sold = TicketService.GetSeatsSold(con, tx, scheduleId);

                        if (capacity <= 0 || sold >= capacity)
                        {
                            tx.Rollback();
                            Fail("That trip filled up while you were booking. Please choose another.");
                            RefreshTripDetail();
                            return null;
                        }

                        // Re-check the seat inside the transaction. The dropdown only ever
                        // offered free seats, but someone else may have taken this one in
                        // the seconds since the page was drawn.
                        if (SeatIsTaken(con, tx, scheduleId, seat))
                        {
                            tx.Rollback();
                            Fail("Seat " + seat + " was taken a moment ago. Pick another - the list has been refreshed.");
                            RefreshTripDetail();
                            return null;
                        }

                        // The phone number comes from the Users row, not from the session:
                        // Login stores name and email but not the phone, and asking the
                        // passenger to retype a number the system already holds is exactly
                        // what section A1 is about.
                        int passengerId = TicketService.FindOrCreatePassenger(
                            con, tx, fullName, LookupPhone(con, tx, email), email);

                        decimal price = TicketService.GetDefaultPrice(con, tx);
                        int ticketId = InsertTicket(con, tx, passengerId, scheduleId, seat, price, payingByCard);

                        string reference = TicketService.BuildReference(ticketId, DateTime.Now);
                        string token = TicketService.BuildToken(ticketId, scheduleId);
                        StampTicket(con, tx, ticketId, reference, token);

                        tx.Commit();
                        return reference;
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { /* the connection is already gone */ }
                        throw;
                    }
                }
            }
        }

        private static string LookupPhone(SqlConnection con, SqlTransaction tx, string email)
        {
            using (var cmd = new SqlCommand(
                "SELECT TOP (1) PhoneNumber FROM Users WHERE Email = @Email ORDER BY UserID", con, tx))
            {
                cmd.Parameters.Add("@Email", SqlDbType.VarChar, 100).Value = email;
                object value = cmd.ExecuteScalar();
                return value == null || value == DBNull.Value ? null : Convert.ToString(value);
            }
        }

        private static bool SeatIsTaken(SqlConnection con, SqlTransaction tx, int scheduleId, string seat)
        {
            using (var cmd = new SqlCommand(
                "SELECT COUNT(*) FROM Tickets WHERE ScheduleID = @ScheduleID AND SeatNumber = @Seat",
                con, tx))
            {
                cmd.Parameters.Add("@ScheduleID", SqlDbType.Int).Value = scheduleId;
                cmd.Parameters.Add("@Seat", SqlDbType.VarChar, 10).Value = seat;
                return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) > 0;
            }
        }

        private static int InsertTicket(SqlConnection con, SqlTransaction tx, int passengerId,
                                        int scheduleId, string seat, decimal price, bool payingByCard)
        {
            // @Price IS supplied here. Its absence is what broke every save in Sprint 1.
            const string query = @"
                INSERT INTO Tickets
                    (PassengerID, ScheduleID, SeatNumber, TicketPrice, PaymentStatus,
                     PaymentMethod, PaymentReference, PaidAt)
                VALUES
                    (@PassengerID, @ScheduleID, @Seat, @Price, @PaymentStatus,
                     @PaymentMethod, @PaymentReference, @PaidAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (var cmd = new SqlCommand(query, con, tx))
            {
                cmd.Parameters.Add("@PassengerID", SqlDbType.Int).Value = passengerId;
                cmd.Parameters.Add("@ScheduleID", SqlDbType.Int).Value = scheduleId;
                cmd.Parameters.Add("@Seat", SqlDbType.VarChar, 10).Value = seat;
                cmd.Parameters.Add("@Price", SqlDbType.Decimal).Value = price;
                // Every new booking starts unpaid. A card booking becomes 'Paid' only on
                // the CardPayment screen, after the card details are accepted.
                cmd.Parameters.Add("@PaymentStatus", SqlDbType.VarChar, 50).Value = "Pending";
                cmd.Parameters.Add("@PaymentMethod", SqlDbType.VarChar, 30).Value =
                    payingByCard ? "Card (simulated)" : "Cash at depot";
                cmd.Parameters.Add("@PaymentReference", SqlDbType.VarChar, 50).Value = DBNull.Value;
                cmd.Parameters.Add("@PaidAt", SqlDbType.DateTime).Value = DBNull.Value;

                return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
        }

        /// <summary>
        /// The reference and signature both need the identity the INSERT produced, so
        /// they are written straight afterwards inside the same transaction.
        /// </summary>
        private static void StampTicket(SqlConnection con, SqlTransaction tx,
                                        int ticketId, string reference, string token)
        {
            using (var cmd = new SqlCommand(
                @"UPDATE Tickets
                     SET TicketReference = @Reference, ValidationToken = @Token
                   WHERE TicketID = @ID", con, tx))
            {
                cmd.Parameters.Add("@Reference", SqlDbType.VarChar, 20).Value = reference;
                cmd.Parameters.Add("@Token", SqlDbType.VarChar, 64).Value = token;
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = ticketId;
                cmd.ExecuteNonQuery();
            }
        }

        private void Fail(string message)
        {
            lblMessage.CssClass = "book-msg error";
            lblMessage.Text = message;
            lblMessage.Visible = true;
        }
    }
}
