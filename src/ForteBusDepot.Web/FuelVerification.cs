using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using ForteBusDepot.Core.Fuel;
using System.Globalization;
using System.Web;

namespace ForteBusDepot.Web
{
    /// <summary>
    /// The checks the system runs on every fuel entry a driver captures.
    ///
    /// OPERATIONS PASS (October 2026)
    /// ------------------------------
    /// "Fuel capturing should be done by the driver but reflect on the admin - the
    /// system should be able to monitor and verify the fuel and cost details."
    ///
    /// The driver is the person at the pump, so the driver captures the fill (Log
    /// Fuel). The administrator should not have to re-check every slip by hand, so the
    /// SYSTEM checks each one against what it already knows about that bus and the
    /// fleet. A fill that passes every check is Verified straight away. A fill that
    /// fails any check is Flagged, with the reasons, and waits on Fuel Reports for the
    /// administrator to approve or reject it. Rejected fills are kept for the record
    /// but left out of every total and of the efficiency report.
    ///
    ///   Odometer        must be higher than the highest reading already recorded
    ///                   for the bus
    ///   Distance        no more than MaxKmBetweenFills since the last fill
    ///   Efficiency      km per litre since the last fill between MinKmPerLitre and
    ///                   MaxKmPerLitre - outside that, the litres or the odometer is wrong
    ///   Fill size       no more than MaxFillLitres in one fill
    ///   Price per litre within PriceTolerance of the fleet's recent verified average,
    ///                   or inside a sane range while there is too little history
    ///   Duplicates      a second fill for the same bus on the same day, or a receipt
    ///                   number already used
    ///
    /// The thresholds are constants here, in one place, so the rule and its
    /// explanation in the documentation cannot drift apart.
    /// </summary>
    public static class FuelVerification
    {
        public const string StatusVerified = FuelRules.StatusVerified;
        public const string StatusFlagged = FuelRules.StatusFlagged;
        public const string StatusRejected = FuelRules.StatusRejected;

        /// <summary>Largest believable single fill for a bus, in litres.</summary>
        public const decimal MaxFillLitres = FuelRules.MaxFillLitres;

        /// <summary>Below this a bus has burnt implausibly much fuel per km.</summary>
        public const decimal MinKmPerLitre = FuelRules.MinKmPerLitre;

        /// <summary>Above this a bus has covered implausibly far per litre.</summary>
        public const decimal MaxKmPerLitre = FuelRules.MaxKmPerLitre;

        /// <summary>Furthest a bus is expected to run between two fills.</summary>
        public const decimal MaxKmBetweenFills = FuelRules.MaxKmBetweenFills;

        /// <summary>Allowed difference from the recent average price per litre (15%).</summary>
        public const decimal PriceTolerance = FuelRules.PriceTolerance;

        /// <summary>Days of verified fills the average price is taken over.</summary>
        public const int PriceLookbackDays = FuelRules.PriceLookbackDays;

        /// <summary>Fewest verified fills needed before the average is trusted.</summary>
        public const int MinPriceSamples = FuelRules.MinPriceSamples;

        /// <summary>Fallback sane range for the price per litre while history is thin.</summary>
        public const decimal MinPricePerLitre = FuelRules.MinPricePerLitre;
        public const decimal MaxPricePerLitre = FuelRules.MaxPricePerLitre;

        // ------------------------------------------------------------------
        //  THE CHECKS
        // ------------------------------------------------------------------

        /// <summary>
        /// Runs every check and returns the reasons the entry should be reviewed.
        /// An empty list means the fill is verified. Rejected entries never count as
        /// history, so a fill the administrator threw out cannot distort the next one.
        /// </summary>
        public static List<string> Check(SqlConnection con, SqlTransaction tx, int busId,
                                         decimal litres, decimal cost, decimal odometer,
                                         string receiptNumber, DateTime fuelDate)
        {
            // This method only gathers what the database knows. The rules themselves
            // live in ForteBusDepot.Core (FuelRules), where they are unit tested.
            var fill = new FuelFill { Litres = litres, Cost = cost, Odometer = odometer, ReceiptNumber = receiptNumber };
            var history = new FuelHistory();

            object previous = Scalar(con, tx, @"
                SELECT MAX(OdometerReading)
                FROM   FuelLogs
                WHERE  BusID = @BusID
                  AND  OdometerReading IS NOT NULL
                  AND  VerificationStatus <> 'Rejected'",
                cmd => cmd.Parameters.Add("@BusID", SqlDbType.Int).Value = busId);
            if (previous != null && previous != DBNull.Value)
                history.PreviousOdometer = Convert.ToDecimal(previous, CultureInfo.InvariantCulture);

            using (var cmd = new SqlCommand(@"
                SELECT COUNT(*) AS Samples,
                       SUM(FuelCost) / NULLIF(SUM(LitresFilled), 0) AS AvgPrice
                FROM   FuelLogs
                WHERE  VerificationStatus = 'Verified'
                  AND  LitresFilled > 0 AND FuelCost > 0
                  AND  FuelDate >= DATEADD(DAY, -@Days, @FuelDate)", con, tx))
            {
                cmd.Parameters.Add("@Days", SqlDbType.Int).Value = PriceLookbackDays;
                cmd.Parameters.Add("@FuelDate", SqlDbType.Date).Value = fuelDate.Date;

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        history.RecentPriceSamples = Convert.ToInt32(reader["Samples"], CultureInfo.InvariantCulture);
                        if (reader["AvgPrice"] != DBNull.Value)
                            history.RecentAveragePrice = Convert.ToDecimal(reader["AvgPrice"], CultureInfo.InvariantCulture);
                    }
                }
            }

            history.FillsSameDay = Convert.ToInt32(Scalar(con, tx, @"
                SELECT COUNT(*) FROM FuelLogs
                WHERE  BusID = @BusID AND FuelDate = @FuelDate AND VerificationStatus <> 'Rejected'",
                cmd =>
                {
                    cmd.Parameters.Add("@BusID", SqlDbType.Int).Value = busId;
                    cmd.Parameters.Add("@FuelDate", SqlDbType.Date).Value = fuelDate.Date;
                }), CultureInfo.InvariantCulture);

            if (!string.IsNullOrWhiteSpace(receiptNumber))
            {
                history.ReceiptAlreadyUsed = Convert.ToInt32(Scalar(con, tx, @"
                    SELECT COUNT(*) FROM FuelLogs
                    WHERE  ReceiptNumber = @Receipt AND VerificationStatus <> 'Rejected'",
                    cmd => cmd.Parameters.Add("@Receipt", SqlDbType.VarChar, 30).Value = receiptNumber.Trim()),
                    CultureInfo.InvariantCulture) > 0;
            }

            return FuelRules.Evaluate(fill, history);
        }

