using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ForteBusDepot.Core.Security;
using ForteBusDepot.Core.Tickets;

namespace ForteBusDepot.Web
{
    /// <summary>
    /// CHANGE SPECIFICATION v2.0 ADDENDUM A, sections A1 and A3 - THE TICKET LIFECYCLE
    /// ------------------------------------------------------------------------------
    /// Everything a ticket needs that the user should never have to type: the passenger
    /// record, the seat, the price, the reference, and the signature carried in the QR
    /// code on the boarding pass.
    ///
    /// One place for all of it, because BookTicket (passenger) and SellTicket (counter)
    /// must produce identical tickets. A reference issued by one and a reference issued
    /// by the other have to validate the same way at the bus door.
    ///
    /// ON THE SIGNATURE
    /// The QR code carries the ticket reference plus a short HMAC of it. That stops a
    /// made-up reference passing as real - an attacker would need the signing key to
    /// produce a matching signature. It does NOT stop a passenger forwarding a
    /// screenshot of their own genuine pass to a friend; that is handled separately by
    /// single-use boarding (Tickets.BoardingStatus), which is the check that actually
    /// matters on a bus.
    /// </summary>
    public static class TicketService
    {
        /// <summary>
        /// Used when SystemSettings has no row, or no price in it. The group decided
        /// (7 November 2026) on a fixed fare of R10 per trip, replacing R120.
        /// </summary>
        private const decimal FallbackTicketPrice = 10.00m;

        // ==================================================================
        //  PASSENGER
        // ==================================================================

