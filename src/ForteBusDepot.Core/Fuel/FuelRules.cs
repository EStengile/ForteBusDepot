using System;
using System.Collections.Generic;
using System.Globalization;

namespace ForteBusDepot.Core.Fuel
{
    /// <summary>What the driver entered for one fill.</summary>
    public sealed class FuelFill
    {
        public decimal Litres { get; set; }
        public decimal Cost { get; set; }
        public decimal Odometer { get; set; }
        public string ReceiptNumber { get; set; }

        public decimal PricePerLitre { get { return Litres > 0m ? Cost / Litres : 0m; } }
    }

    /// <summary>What the database already knows that the checks compare a fill against.</summary>
    public sealed class FuelHistory
    {
        /// <summary>The highest odometer reading recorded for this bus, ignoring rejected fills.</summary>
        public decimal? PreviousOdometer { get; set; }

        /// <summary>Average price per litre of verified fills in the last <see cref="FuelRules.PriceLookbackDays"/> days.</summary>
        public decimal? RecentAveragePrice { get; set; }

        /// <summary>How many fills <see cref="RecentAveragePrice"/> is based on.</summary>
        public int RecentPriceSamples { get; set; }

        /// <summary>Other fills for this bus on the same date, ignoring rejected ones.</summary>
        public int FillsSameDay { get; set; }

        /// <summary>True when the receipt number is already on another fill.</summary>
        public bool ReceiptAlreadyUsed { get; set; }
    }

    /// <summary>
    /// Checks a fuel fill logged by a driver. A fill with no findings is Verified; any finding
    /// marks it Flagged for an administrator to approve or reject.
    /// </summary>
    public static class FuelRules
    {
        public const string StatusVerified = "Verified";
        public const string StatusFlagged = "Flagged";
        public const string StatusRejected = "Rejected";

        public const decimal MaxFillLitres = 400m;
        public const decimal MinKmPerLitre = 1.5m;
        public const decimal MaxKmPerLitre = 8m;
        public const decimal MaxKmBetweenFills = 1500m;
        public const decimal PriceTolerance = 0.15m;
        public const int PriceLookbackDays = 60;
        public const int MinPriceSamples = 3;
        public const decimal MinPricePerLitre = 15m;
        public const decimal MaxPricePerLitre = 35m;

        /// <summary>Returns the reasons the fill should be reviewed. An empty list means it is verified.</summary>
        public static List<string> Evaluate(FuelFill fill, FuelHistory history)
        {
            if (fill == null) throw new ArgumentNullException("fill");
            history = history ?? new FuelHistory();

            var findings = new List<string>();
            decimal pricePerLitre = fill.PricePerLitre;

            if (fill.Litres > MaxFillLitres)
                findings.Add(string.Format(CultureInfo.InvariantCulture,
                    "{0:N0} litres is more than a bus holds in one fill (limit {1:N0} litres).", fill.Litres, MaxFillLitres));

            if (history.PreviousOdometer.HasValue)
            {
                decimal last = history.PreviousOdometer.Value;
                decimal distance = fill.Odometer - last;

                if (distance <= 0m)
                {
                    findings.Add(string.Format(CultureInfo.InvariantCulture,
                        "The odometer reading ({0:N0} km) is not higher than the last one recorded for this bus ({1:N0} km).",
                        fill.Odometer, last));
                }
                else
                {
                    if (distance > MaxKmBetweenFills)
                        findings.Add(string.Format(CultureInfo.InvariantCulture,
                            "{0:N0} km since the last fill is further than a bus runs on one tank (limit {1:N0} km).",
                            distance, MaxKmBetweenFills));

                    decimal kmPerLitre = fill.Litres > 0m ? distance / fill.Litres : 0m;
                    if (kmPerLitre < MinKmPerLitre || kmPerLitre > MaxKmPerLitre)
                        findings.Add(string.Format(CultureInfo.InvariantCulture,
                            "{0:N1} km per litre since the last fill is outside the expected {1:N1} to {2:N1} - "
                            + "the litres or the odometer reading may be wrong.",
                            kmPerLitre, MinKmPerLitre, MaxKmPerLitre));
                }
            }

            decimal average = history.RecentAveragePrice ?? 0m;
            if (history.RecentPriceSamples >= MinPriceSamples && average > 0m)
            {
                decimal difference = (pricePerLitre - average) / average;
                if (Math.Abs(difference) > PriceTolerance)
                    findings.Add(string.Format(CultureInfo.InvariantCulture,
                        "R {0:N2} per litre is {1:N0}% {2} the fleet's recent average of R {3:N2}.",
                        pricePerLitre, Math.Abs(difference) * 100m, difference > 0 ? "above" : "below", average));
            }
            else if (pricePerLitre < MinPricePerLitre || pricePerLitre > MaxPricePerLitre)
            {
                findings.Add(string.Format(CultureInfo.InvariantCulture,
                    "R {0:N2} per litre is outside the expected R {1:N0} to R {2:N0}.",
                    pricePerLitre, MinPricePerLitre, MaxPricePerLitre));
            }

            if (history.FillsSameDay > 0)
                findings.Add("This bus already has a fill recorded on this date.");

            if (history.ReceiptAlreadyUsed && !string.IsNullOrWhiteSpace(fill.ReceiptNumber))
                findings.Add("Receipt number " + fill.ReceiptNumber.Trim() + " has already been used on another fill.");

            return findings;
        }

        /// <summary>Verified when there are no findings, otherwise Flagged.</summary>
        public static string StatusFor(ICollection<string> findings)
        {
            return findings == null || findings.Count == 0 ? StatusVerified : StatusFlagged;
        }
    }
}