        // ------------------------------------------------------------------
        //  EFFICIENCY (v1.0 Part 5 - km/l per bus)
        // ------------------------------------------------------------------

        /// <summary>
        /// Verified fills with the distance since the bus's previous fill. Consecutive
        /// odometer readings are paired with LAG, ordered by reading so an entry captured
        /// late cannot produce a negative distance. The first fill of each bus has no
        /// previous reading and is left out of any km/l figure (guarding the division by
        /// zero the spec asks for). Selects from the CTE "fills".
        /// </summary>
        public const string FillsCte = @"
            WITH fills AS (
                SELECT f.FuelLogID, f.BusID, f.FuelDate, f.LitresFilled, f.FuelCost,
                       f.OdometerReading,
                       f.OdometerReading - LAG(f.OdometerReading)
                           OVER (PARTITION BY f.BusID ORDER BY f.OdometerReading, f.FuelLogID) AS KmSincePrevious
                FROM   FuelLogs f
                WHERE  f.VerificationStatus = 'Verified'
                  AND  f.OdometerReading IS NOT NULL
            )";

        // ------------------------------------------------------------------
        //  PRESENTATION
        // ------------------------------------------------------------------

        public static string StatusPill(object status)
        {
            string text = Convert.ToString(status);
            string css = text == StatusVerified ? "pill-ok"
                       : text == StatusFlagged ? "pill-warn"
                       : text == StatusRejected ? "pill-crit"
                       : "pill-muted";
            return "<span class=\"pill " + css + "\">"
                 + HttpUtility.HtmlEncode(string.IsNullOrEmpty(text) ? "Unknown" : text) + "</span>";
        }

        /// <summary>Price per litre for a table cell.</summary>
        public static string PricePerLitre(object cost, object litres)
        {
            decimal c, l;
            if (!decimal.TryParse(Convert.ToString(cost), NumberStyles.Any, CultureInfo.CurrentCulture, out c) ||
                !decimal.TryParse(Convert.ToString(litres), NumberStyles.Any, CultureInfo.CurrentCulture, out l) ||
                l <= 0m)
                return "<span class=\"muted-cell\">&mdash;</span>";

            return "R&nbsp;" + HttpUtility.HtmlEncode((c / l).ToString("N2", CultureInfo.CurrentCulture));
        }

        /// <summary>The flag reasons as a short bulleted cell.</summary>
        public static string FindingsCell(object notes)
        {
            string text = Convert.ToString(notes);
            if (string.IsNullOrWhiteSpace(text)) return "<span class=\"muted-cell\">&mdash;</span>";

            var parts = text.Split(new[] { " | " }, StringSplitOptions.RemoveEmptyEntries);
            var html = new System.Text.StringBuilder("<ul class=\"findings\">");
            foreach (string part in parts)
                html.Append("<li>").Append(HttpUtility.HtmlEncode(part)).Append("</li>");
            return html.Append("</ul>").ToString();
        }

        /// <summary>Joins findings for VerificationNotes (VARCHAR(500)).</summary>
        public static string JoinFindings(IList<string> findings)
        {
            string joined = string.Join(" | ", findings);
            return joined.Length <= 500 ? joined : joined.Substring(0, 497) + "...";
        }

        // ------------------------------------------------------------------

        private static object Scalar(SqlConnection con, SqlTransaction tx, string sql, Action<SqlCommand> addParameters)
        {
            using (var cmd = new SqlCommand(sql, con, tx))
            {
                addParameters(cmd);
                return cmd.ExecuteScalar();
            }
        }
    }
}
