using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web;
using ForteBusDepot.Core.Maintenance;

namespace ForteBusDepot.Web
{
    /// <summary>
    /// The two workshop checklists, and the rules that turn ticks into a result.
    ///
    /// WHY A CHECKLIST, AND WHY ONLY HERE
    /// ----------------------------------
    /// A walk-around inspection and a routine service are the same list of checks
    /// every time. Typing "tyres ok, brakes ok, lights ok" into a notes box is manual
    /// logging of something the system already knows the shape of, and a typed note
    /// cannot be counted or reported on. A repair is different - every repair is its
    /// own story - so repairs keep their free-text description.
    ///
    ///   Inspection checklist   Pass / Fail / N/A per item. The condition rating is
    ///                          DERIVED from the results (never chosen), and failed
    ///                          items can open a repair job automatically.
    ///   Service checklist      tick what was done. The description and the next
    ///                          service date are derived from it.
    ///
    /// The item lists are fixed reference data, held here rather than in a table:
    /// nothing edits them at run time, and a table nobody maintains is an entity the
    /// ERD has to defend for no benefit. Results are stored in ChecklistResults.
    /// </summary>
    public static class MaintenanceChecklist
    {
        // The vocabulary, the two lists and the rating rules live in ForteBusDepot.Core
        // (ChecklistRules), where they are unit tested. They are repeated here by name so
        // the pages and markup can keep using MaintenanceChecklist.X.

        public const string InspectionType = ChecklistRules.InspectionType;
        public const string RoutineServiceType = ChecklistRules.RoutineServiceType;
        public const string InspectionRepairType = ChecklistRules.InspectionRepairType;

        public const string ResultPass = ChecklistRules.ResultPass;
        public const string ResultFail = ChecklistRules.ResultFail;
        public const string ResultNotApplicable = ChecklistRules.ResultNotApplicable;

        public const string RatingGood = ChecklistRules.RatingGood;
        public const string RatingFair = ChecklistRules.RatingFair;
        public const string RatingPoor = ChecklistRules.RatingPoor;
        public const string RatingUnroadworthy = ChecklistRules.RatingUnroadworthy;

        public const int ServiceIntervalDays = ChecklistRules.ServiceIntervalDays;
        public const int PoorThreshold = ChecklistRules.PoorThreshold;

        public static IList<string> JobTypes { get { return ChecklistRules.JobTypes; } }
        public static IList<ChecklistItem> InspectionItems { get { return ChecklistRules.InspectionItems; } }
        public static IList<ChecklistItem> ServiceItems { get { return ChecklistRules.ServiceItems; } }

        public static bool IsCritical(string itemName) { return ChecklistRules.IsCritical(itemName); }
        public static string DeriveRating(IEnumerable<ChecklistResult> results) { return ChecklistRules.DeriveRating(results); }
        public static string DescribeFailures(IEnumerable<ChecklistResult> results) { return ChecklistRules.DescribeFailures(results); }
        public static string DescribeService(IEnumerable<ChecklistResult> results) { return ChecklistRules.DescribeService(results); }

        // ------------------------------------------------------------------
        //  STORAGE
        // ------------------------------------------------------------------

        /// <summary>
        /// Replaces the checklist rows of one Maintenance record. Runs inside the
        /// caller's transaction, so a record is never saved with half a checklist.
        /// </summary>
        public static void SaveResults(SqlConnection con, SqlTransaction tx,
                                       int maintenanceId, IEnumerable<ChecklistResult> results)
        {
            using (var delete = new SqlCommand(
                "DELETE FROM ChecklistResults WHERE MaintenanceID = @ID", con, tx))
            {
                delete.Parameters.Add("@ID", SqlDbType.Int).Value = maintenanceId;
                delete.ExecuteNonQuery();
            }

            const string insert = @"
                INSERT INTO ChecklistResults (MaintenanceID, ItemName, Result, Note)
                VALUES (@ID, @Item, @Result, @Note)";

            foreach (ChecklistResult r in results)
            {
                using (var cmd = new SqlCommand(insert, con, tx))
                {
                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = maintenanceId;
                    cmd.Parameters.Add("@Item", SqlDbType.VarChar, 100).Value = r.ItemName;
                    cmd.Parameters.Add("@Result", SqlDbType.VarChar, 10).Value = r.Result;
                    cmd.Parameters.Add("@Note", SqlDbType.VarChar, 255).Value =
                        string.IsNullOrWhiteSpace(r.Note) ? (object)DBNull.Value : Truncate(r.Note.Trim(), 255);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        /// <summary>Reads the checklist of one Maintenance record, in stored order.</summary>
        public static List<ChecklistResult> LoadResults(string connectionString, int maintenanceId)
        {
            var list = new List<ChecklistResult>();

            using (var con = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(@"
                SELECT ItemName, Result, Note
                FROM   ChecklistResults
                WHERE  MaintenanceID = @ID
                ORDER BY ResultID", con))
            {
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = maintenanceId;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new ChecklistResult(
                            Convert.ToString(reader["ItemName"]),
                            Convert.ToString(reader["Result"]),
                            reader["Note"] == DBNull.Value ? null : Convert.ToString(reader["Note"])));
                    }
                }
            }

            return list;
        }

        /// <summary>
        /// SQL fragment: the failed items of Maintenance row m, as one "; "-separated
        /// string. FOR XML PATH rather than STRING_AGG so it runs on SQL Server 2012+.
        /// </summary>
        public const string FailedItemsSql = @"
            STUFF((SELECT '; ' + cr.ItemName
                   FROM   ChecklistResults cr
                   WHERE  cr.MaintenanceID = m.MaintenanceID AND cr.Result = 'Fail'
                   ORDER BY cr.ResultID
                   FOR XML PATH(''), TYPE).value('.', 'VARCHAR(MAX)'), 1, 2, '')";

        // ------------------------------------------------------------------
        //  PRESENTATION
        // ------------------------------------------------------------------

        /// <summary>
        /// Failed items for a table cell, or a green "All passed". An inspection
        /// recorded before the checklist existed has no results at all, and shows a
        /// dash rather than claiming everything passed.
        /// </summary>
        public static string FailedCell(object failedItems, object checklistCount)
        {
            string text = Convert.ToString(failedItems);
            if (string.IsNullOrWhiteSpace(text))
            {
                int count;
                bool hasChecklist = int.TryParse(Convert.ToString(checklistCount), out count) && count > 0;
                return hasChecklist
                    ? "<span class=\"pill pill-ok\">All passed</span>"
                    : "<span class=\"muted-cell\">&mdash;</span>";
            }

            return MaintenanceView.Excerpt(text, 70);
        }

        /// <summary>A Pass / Fail / N/A result as a pill.</summary>
        public static string ResultPill(object result)
        {
            string text = Convert.ToString(result);
            string modifier = text == ResultPass ? "pill-ok"
                            : text == ResultFail ? "pill-crit"
                            : "pill-muted";
            return "<span class=\"pill " + modifier + "\">" + HttpUtility.HtmlEncode(text) + "</span>";
        }

        private static string Truncate(string text, int max)
        {
            return text.Length <= max ? text : text.Substring(0, max);
        }
    }
}
