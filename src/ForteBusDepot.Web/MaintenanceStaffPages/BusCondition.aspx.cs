using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI.WebControls;
using ForteBusDepot.Web;
using ForteBusDepot.Core.Maintenance;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// Bus Condition - the walk-around inspection.
    ///
    /// OPERATIONS PASS (October 2026) - LESS MANUAL LOGGING
    /// ----------------------------------------------------
    /// The inspection was a condition dropdown and a free-text notes box. It is now
    /// a fixed checklist (MaintenanceChecklist.InspectionItems):
    ///
    ///   * every item starts at Pass, so a clean bus is a few clicks - only what
    ///     failed has to be touched;
    ///   * the CONDITION RATING IS DERIVED from the results, never chosen, so two
    ///     technicians cannot rate the same faults differently;
    ///   * failed items can open a Pending repair job in Bus Maintenance in the same
    ///     save, so the fault does not have to be typed a second time.
    ///
    /// WHERE THE RECORD LIVES
    /// v1.0 Part 2.3 (approved): BusConditions is merged into Maintenance. An
    /// inspection is a Maintenance row with MaintenanceType = 'Inspection', the
    /// derived ConditionRating and Status = 'Completed' (so it is never counted as
    /// pending work). Its checklist rows are in ChecklistResults. That single table
    /// is what lets the administrator's Fleet Condition page see every inspection.
    ///
    /// Prerequisite: Scripts\04_Sprint3_OperationsPass.sql.
    /// </summary>
    public partial class BusCondition : System.Web.UI.Page
    {
        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;

            try
            {
                LoadBuses();
                BindChecklist();
                LoadInspections();
                txtDate.Text = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);   // spec 4.3 - today, not typed
            }
            catch (SqlException)
            {
                ShowMessage("The inspection records could not be loaded. Check that "
                          + "04_Sprint3_OperationsPass.sql has been run.");
            }
        }

        // ------------------------------------------------------------------
        //  LOADING
        // ------------------------------------------------------------------

        private void LoadBuses()
        {
            // A retired bus is not on the road, so it is not inspected (spec 1.7).
            const string query = @"
                SELECT BusID, BusNumber
                FROM   Buses
                WHERE  ISNULL(Status, 'Active') <> 'Retired'
                ORDER BY BusNumber";

            ddlBus.Items.Clear();
            ddlBus.Items.Add(new ListItem("Select bus", string.Empty));

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                con.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                        ddlBus.Items.Add(new ListItem(
                            Convert.ToString(reader["BusNumber"]),
                            Convert.ToString(reader["BusID"])));
                }
            }
        }

        /// <summary>Draws the checklist with every item back at Pass.</summary>
        private void BindChecklist()
        {
            rptChecklist.DataSource = MaintenanceChecklist.InspectionItems;
            rptChecklist.DataBind();
        }

        private void LoadInspections()
        {
            string query = @"
                SELECT TOP (50)
                       b.BusNumber,
                       m.ConditionRating,
                       m.Description,
                       m.MaintenanceDate,
                       " + MaintenanceChecklist.FailedItemsSql + @" AS FailedItems,
                       (SELECT COUNT(*) FROM ChecklistResults cr
                         WHERE cr.MaintenanceID = m.MaintenanceID) AS ChecklistCount
                FROM   Maintenance m
                       INNER JOIN Buses b ON m.BusID = b.BusID
                WHERE  m.MaintenanceType = @Inspection
                ORDER BY m.MaintenanceDate DESC, m.MaintenanceID DESC";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            using (var adapter = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.Add("@Inspection", SqlDbType.VarChar, 100).Value = MaintenanceChecklist.InspectionType;

                var table = new DataTable();
                adapter.Fill(table);

                gvInspections.DataSource = table;
                gvInspections.DataBind();

                litInspectionCount.Text = table.Rows.Count == 1
                    ? "1 inspection"
                    : table.Rows.Count + " inspections";
            }
        }

        // ------------------------------------------------------------------
        //  SAVE
        // ------------------------------------------------------------------

        protected void btnSave_Click(object sender, EventArgs e)
        {
            // --- validation (spec 1.5) ------------------------------------
            int busId;
            if (!int.TryParse(ddlBus.SelectedValue, out busId) || busId <= 0)
            {
                ShowMessage("Choose the bus you inspected.");
                return;
            }

            DateTime inspectionDate;
            if (!DateTime.TryParse(txtDate.Text, CultureInfo.CurrentCulture, DateTimeStyles.None, out inspectionDate))
            {
                ShowMessage("Enter a valid inspection date.");
                return;
            }

            if (inspectionDate.Date > DateTime.Today)
            {
                ShowMessage("An inspection cannot be dated in the future.");
                return;
            }

            List<ChecklistResult> results = ReadChecklist();
            if (results.Count != MaintenanceChecklist.InspectionItems.Count)
            {
                ShowMessage("The checklist could not be read. Reload the page and try again.");
                return;
            }

            string rating = MaintenanceChecklist.DeriveRating(results);
            string failures = MaintenanceChecklist.DescribeFailures(results);
            bool hasFailures = failures.Length > 0;
            bool openJob = hasFailures && chkCreateJob.Checked;
            string notes = txtNotes.Text.Trim();

            // --- write: inspection, checklist and repair job together ------
            try
            {
                using (var con = new SqlConnection(ConnectionString))
                {
                    con.Open();
                    using (SqlTransaction tx = con.BeginTransaction())
                    {
                        int inspectionId = InsertMaintenance(con, tx, busId,
                            MaintenanceChecklist.InspectionType,
                            notes.Length == 0 ? null : notes,
                            inspectionDate, "Completed", rating);

                        MaintenanceChecklist.SaveResults(con, tx, inspectionId, results);

                        if (openJob)
                        {
                            string description = "Failed on inspection of "
                                + inspectionDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)
                                + ": " + failures;

                            InsertMaintenance(con, tx, busId,
                                MaintenanceChecklist.InspectionRepairType,
                                description.Length > 255 ? description.Substring(0, 252) + "..." : description,
                                DateTime.Today, "Pending", null);
                        }

                        tx.Commit();
                    }
                }

                AuditLog.Write("Inspection recorded for bus " + ddlBus.SelectedItem.Text + " - " + rating
                               + (openJob ? " (repair job opened)" : string.Empty));

                ShowMessage(BuildSavedMessage(rating, failures, openJob));

                txtNotes.Text = string.Empty;
                chkCreateJob.Checked = true;
                BindChecklist();
                LoadInspections();
            }
            catch (SqlException)
            {
                ShowMessage("The inspection could not be saved. Nothing was recorded - please try again shortly.");
            }
        }

        /// <summary>Reads the result and note of every checklist row.</summary>
        private List<ChecklistResult> ReadChecklist()
        {
            var results = new List<ChecklistResult>();

            foreach (RepeaterItem item in rptChecklist.Items)
            {
                var name = item.FindControl("hfItemName") as HiddenField;
                var result = item.FindControl("rblResult") as RadioButtonList;
                var note = item.FindControl("txtItemNote") as TextBox;
                if (name == null || result == null) continue;

                string value = result.SelectedValue;
                if (value != MaintenanceChecklist.ResultFail && value != MaintenanceChecklist.ResultNotApplicable)
                    value = MaintenanceChecklist.ResultPass;

                results.Add(new ChecklistResult(name.Value, value, note == null ? null : note.Text));
            }

            return results;
        }

        private static int InsertMaintenance(SqlConnection con, SqlTransaction tx, int busId, string type,
                                             string description, DateTime date, string status, string rating)
        {
            const string insert = @"
                INSERT INTO Maintenance
                       (BusID, MaintenanceType, Description, MaintenanceDate,
                        NextServiceDate, Cost, Status, ConditionRating)
                VALUES (@BusID, @Type, @Desc, @Date, NULL, NULL, @Status, @Rating);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (var cmd = new SqlCommand(insert, con, tx))
            {
                cmd.Parameters.Add("@BusID", SqlDbType.Int).Value = busId;
                cmd.Parameters.Add("@Type", SqlDbType.VarChar, 100).Value = type;
                cmd.Parameters.Add("@Desc", SqlDbType.VarChar, 255).Value =
                    string.IsNullOrEmpty(description) ? (object)DBNull.Value : description;
                cmd.Parameters.Add("@Date", SqlDbType.Date).Value = date.Date;
                cmd.Parameters.Add("@Status", SqlDbType.VarChar, 50).Value = status;
                cmd.Parameters.Add("@Rating", SqlDbType.VarChar, 50).Value =
                    string.IsNullOrEmpty(rating) ? (object)DBNull.Value : rating;

                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private static string BuildSavedMessage(string rating, string failures, bool openedJob)
        {
            if (failures.Length == 0)
                return "Inspection saved. Every item passed - condition Good.";

            string message = "Inspection saved. Condition " + rating + ". Failed: " + failures + ".";

            if (openedJob)
                message += " A repair job has been opened in Bus Maintenance.";

            if (rating == MaintenanceChecklist.RatingUnroadworthy)
                message += " A critical item failed - this bus should not leave the depot until it is repaired.";

            return message;
        }

        private void ShowMessage(string message)
        {
            lblMessage.Text = Server.HtmlEncode(message);
        }
    }
}
