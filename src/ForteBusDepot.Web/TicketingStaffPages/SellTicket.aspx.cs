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
    /// Sell Ticket - the depot counter.
    ///
    /// WHAT WAS WRONG WITH THE FIRST VERSION
    /// -------------------------------------
    /// It inserted five columns into Tickets and stopped there:
    ///
    ///   * no TicketReference and no ValidationToken. BusDriver/ValidateTicket.aspx
    ///     finds a pass with "WHERE t.TicketReference = @Reference", so a
    ///     counter-sold ticket was invisible to it - the passenger arrived at the
    ///     bus holding something the driver could not check. That is not a rough
    ///     edge; it is the counter selling tickets the system will not honour.
    ///   * the passenger had to exist already, because the form listed the
    ///     Passengers table in a dropdown. A first-time walk-up - the entire point
    ///     of a counter - could not be served.
    ///   * seat and price were typed, with no capacity check, and the seat-taken
    ///     test ran in its own connection outside any transaction, so two clerks
    ///     could sell the same seat.
    ///
    /// WHAT IT DOES NOW
    /// ----------------
    /// The same thing PassengerPages/BookTicket.aspx does, through the same
    /// TicketService: capacity and seat re-checked inside one transaction, the
    /// passenger found or created, the fare read from SystemSettings, then the
    /// reference and HMAC written against the identity the INSERT produced.
    ///
    /// One service, two entry points, identical tickets. A reference issued at the
    /// counter validates at the bus door exactly like one booked online - which is
    /// the property the whole ticketing story depends on.
    ///
    /// OCTOBER 2026 CHANGES
    /// ---------------------
    ///   * The page now uses Admin.Master, like every other System Administrator
    ///     screen, instead of the separate TicketingStaff.Master shell.
    ///   * The passenger is identified by EMAIL ONLY. The previous version also
    ///     matched on phone number, so any sale that reused a phone number already
    ///     on file was silently attached to that earlier passenger - the ticket,
    ///     the seat list and the boarding pass all showed the earlier person's
    ///     name instead of the one typed at the counter. Email is the key the
    ///     online booking and My Tickets already use, so a counter ticket now
    ///     appears in the passenger's own account.
    ///   * If the email is already on record under a different name, the sale is
    ///     refused with the name on record, rather than issuing a ticket in
    ///     somebody else's name.
    ///   * Passenger Records was removed; passenger records are created here, at
    ///     the point of sale, or through registration.
    ///
    /// SPEC ITEMS CLOSED
    ///   Part 4.1  fare pre-filled from SystemSettings.DefaultTicketPrice
    ///   Part 4.2  next free seat suggested; capacity overrun blocked
    ///   Part 4.5  identifiers are never inputs - the reference is generated
    ///   1.5       every handler wrapped, no yellow screens
    /// </summary>
    public partial class SellTicket : System.Web.UI.Page
    {
        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        private decimal _fare;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Master is global::ForteBusDepot.Web.Admin adminMaster)
                adminMaster.PageBreadcrumb = "Sell Ticket";

            if (IsPostBack) return;

            try
            {
                LoadSchedules();
                RefreshTrip();
            }
            catch (SqlException)
            {
                ShowMessage("The counter could not load. Check the database connection.", "error");
            }
        }

        // ------------------------------------------------------------------
        //  LOADING
        // ------------------------------------------------------------------

        /// <summary>
        /// Trips that can still be sold: today or later, not cancelled and not
        /// finished. The old version listed Status = 'Scheduled' only, which meant a
        /// trip the driver had already started could not be sold to a passenger
        /// running for it - the exact moment a counter is most useful.
        /// </summary>
        private void LoadSchedules()
        {
            const string query = @"
                SELECT s.ScheduleID,
                       r.RouteName + '  -  ' + FORMAT(s.DepartureDate, 'ddd dd MMM')
                                   + ', ' + FORMAT(CAST(s.DepartureTime AS DATETIME), 'HH:mm')
                                   + '  (' + b.BusNumber + ')' AS Trip
                FROM   Schedules s
                       INNER JOIN Routes r ON s.RouteID = r.RouteID
                       INNER JOIN Buses  b ON s.BusID   = b.BusID
                WHERE  s.DepartureDate >= CAST(GETDATE() AS DATE)
                  AND  ISNULL(s.Status,'Scheduled') NOT IN ('Cancelled','Completed')
                ORDER BY s.DepartureDate, s.DepartureTime";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                con.Open();

                ddlSchedule.Items.Clear();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        ddlSchedule.Items.Add(new ListItem(
                            Convert.ToString(reader["Trip"]),
                            Convert.ToString(reader["ScheduleID"])));
                    }
                }

                if (ddlSchedule.Items.Count == 0)
                {
                    ddlSchedule.Items.Add(new ListItem("No trips available to sell", string.Empty));
                    ShowMessage("There are no upcoming trips to sell. Assign a schedule first.", "warn");
                }
            }
        }

        /// <summary>
        /// Everything that depends on which trip is selected: the free seats, how many
        /// are left, the fare, and who already holds a seat.
        /// </summary>
        private void RefreshTrip()
        {
            int scheduleId = SelectedScheduleId;

            using (var con = new SqlConnection(ConnectionString))
            {
                con.Open();

                _fare = TicketService.GetDefaultPrice(con, null);
                litFare.Text = "R " + _fare.ToString("N2", CultureInfo.CurrentCulture);

                if (scheduleId <= 0)
                {
                    ddlSeat.Items.Clear();
                    litSeatsLeft.Text = string.Empty;
                    gvSeats.DataSource = null;
                    gvSeats.DataBind();
                    return;
                }

                int capacity = TicketService.GetCapacity(con, null, scheduleId);
                int sold = TicketService.GetSeatsSold(con, null, scheduleId);
                string[] free = TicketService.GetAvailableSeats(con, null, scheduleId);

                // Spec Part 4.2 - only free seats are offered, and the first one is
                // already chosen, so the common sale is three fields and a button.
                ddlSeat.Items.Clear();
                foreach (string seat in free)
                    ddlSeat.Items.Add(new ListItem(seat, seat));

                if (ddlSeat.Items.Count == 0)
                    ddlSeat.Items.Add(new ListItem("Trip is full", string.Empty));

                int left = capacity - sold;
                seatsLeft.Attributes["class"] = left <= 0 ? "seats-left is-full" : "seats-left";
                litSeatsLeft.Text = capacity <= 0
                    ? "This trip has no bus capacity recorded."
                    : "<strong>" + (left < 0 ? 0 : left) + "</strong> of " + capacity + " seats left.";

                LoadTakenSeats(con, scheduleId);
            }
        }

        /// <summary>
        /// Who holds a seat on this trip. "Origin" is derived, not stored: a ticket
        /// paid at the counter carries PaymentMethod 'Cash', one paid online carries
        /// the simulated card. It tells the clerk at a glance whether a passenger in
        /// front of them already bought online.
        /// </summary>
        private void LoadTakenSeats(SqlConnection con, int scheduleId)
        {
            const string query = @"
                SELECT t.SeatNumber,
                       ISNULL(p.FullName, 'Not recorded')   AS PassengerName,
                       ISNULL(t.TicketReference, '-')       AS TicketReference,
                       CASE WHEN ISNULL(t.PaymentMethod,'') LIKE 'Cash%' THEN 'Counter'
                            ELSE 'Online' END               AS Origin
                FROM   Tickets t
                       LEFT JOIN Passengers p ON t.PassengerID = p.PassengerID
                WHERE  t.ScheduleID = @ScheduleID
                ORDER BY t.SeatNumber";

            using (var cmd = new SqlCommand(query, con))
            using (var adapter = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.Add("@ScheduleID", SqlDbType.Int).Value = scheduleId;

                var table = new DataTable();
                adapter.Fill(table);
                gvSeats.DataSource = table;
                gvSeats.DataBind();
            }
        }

        protected void ddlSchedule_SelectedIndexChanged(object sender, EventArgs e)
        {
            pnlReceipt.Visible = false;
            ShowMessage(string.Empty, null);

            try { RefreshTrip(); }
            catch (SqlException) { ShowMessage("That trip could not be loaded. Please try again.", "error"); }
        }

        // ------------------------------------------------------------------
        //  THE SALE
        // ------------------------------------------------------------------

        protected void btnSell_Click(object sender, EventArgs e)
        {
            pnlReceipt.Visible = false;

            // ---------- validation (spec 1.5) ----------
            int scheduleId = SelectedScheduleId;
            if (scheduleId <= 0)
            { ShowMessage("Choose the trip this ticket is for.", "error"); return; }

            string seat = ddlSeat.SelectedValue;
            if (string.IsNullOrWhiteSpace(seat))
            { ShowMessage("This trip is full. There is no seat to sell.", "error"); return; }

            string fullName = txtFullName.Text.Trim();
            if (string.IsNullOrWhiteSpace(fullName))
            { ShowMessage("Enter the passenger's name - it is printed on the boarding pass.", "error"); return; }

            string phone = txtPhone.Text.Trim();
            string email = txtEmail.Text.Trim();

            if (string.IsNullOrWhiteSpace(email))
            { ShowMessage("Enter the passenger's email address. It identifies the passenger, so the ticket " +
                          "appears in their account.", "error"); return; }

            if (!LooksLikeEmail(email))
            { ShowMessage("That email address does not look right. Check it and try again.", "error"); return; }

            // ---------- write ----------
            try
            {
                string passengerName;
                string reference = SaveSale(scheduleId, seat, fullName, phone, email,
                                            ddlPayment.SelectedValue == "Card", out passengerName);

                if (reference == null) return;   // refused; the reason is already on screen

                AuditLog.Write("Counter sale: ticket " + reference + " on schedule " + scheduleId
                               + " for " + email);

                ShowReceipt(reference, passengerName, seat);
                ClearPassengerFields();
                RefreshTrip();
            }
            catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
            {
                // UX_Tickets_Schedule_Seat: the seat was sold online in the same instant.
                ShowMessage("That seat was taken a moment ago. Choose another seat.", "error");
                RefreshTrip();
            }
            catch (SqlException)
            {
                ShowMessage("The ticket could not be issued. Nothing was charged - please try again.", "error");
            }
        }

        /// <summary>
        /// Returns the new reference, or null when the sale was refused (in which case
        /// the reason is already on screen). Mirrors BookTicket.SaveBooking step for
        /// step, because the two must produce the same ticket.
        /// </summary>
        private string SaveSale(int scheduleId, string seat, string fullName,
                                string phone, string email, bool paidByCard,
                                out string passengerName)
        {
            passengerName = fullName;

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
                            ShowMessage("That trip filled up. Nothing was charged.", "error");
                            RefreshTrip();
                            return null;
                        }

                        // Re-check inside the transaction. The dropdown only ever offered
                        // free seats, but a passenger booking online may have taken this
                        // one in the seconds since the page was drawn.
                        if (SeatIsTaken(con, tx, scheduleId, seat))
                        {
                            tx.Rollback();
                            ShowMessage("Seat " + seat + " was taken a moment ago. The list has been "
                                        + "refreshed - pick another. Nothing was charged.", "error");
                            RefreshTrip();
                            return null;
                        }

                        string nameOnRecord;
                        int passengerId = TicketService.FindOrCreateCounterPassenger(
                            con, tx, fullName, phone, email, out nameOnRecord);

                        if (passengerId <= 0)
                        {
                            // The email belongs to somebody recorded under another name.
                            // Refuse rather than issue a ticket in the wrong person's name.
                            tx.Rollback();
                            ShowMessage("The email " + Server.HtmlEncode(email) + " is already on record for "
                                        + Server.HtmlEncode(nameOnRecord) + ". If this is the same person, enter "
                                        + "the name as it is on record; otherwise check the email address. "
                                        + "Nothing was charged.", "error");
                            return null;
                        }

                        passengerName = nameOnRecord;

                        decimal price = TicketService.GetDefaultPrice(con, tx);
                        _fare = price;   // the receipt is drawn before the trip is refreshed
                        int ticketId = InsertTicket(con, tx, passengerId, scheduleId, seat, price, paidByCard);

                        // Both need the identity the INSERT produced, so they are written
                        // straight afterwards inside the same transaction.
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

        /// <summary>
        /// A counter sale is paid there and then, so PaymentStatus is always 'Paid' -
        /// unlike an online booking, which may be reserved and paid later.
        /// </summary>
        private static int InsertTicket(SqlConnection con, SqlTransaction tx, int passengerId,
                                        int scheduleId, string seat, decimal price, bool paidByCard)
        {
            const string query = @"
                INSERT INTO Tickets
                    (PassengerID, ScheduleID, SeatNumber, TicketPrice, PaymentStatus,
                     PaymentMethod, PaymentReference, PaidAt)
                VALUES
                    (@PassengerID, @ScheduleID, @Seat, @Price, 'Paid',
                     @PaymentMethod, @PaymentReference, @PaidAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (var cmd = new SqlCommand(query, con, tx))
            {
                cmd.Parameters.Add("@PassengerID", SqlDbType.Int).Value = passengerId;
                cmd.Parameters.Add("@ScheduleID", SqlDbType.Int).Value = scheduleId;
                cmd.Parameters.Add("@Seat", SqlDbType.VarChar, 10).Value = seat;
                cmd.Parameters.Add("@Price", SqlDbType.Decimal).Value = price;
                cmd.Parameters.Add("@PaymentMethod", SqlDbType.VarChar, 30).Value =
                    paidByCard ? "Card (simulated)" : "Cash at counter";
                cmd.Parameters.Add("@PaymentReference", SqlDbType.VarChar, 50).Value =
                    paidByCard
                        ? (object)("SIM-" + DateTime.Now.ToString("yyMMddHHmmss", CultureInfo.InvariantCulture))
                        : DBNull.Value;
                cmd.Parameters.Add("@PaidAt", SqlDbType.DateTime).Value = DateTime.Now;

                return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
        }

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

        // ------------------------------------------------------------------
        //  SCREEN
        // ------------------------------------------------------------------

        // ------------------------------------------------------------------
        //  TAKE PAYMENT FOR AN ONLINE BOOKING (cash at the counter)
        // ------------------------------------------------------------------
        //  A passenger who books online and chooses "Cash at the depot" holds a seat
        //  with PaymentStatus = 'Pending', and the boarding pass shows no QR code until
        //  the ticket is paid. This is where that payment is taken. Paying is one
        //  conditional UPDATE, so a ticket cannot be paid twice, and the administrator
        //  who took the cash is written into the payment reference and the audit log.
        //  Cash is deliberately NOT taken on the bus: the passenger comes to the depot
        //  before the trip, which keeps paying by card online the easier option.

        /// <summary>The booking the Cash received button applies to, kept between post-backs.</summary>
        private string PayReference
        {
            get { return Convert.ToString(ViewState["PayReference"]); }
            set { ViewState["PayReference"] = value; }
        }

        protected void btnFindBooking_Click(object sender, EventArgs e)
        {
            pnlReceipt.Visible = false;
            string reference = (txtPayReference.Text ?? string.Empty).Trim().ToUpperInvariant();

            if (reference.Length == 0)
            {
                pnlBooking.Visible = false;
                ShowMessage("Type the ticket reference from the passenger's phone.", "warn");
                return;
            }

            try
            {
                ShowMessage(string.Empty, null);
                LoadBooking(reference);
            }
            catch (SqlException)
            {
                pnlBooking.Visible = false;
                ShowMessage("The booking could not be looked up. Please try again.", "error");
            }
        }

        protected void btnTakeCash_Click(object sender, EventArgs e)
        {
            pnlReceipt.Visible = false;
            string reference = PayReference;
            if (string.IsNullOrEmpty(reference))
            {
                ShowMessage("Find the booking first.", "warn");
                return;
            }

            try
            {
                int rows;
                using (var con = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand(@"
                    UPDATE t
                       SET t.PaymentStatus    = 'Paid',
                           t.PaymentMethod    = 'Cash at counter',
                           t.PaymentReference = @PaymentRef,
                           t.PaidAt           = GETDATE()
                      FROM Tickets t
                           INNER JOIN Schedules s ON s.ScheduleID = t.ScheduleID
                     WHERE t.TicketReference = @Reference
                       AND ISNULL(t.PaymentStatus, '') <> 'Paid'
                       AND ISNULL(t.BoardingStatus, 'NotBoarded') <> 'Boarded'
                       AND ISNULL(s.Status, 'Scheduled') NOT IN ('Cancelled', 'Completed')", con))
                {
                    object userId = Session["UserID"];
                    cmd.Parameters.Add("@PaymentRef", SqlDbType.VarChar, 50).Value =
                        "CASH-" + DateTime.Now.ToString("yyMMddHHmmss", CultureInfo.InvariantCulture)
                        + (userId == null ? string.Empty : "-U" + Convert.ToString(userId, CultureInfo.InvariantCulture));
                    cmd.Parameters.Add("@Reference", SqlDbType.VarChar, 20).Value = reference;
                    con.Open();
                    rows = cmd.ExecuteNonQuery();
                }

                if (rows == 0)
                {
                    // Paid, boarded or cancelled since it was looked up: show what it is now.
                    LoadBooking(reference);
                    ShowMessage("No payment was recorded - the booking changed since it was found. "
                              + "Check its status below before taking any cash.", "warn");
                    return;
                }

                AuditLog.Write("Cash payment taken at the counter for ticket " + reference);
                LoadBooking(reference);
                ShowMessage(string.Empty, null);
            }
            catch (SqlException)
            {
                ShowMessage("The payment could not be recorded. Do not keep the cash until it is recorded - "
                          + "please try again.", "error");
            }
        }

        /// <summary>
        /// Shows the booking and whether cash can be taken for it. The Cash received
        /// button appears only for an unpaid, unused ticket on a trip still running.
        /// </summary>
        private void LoadBooking(string reference)
        {
            const string query = @"
                SELECT t.SeatNumber, t.TicketPrice, t.PaymentStatus, t.PaymentMethod,
                       t.BoardingStatus, p.FullName,
                       r.StartLocation, r.EndLocation, s.DepartureDate, s.DepartureTime,
                       ISNULL(s.Status, 'Scheduled') AS TripStatus
                FROM   Tickets    t
                       INNER JOIN Passengers p ON p.PassengerID = t.PassengerID
                       INNER JOIN Schedules  s ON s.ScheduleID  = t.ScheduleID
                       INNER JOIN Routes     r ON r.RouteID     = s.RouteID
                WHERE  t.TicketReference = @Reference";

            PayReference = null;
            btnTakeCash.Visible = false;

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@Reference", SqlDbType.VarChar, 20).Value = reference;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        pnlBooking.Visible = false;
                        ShowMessage("No booking has the reference " + Server.HtmlEncode(reference) + ".", "warn");
                        return;
                    }

                    DateTime date = Convert.ToDateTime(reader["DepartureDate"]);
                    var departure = (TimeSpan)reader["DepartureTime"];
                    decimal fare = Convert.ToDecimal(reader["TicketPrice"]);
                    string fareText = "R " + fare.ToString("N2", CultureInfo.CurrentCulture);

                    litBkPassenger.Text = Server.HtmlEncode(Convert.ToString(reader["FullName"]));
                    litBkTrip.Text = Server.HtmlEncode(Convert.ToString(reader["StartLocation"]).Trim() + " to "
                        + Convert.ToString(reader["EndLocation"]).Trim() + ", "
                        + date.ToString("ddd dd MMM", CultureInfo.CurrentCulture) + " " + departure.ToString(@"hh\:mm"));
                    litBkSeat.Text = Server.HtmlEncode(Convert.ToString(reader["SeatNumber"]));
                    litBkFare.Text = fareText;

                    bool paid = string.Equals(Convert.ToString(reader["PaymentStatus"]), "Paid",
                                              StringComparison.OrdinalIgnoreCase);
                    bool boarded = string.Equals(Convert.ToString(reader["BoardingStatus"]), "Boarded",
                                                 StringComparison.OrdinalIgnoreCase);
                    string tripStatus = Convert.ToString(reader["TripStatus"]);

                    if (paid)
                    {
                        SetBookingState("ok", "Paid (" + Convert.ToString(reader["PaymentMethod"])
                            + "). The passenger's QR code is on their boarding pass. Take no cash.");
                    }
                    else if (boarded)
                    {
                        SetBookingState("bad", "This ticket has already been used to board. Take no cash.");
                    }
                    else if (tripStatus == "Cancelled" || tripStatus == "Completed")
                    {
                        SetBookingState("bad", "This trip is " + tripStatus.ToLowerInvariant()
                            + ". Take no cash; book the passenger on another trip.");
                    }
                    else
                    {
                        SetBookingState("due", "Not paid yet. Collect " + fareText + " in cash, then select Cash received.");
                        btnTakeCash.Text = "Cash received – " + fareText;
                        btnTakeCash.Visible = true;
                        PayReference = reference;
                    }

                    pnlBooking.Visible = true;
                }
            }
        }

        private void SetBookingState(string cssClass, string text)
        {
            bookingState.Attributes["class"] = "booking-state " + cssClass;
            litBkState.Text = Server.HtmlEncode(text);
        }

        private void ShowReceipt(string reference, string passenger, string seat)
        {
            litReference.Text = Server.HtmlEncode(reference);
            litRcptPassenger.Text = Server.HtmlEncode(passenger);
            litRcptSeat.Text = Server.HtmlEncode(seat);
            litRcptTrip.Text = Server.HtmlEncode(ddlSchedule.SelectedItem == null
                                                 ? "-" : ddlSchedule.SelectedItem.Text);
            litRcptPaid.Text = "R " + _fare.ToString("N2", CultureInfo.CurrentCulture)
                             + " &middot; " + (ddlPayment.SelectedValue == "Card" ? "Card" : "Cash");

            pnlReceipt.Visible = true;
            ShowMessage(string.Empty, null);
        }

        private void ClearPassengerFields()
        {
            txtFullName.Text = string.Empty;
            txtPhone.Text = string.Empty;
            txtEmail.Text = string.Empty;
            ddlPayment.SelectedIndex = 0;
        }

        private int SelectedScheduleId
        {
            get
            {
                int id;
                return int.TryParse(ddlSchedule.SelectedValue, out id) ? id : 0;
            }
        }

        /// <summary>
        /// Enough to catch a typo, not a full RFC check.
        /// </summary>
        private static bool LooksLikeEmail(string value)
        {
            int at = value.IndexOf('@');
            int dot = value.LastIndexOf('.');
            return at > 0 && dot > at + 1 && dot < value.Length - 1 && value.IndexOf(' ') < 0;
        }

        private void ShowMessage(string message, string type)
        {
            lblMessage.CssClass = type == "warn" ? "admin-msg admin-msg--warn" : "admin-msg admin-msg--error";
            lblMessage.Text = message;
            lblMessage.Visible = !string.IsNullOrEmpty(message);
        }
    }
}