        /// <summary>
        /// Finds the Passengers row for this email, or creates one. Passengers is still
        /// a separate table from Users (spec v1.0 Part 2, explicit keep list), so a
        /// signed-in user does not automatically have a passenger record - this is what
        /// bridges the two without asking anybody to retype their own name.
        ///
        /// Runs inside the caller's transaction so a half-made passenger can never
        /// survive a failed booking.
        /// </summary>
        public static int FindOrCreatePassenger(SqlConnection connection, SqlTransaction transaction,
                                                string fullName, string phoneNumber, string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("A passenger needs an email address.", "email");

            using (var find = new SqlCommand(
                "SELECT TOP (1) PassengerID FROM Passengers WHERE Email = @Email ORDER BY PassengerID",
                connection, transaction))
            {
                find.Parameters.Add("@Email", SqlDbType.VarChar, 100).Value = email.Trim();
                object existing = find.ExecuteScalar();
                if (existing != null && existing != DBNull.Value)
                    return Convert.ToInt32(existing, CultureInfo.InvariantCulture);
            }

            using (var insert = new SqlCommand(
                @"INSERT INTO Passengers (FullName, PhoneNumber, Email)
                  VALUES (@FullName, @PhoneNumber, @Email);
                  SELECT CAST(SCOPE_IDENTITY() AS INT);", connection, transaction))
            {
                insert.Parameters.Add("@FullName", SqlDbType.VarChar, 100).Value =
                    string.IsNullOrWhiteSpace(fullName) ? (object)DBNull.Value : fullName.Trim();
                insert.Parameters.Add("@PhoneNumber", SqlDbType.VarChar, 20).Value =
                    string.IsNullOrWhiteSpace(phoneNumber) ? (object)DBNull.Value : phoneNumber.Trim();
                insert.Parameters.Add("@Email", SqlDbType.VarChar, 100).Value = email.Trim();

                return Convert.ToInt32(insert.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
        }

        /// <summary>
        /// The counter equivalent of FindOrCreatePassenger, for a passenger being
        /// served at the depot by the System Administrator.
        ///
        /// HOW THE PASSENGER IS IDENTIFIED
        ///   By email address only - the same key BookTicket and My Tickets use, so a
        ///   ticket sold at the counter appears in the passenger's own account.
        ///
        ///   The previous version also matched on phone number. That attached every
        ///   sale that reused a phone number already on file to the earlier passenger,
        ///   so the ticket carried the earlier person's name, not the one typed at the
        ///   counter. Phone is now stored with a new record but never used to match.
        ///
        /// WHEN THE EMAIL IS ALREADY KNOWN
        ///   If a passenger record (or a registered user account) already has this
        ///   email under a DIFFERENT name, nothing is created and 0 is returned, with
        ///   the name on record in nameOnRecord. The caller refuses the sale; issuing a
        ///   ticket in somebody else's name is the exact fault this replaces. Names are
        ///   compared ignoring case and extra spaces. A record with no name is given
        ///   the name typed at the counter.
        ///
        /// Runs inside the caller's transaction.
        /// </summary>
        /// <returns>The PassengerID, or 0 when the email belongs to someone else.</returns>
        public static int FindOrCreateCounterPassenger(SqlConnection connection, SqlTransaction transaction,
                                                       string fullName, string phoneNumber, string email,
                                                       out string nameOnRecord)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                throw new ArgumentException("A counter passenger needs a name.", "fullName");
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("A counter passenger needs an email address.", "email");

            string name = fullName.Trim();
            string mail = email.Trim();
            bool hasPhone = !string.IsNullOrWhiteSpace(phoneNumber);
            nameOnRecord = name;

            // 1. An existing passenger record with this email.
            using (var find = new SqlCommand(
                @"SELECT TOP (1) PassengerID, FullName
                  FROM   Passengers
                  WHERE  LTRIM(RTRIM(Email)) = @Email
                  ORDER BY PassengerID", connection, transaction))
            {
                find.Parameters.Add("@Email", SqlDbType.VarChar, 100).Value = mail;

                int existingId = 0;
                string existingName = null;
                using (SqlDataReader reader = find.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        existingId = Convert.ToInt32(reader["PassengerID"], CultureInfo.InvariantCulture);
                        existingName = reader["FullName"] == DBNull.Value ? null : Convert.ToString(reader["FullName"]);
                    }
                }

                if (existingId > 0)
                {
                    if (string.IsNullOrWhiteSpace(existingName))
                    {
                        // A record with no name - give it the one typed at the counter.
                        using (var fill = new SqlCommand(
                            "UPDATE Passengers SET FullName = @FullName WHERE PassengerID = @ID",
                            connection, transaction))
                        {
                            fill.Parameters.Add("@FullName", SqlDbType.VarChar, 100).Value = name;
                            fill.Parameters.Add("@ID", SqlDbType.Int).Value = existingId;
                            fill.ExecuteNonQuery();
                        }
                        return existingId;
                    }

                    nameOnRecord = existingName.Trim();
                    return TicketRules.SameName(existingName, name) ? existingId : 0;
                }
            }

            // 2. No passenger record yet, but the email may belong to a registered
            //    account (for example a passenger added under Manage Users who has not
            //    booked before). Their account name is the one the system knows.
            string accountPhone = null;
            using (var account = new SqlCommand(
                @"SELECT TOP (1) FullName, PhoneNumber
                  FROM   Users
                  WHERE  LTRIM(RTRIM(Email)) = @Email", connection, transaction))
            {
                account.Parameters.Add("@Email", SqlDbType.VarChar, 100).Value = mail;
                using (SqlDataReader reader = account.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        string accountName = Convert.ToString(reader["FullName"]);
                        accountPhone = reader["PhoneNumber"] == DBNull.Value ? null : Convert.ToString(reader["PhoneNumber"]);

                        if (!string.IsNullOrWhiteSpace(accountName))
                        {
                            nameOnRecord = accountName.Trim();
                            if (!TicketRules.SameName(accountName, name))
                                return 0;
                        }
                    }
                }
            }

            // 3. Create the passenger record.
            using (var insert = new SqlCommand(
                @"INSERT INTO Passengers (FullName, PhoneNumber, Email)
                  VALUES (@FullName, @PhoneNumber, @Email);
                  SELECT CAST(SCOPE_IDENTITY() AS INT);", connection, transaction))
            {
                string phone = hasPhone ? phoneNumber.Trim()
                             : (string.IsNullOrWhiteSpace(accountPhone) ? null : accountPhone.Trim());

                insert.Parameters.Add("@FullName", SqlDbType.VarChar, 100).Value = nameOnRecord;
                insert.Parameters.Add("@PhoneNumber", SqlDbType.VarChar, 20).Value =
                    phone == null ? (object)DBNull.Value : phone;
                insert.Parameters.Add("@Email", SqlDbType.VarChar, 100).Value = mail;

                return Convert.ToInt32(insert.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
        }

        // ==================================================================
        //  SEATS
        // ==================================================================

        /// <summary>Capacity of the bus on this trip, or 0 if it cannot be determined.</summary>
        public static int GetCapacity(SqlConnection connection, SqlTransaction transaction, int scheduleId)
        {
            using (var cmd = new SqlCommand(
                @"SELECT b.Capacity
                  FROM   Schedules s INNER JOIN Buses b ON b.BusID = s.BusID
                  WHERE  s.ScheduleID = @ScheduleID", connection, transaction))
            {
                cmd.Parameters.Add("@ScheduleID", SqlDbType.Int).Value = scheduleId;
                object value = cmd.ExecuteScalar();
                return value == null || value == DBNull.Value
                    ? 0
                    : Convert.ToInt32(value, CultureInfo.InvariantCulture);
            }
        }

        public static int GetSeatsSold(SqlConnection connection, SqlTransaction transaction, int scheduleId)
        {
            using (var cmd = new SqlCommand(
                "SELECT COUNT(*) FROM Tickets WHERE ScheduleID = @ScheduleID", connection, transaction))
            {
                cmd.Parameters.Add("@ScheduleID", SqlDbType.Int).Value = scheduleId;
                return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
        }

        /// <summary>
        /// Every seat on this trip that nobody holds, in seating order. Addendum A
        /// section A1 inverts the Sprint 1 "is this seat taken?" query: instead of
        /// letting someone type a seat and then telling them it is gone, the screen
        /// only ever offers seats that are free.
        /// </summary>
        public static string[] GetAvailableSeats(SqlConnection connection, SqlTransaction transaction, int scheduleId)
        {
            int capacity = GetCapacity(connection, transaction, scheduleId);
            if (capacity <= 0) return new string[0];

            var taken = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);

            using (var cmd = new SqlCommand(
                "SELECT SeatNumber FROM Tickets WHERE ScheduleID = @ScheduleID AND SeatNumber IS NOT NULL",
                connection, transaction))
            {
                cmd.Parameters.Add("@ScheduleID", SqlDbType.Int).Value = scheduleId;
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                        taken.Add(Convert.ToString(reader["SeatNumber"]).Trim());
                }
            }

            var free = new System.Collections.Generic.List<string>();
            for (int index = 0; index < capacity; index++)
            {
                string seat = SeatLabel(index);
                if (!taken.Contains(seat)) free.Add(seat);
            }

            return free.ToArray();
        }

        /// <summary>Seat 0 is A1, seat 4 is B1 (see TicketRules).</summary>
        public static string SeatLabel(int zeroBasedIndex)
        {
            return TicketRules.SeatLabel(zeroBasedIndex);
        }

        // ==================================================================
        //  PRICE
        // ==================================================================

        /// <summary>
        /// The fare, from SystemSettings.DefaultTicketPrice. Sprint 1 left that column
        /// unread and made staff type a price; Addendum A section A1 wires it up.
        /// </summary>
        public static decimal GetDefaultPrice(SqlConnection connection, SqlTransaction transaction)
        {
            using (var cmd = new SqlCommand(
                "SELECT TOP (1) DefaultTicketPrice FROM SystemSettings ORDER BY SettingID",
                connection, transaction))
            {
                object value = cmd.ExecuteScalar();
                if (value == null || value == DBNull.Value) return FallbackTicketPrice;

                decimal price = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
                return price > 0 ? price : FallbackTicketPrice;
            }
        }

        // ==================================================================
        //  REFERENCE AND SIGNATURE
        // ==================================================================

        /// <summary>The human-facing reference, for example FBD-260828-0417, built from the ticket id.</summary>
        public static string BuildReference(int ticketId, DateTime bookedOn)
        {
            return TicketRules.BuildReference(ticketId, bookedOn);
        }

        /// <summary>The signature printed in the boarding-pass QR code (see TicketSigner).</summary>
        public static string BuildToken(int ticketId, int scheduleId)
        {
            return Signer.BuildToken(ticketId, scheduleId);
        }

        /// <summary>Constant-time check of a presented signature.</summary>
        public static bool TokenMatches(int ticketId, int scheduleId, string presented)
        {
            return Signer.TokenMatches(ticketId, scheduleId, presented);
        }

        private static readonly Lazy<TicketSigner> LazySigner = new Lazy<TicketSigner>(CreateSigner);

        private static TicketSigner Signer
        {
            get { return LazySigner.Value; }
        }

        /// <summary>
        /// The signing key comes from TicketSigningKey in Web.secrets.config, which is not in
        /// source control (scripts/setup.ps1 creates it with a random key). There is no
        /// built-in fallback key: a key anyone can read in the repository would let anyone
        /// forge a boarding pass, so the site refuses to issue passes until one is set.
        /// </summary>
        private static TicketSigner CreateSigner()
        {
            string key = ConfigurationManager.AppSettings["TicketSigningKey"];
            if (string.IsNullOrWhiteSpace(key) || key.Length < TicketSigner.MinimumKeyLength
                || key.StartsWith("replace-with", StringComparison.OrdinalIgnoreCase))
                throw new ConfigurationErrorsException(
                    "TicketSigningKey is missing or shorter than " + TicketSigner.MinimumKeyLength + " characters. "
                    + "Run scripts\\setup.ps1, or copy Web.secrets.config.example to Web.secrets.config and set a long random key.");
            return new TicketSigner(key);
        }
    }
}
