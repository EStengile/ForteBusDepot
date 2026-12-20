using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;
using QRCoder;
using ForteBusDepot.Web;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// UC - Issue a boarding pass.
    ///
    /// CHANGE SPECIFICATION v2.0 ADDENDUM A, section A3
    /// -----------------------------------------------
    /// The passenger's proof of payment, in the form a conductor can check in about two
    /// seconds on a moving bus: a travel card carrying a QR code.
    ///
    /// WHY QR RATHER THAN RFID
    /// RFID needs cards and readers, which means hardware and money. A QR code does the
    /// same job on equipment everybody already carries - the pass is on the passenger's
    /// phone and the scanner is the driver's phone.
    ///
    /// WHAT THE CODE CONTAINS
    /// A link to the validation screen carrying the ticket reference and a short HMAC
    /// signature of it (see TicketService). A made-up reference will not carry a
    /// matching signature. A forwarded screenshot of a genuine pass WILL - which is why
    /// the pass is single-use, and why the second scan is the check that matters.
    ///
    /// NO CODE UNTIL IT IS PAID FOR. An unpaid ticket shows a "payment pending" stub
    /// instead, so the code itself is the proof of payment rather than a decoration
    /// beside it.
    ///
    /// Requires the QRCoder package (MIT, free, offline):
    ///     Install-Package QRCoder -Version 1.4.3
    /// </summary>
    public partial class BoardingPass : System.Web.UI.Page
    {
        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;

            // Not Convert.ToString(): its string overload returns null for a missing key,
            // and the Trim() after it would throw when the page is opened without ?ref=.
            string queryReference = Request.QueryString["ref"];
            string reference = queryReference == null ? string.Empty : queryReference.Trim();

            if (reference.Length == 0)
            {
                ShowMissing("No ticket was specified. Open a pass from your bookings.");
                return;
            }

            try { LoadPass(reference); }
            catch (SqlException)
            {
                ShowMissing("Your pass could not be loaded just now. Please try again in a moment.");
            }
        }

        private void LoadPass(string reference)
        {
            const string query = @"
                SELECT t.TicketID, t.ScheduleID, t.SeatNumber, t.TicketPrice,
                       t.TicketReference, t.PaymentStatus, t.BoardingStatus, t.BoardedAt,
                       t.PaymentMethod, t.PaymentReference,
                       p.FullName, p.Email,
                       r.StartLocation, r.EndLocation,
                       b.BusNumber,
                       s.DepartureDate, s.DepartureTime
                FROM   Tickets    t
                       INNER JOIN Passengers p ON p.PassengerID = t.PassengerID
                       INNER JOIN Schedules  s ON s.ScheduleID  = t.ScheduleID
                       INNER JOIN Routes     r ON r.RouteID     = s.RouteID
                       INNER JOIN Buses      b ON b.BusID       = s.BusID
                WHERE  t.TicketReference = @Reference";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@Reference", SqlDbType.VarChar, 20).Value = reference;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        ShowMissing("That ticket reference was not found.");
                        return;
                    }

                    // A pass is somebody's property. Only the passenger who holds it may
                    // open it here - the driver checks passes on the validation screen,
                    // which is a different page with a different job.
                    string owner = Convert.ToString(reader["Email"]);
                    string signedIn = Convert.ToString(Session["Email"]);

                    if (!string.Equals(owner, signedIn, StringComparison.OrdinalIgnoreCase))
                    {
                        ShowMissing("That pass belongs to another passenger.");
                        return;
                    }

                    RenderPass(reader);
                }
            }
        }

        private void RenderPass(SqlDataReader reader)
        {
            DateTime date = Convert.ToDateTime(reader["DepartureDate"]);
            var departure = (TimeSpan)reader["DepartureTime"];

            litRoute.Text = Server.HtmlEncode(
                Convert.ToString(reader["StartLocation"]).Trim() + " → " +
                Convert.ToString(reader["EndLocation"]).Trim());

            litWhen.Text = Server.HtmlEncode(
                date.ToString("dddd dd MMMM", CultureInfo.CurrentCulture) + " · departs " +
                departure.ToString(@"hh\:mm"));

            litPassenger.Text = Server.HtmlEncode(Convert.ToString(reader["FullName"]));
            litSeat.Text = Server.HtmlEncode(Convert.ToString(reader["SeatNumber"]));
            litBus.Text = Server.HtmlEncode(Convert.ToString(reader["BusNumber"]));

            string reference = Convert.ToString(reader["TicketReference"]);
            int ticketId = Convert.ToInt32(reader["TicketID"]);
            int scheduleId = Convert.ToInt32(reader["ScheduleID"]);

            bool paid = string.Equals(Convert.ToString(reader["PaymentStatus"]), "Paid",
                                      StringComparison.OrdinalIgnoreCase);
            bool boarded = string.Equals(Convert.ToString(reader["BoardingStatus"]), "Boarded",
                                         StringComparison.OrdinalIgnoreCase);

            pnlPass.Visible = true;

            if (boarded)
            {
                pnlBoarded.Visible = true;
                litBoarded.Text = reader["BoardedAt"] == DBNull.Value
                    ? "This pass has already been used to board."
                    : Server.HtmlEncode("Boarded at " +
                        Convert.ToDateTime(reader["BoardedAt"]).ToString("HH:mm on dd MMM", CultureInfo.CurrentCulture) + ".");
            }

            if (!paid)
            {
                // No QR code until the ticket is paid. A card booking whose payment was not
                // completed is sent back to the card payment screen; a cash booking can
                // still switch to card from here.
                bool card = Convert.ToString(reader["PaymentMethod"])
                                   .StartsWith("Card", StringComparison.OrdinalIgnoreCase);
                pnlPending.Visible = true;
                litPendingRef.Text = Server.HtmlEncode(reference);
                litPendingText.Text = card
                    ? "Your seat is held, but the card payment has not been completed yet."
                    : "Your seat is held. Pay R "
                      + Convert.ToDecimal(reader["TicketPrice"]).ToString("0.00", CultureInfo.InvariantCulture)
                      + " in cash at the depot counter before your trip - cash cannot be paid on the bus. "
                      + "Your QR code appears here as soon as you have paid.";
                hlPayNow.Text = card ? "Complete card payment" : "Pay by card now instead";
                hlPayNow.NavigateUrl = "~/PassengerPages/CardPayment.aspx?ref=" + Server.UrlEncode(reference);
                return;
            }

            // Arrived straight from a successful card payment: confirm it above the pass.
            if (Request.QueryString["paid"] == "1")
            {
                pnlPaidNote.Visible = true;
                string slip = Convert.ToString(reader["PaymentReference"]);
                litPaidNote.Text = Server.HtmlEncode("Payment approved - R "
                    + Convert.ToDecimal(reader["TicketPrice"]).ToString("0.00", CultureInfo.InvariantCulture)
                    + (string.IsNullOrEmpty(slip) ? string.Empty : " (payment reference " + slip + ")")
                    + ". Your boarding pass is ready.");
            }

            pnlQr.Visible = true;
            litReference.Text = Server.HtmlEncode(reference);
            imgQr.ImageUrl = BuildQrDataUri(BuildValidationUrl(reference, ticketId, scheduleId));
        }

        /// <summary>
        /// The absolute URL the code points at. Absolute, because a phone camera app
        /// opening the code has no page to resolve a relative path against.
        /// </summary>
        private string BuildValidationUrl(string reference, int ticketId, int scheduleId)
        {
            string token = TicketService.BuildToken(ticketId, scheduleId);

            return Request.Url.GetLeftPart(UriPartial.Authority)
                 + ResolveUrl("~/BusDriver/ValidateTicket.aspx")
                 + "?ref=" + Server.UrlEncode(reference)
                 + "&k=" + Server.UrlEncode(token);
        }

        /// <summary>
        /// PngByteQRCode rather than the QRCode class: it emits PNG bytes directly with
        /// no System.Drawing dependency, which keeps this working on a server with no
        /// GDI+ available.
        /// </summary>
        private static string BuildQrDataUri(string payload)
        {
            using (var generator = new QRCodeGenerator())
            using (QRCodeData data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.Q))
            {
                var png = new PngByteQRCode(data);
                byte[] bytes = png.GetGraphic(8);
                return "data:image/png;base64," + Convert.ToBase64String(bytes);
            }
        }

        private void ShowMissing(string message)
        {
            pnlPass.Visible = false;
            pnlMissing.Visible = true;
            litMissing.Text = Server.HtmlEncode(message);
        }
    }
}
