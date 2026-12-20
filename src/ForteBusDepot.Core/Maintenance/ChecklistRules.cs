using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ForteBusDepot.Core.Maintenance
{
    /// <summary>One line of a checklist definition.</summary>
    public sealed class ChecklistItem
    {
        public ChecklistItem(string name, bool critical)
        {
            Name = name;
            Critical = critical;
        }

        public string Name { get; private set; }

        /// <summary>A failure on this item makes the bus unroadworthy.</summary>
        public bool Critical { get; private set; }
    }

    /// <summary>One recorded result: Pass, Fail or N/A, with an optional note.</summary>
    public sealed class ChecklistResult
    {
        public ChecklistResult(string itemName, string result, string note)
        {
            ItemName = itemName;
            Result = result;
            Note = note;
        }

        public string ItemName { get; private set; }
        public string Result { get; private set; }
        public string Note { get; private set; }
    }

    /// <summary>
    /// The two workshop checklists (a walk-around inspection and a routine service) and the
    /// rules that turn ticks into a result. The bus's condition rating is worked out from the
    /// inspection, never chosen by hand.
    /// </summary>
    public static class ChecklistRules
    {
        public const string InspectionType = "Inspection";
        public const string RoutineServiceType = "Routine service";
        public const string InspectionRepairType = "Repair (from inspection)";

        public const string ResultPass = "Pass";
        public const string ResultFail = "Fail";
        public const string ResultNotApplicable = "N/A";

        public const string RatingGood = "Good";
        public const string RatingFair = "Fair";
        public const string RatingPoor = "Poor";
        public const string RatingUnroadworthy = "Unroadworthy";

        /// <summary>Days from a routine service to the next one.</summary>
        public const int ServiceIntervalDays = 90;

        /// <summary>Non-critical failures at which a bus drops from Fair to Poor.</summary>
        public const int PoorThreshold = 3;

        /// <summary>The job types offered on Bus Maintenance, in the order shown.</summary>
        public static readonly IList<string> JobTypes = new List<string>
        {
            RoutineServiceType,
            InspectionRepairType,
            "Brake repair",
            "Engine repair",
            "Electrical repair",
            "Tyre replacement",
            "Bodywork",
            "Other"
        }.AsReadOnly();

        /// <summary>Walk-around inspection. A failed critical item makes the bus unroadworthy on its own.</summary>
        public static readonly IList<ChecklistItem> InspectionItems = new List<ChecklistItem>
        {
            new ChecklistItem("Brakes (service and parking)",         true),
            new ChecklistItem("Steering",                             true),
            new ChecklistItem("Tyres and wheel nuts",                 true),
            new ChecklistItem("Headlights, brake lights, indicators", true),
            new ChecklistItem("Doors and emergency exits",            true),
            new ChecklistItem("Seats and seatbelts",                  false),
            new ChecklistItem("Mirrors",                              false),
            new ChecklistItem("Windscreen and wipers",                false),
            new ChecklistItem("Horn",                                 false),
            new ChecklistItem("Fluid levels and leaks",               false),
            new ChecklistItem("Fire extinguisher and first-aid kit",  false),
            new ChecklistItem("Bodywork and interior",                false)
        }.AsReadOnly();

        /// <summary>Routine service tasks. Ticked means done.</summary>
        public static readonly IList<ChecklistItem> ServiceItems = new List<ChecklistItem>
        {
            new ChecklistItem("Engine oil and filter changed",   false),
            new ChecklistItem("Air filter checked or replaced",  false),
            new ChecklistItem("Fuel filter checked",             false),
            new ChecklistItem("Brake pads and discs checked",    false),
            new ChecklistItem("Tyre pressure and tread checked", false),
            new ChecklistItem("Coolant level checked",           false),
            new ChecklistItem("Battery and terminals checked",   false),
            new ChecklistItem("Belts and hoses checked",         false),
            new ChecklistItem("Lights checked",                  false),
            new ChecklistItem("Road test completed",             false)
        }.AsReadOnly();

        public static bool IsCritical(string itemName)
        {
            return InspectionItems.Any(i => i.Critical &&
                string.Equals(i.Name, itemName, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// The condition rating:
        ///   any critical item failed       Unroadworthy
        ///   3 or more other items failed   Poor
        ///   1 or 2 other items failed      Fair
        ///   nothing failed                 Good
        /// </summary>
        public static string DeriveRating(IEnumerable<ChecklistResult> results)
        {
            var failed = (results ?? Enumerable.Empty<ChecklistResult>()).Where(r => r.Result == ResultFail).ToList();

            if (failed.Any(r => IsCritical(r.ItemName))) return RatingUnroadworthy;
            if (failed.Count >= PoorThreshold) return RatingPoor;
            if (failed.Count > 0) return RatingFair;
            return RatingGood;
        }

        /// <summary>"Brakes (service and parking): squealing; Horn", for a repair job's description.</summary>
        public static string DescribeFailures(IEnumerable<ChecklistResult> results)
        {
            var parts = (results ?? Enumerable.Empty<ChecklistResult>())
                .Where(r => r.Result == ResultFail)
                .Select(r => string.IsNullOrWhiteSpace(r.Note) ? r.ItemName : r.ItemName + ": " + r.Note.Trim());

            return string.Join("; ", parts);
        }

        /// <summary>"Routine service - 8 of 10 tasks done: ...", the derived service description.</summary>
        public static string DescribeService(IEnumerable<ChecklistResult> results)
        {
            var done = (results ?? Enumerable.Empty<ChecklistResult>())
                .Where(r => r.Result == ResultPass).Select(r => r.ItemName).ToList();
            return string.Format(CultureInfo.InvariantCulture,
                "Routine service - {0} of {1} tasks done: {2}.",
                done.Count, ServiceItems.Count, string.Join(", ", done));
        }

        /// <summary>The next service date after a routine service on <paramref name="serviceDate"/>.</summary>
        public static DateTime NextServiceDate(DateTime serviceDate)
        {
            return serviceDate.Date.AddDays(ServiceIntervalDays);
        }
    }
}
