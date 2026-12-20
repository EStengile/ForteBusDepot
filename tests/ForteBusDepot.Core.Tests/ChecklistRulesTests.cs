using System;
using System.Collections.Generic;
using System.Linq;
using ForteBusDepot.Core.Maintenance;
using Xunit;

namespace ForteBusDepot.Core.Tests
{
    public class ChecklistRulesTests
    {
        private static List<ChecklistResult> AllPass()
        {
            return ChecklistRules.InspectionItems
                .Select(i => new ChecklistResult(i.Name, ChecklistRules.ResultPass, null)).ToList();
        }

        private static List<ChecklistResult> Fail(params string[] names)
        {
            return ChecklistRules.InspectionItems
                .Select(i => new ChecklistResult(i.Name,
                    names.Contains(i.Name) ? ChecklistRules.ResultFail : ChecklistRules.ResultPass, null))
                .ToList();
        }

        [Fact]
        public void Nothing_failed_is_good()
        {
            Assert.Equal(ChecklistRules.RatingGood, ChecklistRules.DeriveRating(AllPass()));
        }

        [Fact]
        public void One_or_two_minor_failures_is_fair()
        {
            Assert.Equal(ChecklistRules.RatingFair, ChecklistRules.DeriveRating(Fail("Horn")));
            Assert.Equal(ChecklistRules.RatingFair, ChecklistRules.DeriveRating(Fail("Horn", "Mirrors")));
        }

        [Fact]
        public void Three_minor_failures_is_poor()
        {
            Assert.Equal(ChecklistRules.RatingPoor, ChecklistRules.DeriveRating(Fail("Horn", "Mirrors", "Bodywork and interior")));
        }

        [Fact]
        public void Any_critical_failure_is_unroadworthy_on_its_own()
        {
            Assert.Equal(ChecklistRules.RatingUnroadworthy, ChecklistRules.DeriveRating(Fail("Brakes (service and parking)")));
        }

        [Fact]
        public void Not_applicable_items_do_not_count_as_failures()
        {
            var results = AllPass();
            results[0] = new ChecklistResult(results[0].ItemName, ChecklistRules.ResultNotApplicable, null);
            Assert.Equal(ChecklistRules.RatingGood, ChecklistRules.DeriveRating(results));
        }

        [Fact]
        public void Five_inspection_items_are_critical()
        {
            Assert.Equal(5, ChecklistRules.InspectionItems.Count(i => i.Critical));
            Assert.True(ChecklistRules.IsCritical("steering"));
            Assert.False(ChecklistRules.IsCritical("Horn"));
        }

        [Fact]
        public void Failures_are_described_with_their_notes()
        {
            var results = new List<ChecklistResult>
            {
                new ChecklistResult("Brakes (service and parking)", ChecklistRules.ResultFail, " squealing "),
                new ChecklistResult("Horn", ChecklistRules.ResultFail, null),
                new ChecklistResult("Mirrors", ChecklistRules.ResultPass, "fine")
            };
            Assert.Equal("Brakes (service and parking): squealing; Horn", ChecklistRules.DescribeFailures(results));
        }

        [Fact]
        public void Service_description_counts_the_tasks_done()
        {
            var results = ChecklistRules.ServiceItems.Take(8)
                .Select(i => new ChecklistResult(i.Name, ChecklistRules.ResultPass, null));
            Assert.StartsWith("Routine service - 8 of 10 tasks done:", ChecklistRules.DescribeService(results));
        }

        [Fact]
        public void The_next_service_is_ninety_days_later()
        {
            Assert.Equal(new DateTime(2027, 1, 30), ChecklistRules.NextServiceDate(new DateTime(2026, 11, 1, 14, 30, 0)));
        }
    }
}
