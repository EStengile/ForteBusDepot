using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;
using ForteBusDepot.Web;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// UC - Validate a boarding pass.
    ///
    /// CHANGE SPECIFICATION v2.0 ADDENDUM A, section A3
    /// -----------------------------------------------
    /// The check at the bus door. Answers one question - may this person board? - in
    /// one word and one colour, because it is read on a phone, at arm's length, with a
    /// queue waiting.
    ///
    /// FOUR OUTCOMES
    ///   BOARD        paid, signed, for this trip, not used before -> recorded as boarded
    ///   ALREADY USED a genuine pass presented a second time -> refused, with when it
    ///                was used. This is the one that catches a forwarded screenshot,
    ///                and it is the check that actually matters.
    ///   NOT PAID     a real ticket that was never paid for
    ///   NOT VALID    unknown reference, or a signature that does not match
    ///
    /// WHO MAY VALIDATE
    /// The [VOTE] in Addendum A section A9 settled on the driver rather than adding a
    /// conductor as a fifth actor - that would have reopened the Sprint 1 actor
    /// consolidation. A driver may only validate passes for a trip assigned to them,
    /// so one driver cannot board another bus's passengers.
    ///
    /// The boarding write is conditional (... AND BoardingStatus <> 'Boarded'), so two
    /// simultaneous scans of the same pass cannot both succeed: the second updates zero
    /// rows and is reported as already used.
    /// </summary>
    public partial class ValidateTicket : System.Web.UI.Page
    {
        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        private int _driverId;

        protected void Page_Load(object sender, EventArgs e)
        {
            object sessionDriver = Session["DriverID"];
            if (sessionDriver == null || !int.TryParse(Convert.ToString(sessionDriver), out _driverId))
            {
                Response.Redirect("~/Login.aspx");
                return;
            }

            if (IsPostBack) return;

            // Arriving from a phone camera that opened the QR directly: check at once,
            // so the driver never has to press anything. Reaching the page from the nav
            // instead means no query string at all, which must be a no-op, not a crash.
            string reference = QueryValue("ref");
            if (reference.Length > 0)
            {
                txtReference.Text = reference;
                Check(reference, QueryValue("k"));
            }
        }

        /// <summary>
        /// A missing query-string value, never null.
        ///
        /// Convert.ToString() has an overload for string that returns its argument
        /// unchanged - so Convert.ToString(Request.QueryString["x"]) yields NULL when the
        /// key is absent, and the .Trim() after it throws. Only the object overload
        /// returns String.Empty. This wrapper removes the trap.
        /// </summary>
        private string QueryValue(string key)
        {
            string value = Request.QueryString[key];
            return value == null ? string.Empty : value.Trim();
        }

        protected void btnCheck_Click(object sender, EventArgs e)
        {
            string reference = txtReference.Text.Trim();
            if (string.IsNullOrEmpty(reference))
            {
                Verdict("bad", "No reference", "Scan the pass, or type the reference from it.");
                return;
            }

            // Typed by hand, so there is no signature to present. The reference alone is
            // enough here: the signature guards against invented references arriving
            // from outside, and a driver reading one off a passenger's screen is not
            // that. Paid, right trip and not-yet-used are all still enforced.
            Check(reference, null);
        }

        private void Check(string reference, string presentedToken)
        {
            try
            {
                using (var con = new SqlConnection(ConnectionString))
                {
                    con.Open();

                    using (SqlTransaction tx = con.BeginTransaction())
                    {
                        try
                        {
                            Ticket ticket = FindTicket(con, tx, reference);

                            if (ticket == null)
                            {
                                tx.Rollback();
                                Verdict("bad", "Not valid", "No ticket has that reference.");
                                return;
                            }

                            if (presentedToken != null &&
                                !TicketService.TokenMatches(ticket.TicketId, ticket.ScheduleId, presentedToken))
                            {
                                tx.Rollback();
                                Verdict("bad", "Not valid", "That pass did not pass its security check.");
                                return;
                            }

                            if (ticket.DriverId != _driverId)
                            {
                                tx.Rollback();
                                Verdict("bad", "Wrong bus", "This pass is for " + ticket.TripDescription
                                        + ", which is not your trip.", ticket);
                                return;
                            }

                            if (!ticket.IsPaid)
                            {
                                tx.Rollback();
                                Verdict("bad", "Not paid", "This ticket has not been paid for. "
                                        + "Send the passenger to the counter.", ticket);
                                return;
                            }

                            if (ticket.IsBoarded)
                            {
                                tx.Rollback();
                                Verdict("used", "Already used", ticket.BoardedAt.HasValue
                                    ? "This pass was already used at " +
                                      ticket.BoardedAt.Value.ToString("HH:mm on dd MMM", CultureInfo.CurrentCulture) + "."
                                    : "This pass has already been used to board.", ticket);
                                return;
                            }

                            if (!MarkBoarded(con, tx, ticket.TicketId))
                            {
                                tx.Rollback();
                                Verdict("used", "Already used",
                                        "Someone scanned this pass a moment before you did.", ticket);
                                return;
                            }

                            tx.Commit();
                            AuditLog.Write("Boarded ticket " + reference + " on schedule " + ticket.ScheduleId);
                            Verdict("ok", "Board", "Paid and valid for this trip.", ticket);
                        }
                        catch
                        {
                            try { tx.Rollback(); } catch { /* connection already gone */ }
                            throw;
                        }
                    }
                }
            }
            catch (SqlException)
            {
                Verdict("bad", "Try again", "The pass could not be checked - the database did not respond.");
            }
        }

        private sealed class Ticket
        {
            public int TicketId;
            public int ScheduleId;
            public int DriverId;
            public string PassengerName;
            public string Seat;
            public string TripDescription;
            public bool IsPaid;
            public bool IsBoarded;
            public DateTime? BoardedAt;
        }

        private static Ticket FindTicket(SqlConnection con, SqlTransaction tx, string reference)
        {
            const string query = @"
                SELECT t.TicketID, t.ScheduleID, t.SeatNumber, t.PaymentStatus,
                       t.BoardingStatus, t.BoardedAt,
                       p.FullName,
                       s.DriverID, s.DepartureDate, s.DepartureTime,
                       r.RouteName
                FROM   Tickets    t
                       INNER JOIN Passengers p ON p.PassengerID = t.PassengerID
                       INNER JOIN Schedules  s ON s.ScheduleID  = t.ScheduleID
                       INNER JOIN Routes     r ON r.RouteID     = s.RouteID
                WHERE  t.TicketReference = @Reference";

            using (var cmd = new SqlCommand(query, con, tx))
            {
                cmd.Parameters.Add("@Reference", SqlDbType.VarChar, 20).Value = reference;

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) return null;

                    var departure = (TimeSpan)reader["DepartureTime"];

                    return new Ticket
                    {
                        TicketId = Convert.ToInt32(reader["TicketID"]),
                        ScheduleId = Convert.ToInt32(reader["ScheduleID"]),
                        DriverId = Convert.ToInt32(reader["DriverID"]),
                        PassengerName = Convert.ToString(reader["FullName"]),
                        Seat = Convert.ToString(reader["SeatNumber"]),
                        TripDescription = Convert.ToString(reader["RouteName"]).Trim() + " at "
                                        + departure.ToString(@"hh\:mm"),
                        IsPaid = string.Equals(Convert.ToString(reader["PaymentStatus"]), "Paid",
                                               StringComparison.OrdinalIgnoreCase),
                        IsBoarded = string.Equals(Convert.ToString(reader["BoardingStatus"]), "Boarded",
                                                  StringComparison.OrdinalIgnoreCase),
                        BoardedAt = reader["BoardedAt"] == DBNull.Value
                                    ? (DateTime?)null
                                    : Convert.ToDateTime(reader["BoardedAt"])
                    };
                }
            }
        }

        /// <summary>
        /// Conditional on the pass still being unused, so the race between two
        /// simultaneous scans is settled by the database rather than by luck.
        /// </summary>
        private bool MarkBoarded(SqlConnection con, SqlTransaction tx, int ticketId)
        {
            using (var cmd = new SqlCommand(
                @"UPDATE Tickets
                     SET BoardingStatus = 'Boarded',
                         BoardedAt      = GETDATE(),
                         BoardedByUserID = @UserID
                   WHERE TicketID = @ID
                     AND ISNULL(BoardingStatus,'NotBoarded') <> 'Boarded'", con, tx))
            {
                object userId = Session["UserID"];
                int parsed;

                cmd.Parameters.Add("@UserID", SqlDbType.Int).Value =
                    userId != null && int.TryParse(Convert.ToString(userId), out parsed)
                        ? (object)parsed : DBNull.Value;
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = ticketId;

                return cmd.ExecuteNonQuery() > 0;
            }
        }

        private void Verdict(string cssClass, string headline, string explanation, Ticket ticket = null)
        {
            // ok / used / bad drives the panel colour - see the stylesheet on the page.
            pnlVerdict.CssClass = "verdict " + cssClass;
            litVerdict.Text = Server.HtmlEncode(headline);
            litExplain.Text = Server.HtmlEncode(explanation);
            pnlVerdict.Visible = true;

            if (ticket == null) return;

            litPassenger.Text = Server.HtmlEncode(ticket.PassengerName);
            litSeat.Text = Server.HtmlEncode(ticket.Seat);
            litTrip.Text = Server.HtmlEncode(ticket.TripDescription);
            pnlDetail.Visible = true;
        }
    }
}
