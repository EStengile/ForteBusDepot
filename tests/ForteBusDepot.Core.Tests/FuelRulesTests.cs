using ForteBusDepot.Core.Fuel;
using Xunit;

namespace ForteBusDepot.Core.Tests
{
    public class FuelRulesTests
    {
        // A normal fill: 60 litres at R 23/l after 200 km (3.3 km/l).
        private static FuelFill NormalFill()
        {
            return new FuelFill { Litres = 60m, Cost = 1380m, Odometer = 10200m, ReceiptNumber = "R-1001" };
        }

        private static FuelHistory NormalHistory()
        {
            return new FuelHistory { PreviousOdometer = 10000m, RecentAveragePrice = 23m, RecentPriceSamples = 5 };
        }

        [Fact]
        public void A_normal_fill_is_verified()
        {
            var findings = FuelRules.Evaluate(NormalFill(), NormalHistory());
            Assert.Empty(findings);
            Assert.Equal(FuelRules.StatusVerified, FuelRules.StatusFor(findings));
        }

        [Fact]
        public void The_first_fill_of_a_bus_skips_the_odometer_checks()
        {
            var history = NormalHistory();
            history.PreviousOdometer = null;
            Assert.Empty(FuelRules.Evaluate(NormalFill(), history));
        }

        [Fact]
        public void An_odometer_that_went_backwards_is_flagged()
        {
            var fill = NormalFill();
            fill.Odometer = 9900m;
            var findings = FuelRules.Evaluate(fill, NormalHistory());
            Assert.Single(findings);
            Assert.Contains("not higher", findings[0]);
            Assert.Equal(FuelRules.StatusFlagged, FuelRules.StatusFor(findings));
        }

        [Fact]
        public void An_oversized_fill_is_flagged()
        {
            var fill = NormalFill();
            fill.Litres = 450m;
            fill.Cost = 450m * 23m;
            fill.Odometer = 11500m; // keeps km/l in range
            Assert.Contains(FuelRules.Evaluate(fill, NormalHistory()), f => f.Contains("more than a bus holds"));
        }

        [Fact]
        public void Too_far_between_fills_is_flagged()
        {
            var fill = NormalFill();
            fill.Litres = 400m;
            fill.Cost = 400m * 23m;
            fill.Odometer = 11600m;
            Assert.Contains(FuelRules.Evaluate(fill, NormalHistory()), f => f.Contains("further than a bus runs"));
        }

        [Fact]
        public void Implausible_fuel_efficiency_is_flagged()
        {
            var fill = NormalFill();
            fill.Odometer = 10010m; // 10 km on 60 litres
            Assert.Contains(FuelRules.Evaluate(fill, NormalHistory()), f => f.Contains("km per litre"));
        }

        [Fact]
        public void A_price_far_from_the_recent_average_is_flagged()
        {
            var fill = NormalFill();
            fill.Cost = 60m * 30m; // R 30/l against an average of R 23/l
            Assert.Contains(FuelRules.Evaluate(fill, NormalHistory()), f => f.Contains("above"));
        }

        [Fact]
        public void With_little_history_the_fixed_price_range_is_used()
        {
            var history = NormalHistory();
            history.RecentPriceSamples = 1;
            var fill = NormalFill();
            fill.Cost = 60m * 40m;
            Assert.Contains(FuelRules.Evaluate(fill, history), f => f.Contains("outside the expected R"));
        }

        [Fact]
        public void Duplicate_fills_and_reused_receipts_are_flagged()
        {
            var history = NormalHistory();
            history.FillsSameDay = 1;
            history.ReceiptAlreadyUsed = true;
            var findings = FuelRules.Evaluate(NormalFill(), history);
            Assert.Equal(2, findings.Count);
        }
    }
}
