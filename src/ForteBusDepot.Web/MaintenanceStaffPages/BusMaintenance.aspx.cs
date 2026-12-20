using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using ForteBusDepot.Web;
using ForteBusDepot.Core.Maintenance;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// Bus Maintenance - log a workshop job, or update one already logged.
    ///
    /// WHAT CHANGED IN THE SPRINT 2 PASS
    /// ---------------------------------
    /// 1. THE UPDATE PATH ACTUALLY UPDATES. The panel was headed "Create / Update"
    ///    and clicking Edit filled the form from the selected row - but Save always
    ///    ran an INSERT, so every edit created a second, near-identical job. The
    ///    selected MaintenanceID is now held in hfMaintenanceID: empty means insert,
    ///    set means update, and "Start a New Job" clears it.
    /// 2. VALIDATION (spec 1.5). Nothing was checked. Cost went to the database as
    ///    a string, and an empty date box sent "" into a DATE column, which threw.
    ///    Bus, type and maintenance date are required; cost is decimal.TryParse and
    ///    may not be negative; an empty next-service date is stored as NULL rather
    ///    than blowing up; the next service may not be before the job itself.
    /// 3. NO YELLOW SCREENS. Every handler is wrapped in try/catch reporting to
    ///    lblMessage, and the class-level SqlConnection - opened and closed by hand,
    ///    so any throw left it open for the life of the request - is gone in favour
    ///    of a `using` block per method.
    ///
    /// OPERATIONS PASS (October 2026) - LESS MANUAL LOGGING
    /// ----------------------------------------------------
    /// 4. THE TYPE IS CHOSEN, NOT TYPED. A fixed list (MaintenanceChecklist.JobTypes)
    ///    replaces the free-text box, so the reports can group jobs by type.
    /// 5. ROUTINE SERVICE IS A CHECKLIST. Choosing "Routine service" shows the
    ///    standard service tasks to tick. The ticks are stored in ChecklistResults,
    ///    the description is derived from them when left empty, and the next service
    ///    date is derived from the 90-day interval when left empty.
    /// 6. INSPECTIONS ARE NOT JOBS. Since BusConditions merged into Maintenance, an
    ///    inspection is a Maintenance row too. It belongs to Bus Condition, so this
    ///    list leaves it out. A repair opened from a failed inspection does appear
    ///    here, already filled in.
    /// </summary>
    public partial class BusMaintenance : System.Web.UI.Page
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
                LoadJobTypes();
                LoadServiceChecklist();
                LoadMaintenance();
                txtDate.Text = DateTime.Today.ToString("yyyy-MM-dd");   // spec 4.3 - today, not typed
            }
            catch (SqlException)
            {
                ShowMessage("The maintenance records could not be loaded. Please try again shortly.");
            }
        }

        // ------------------------------------------------------------------
        // LOADING
        // ------------------------------------------------------------------

        private void LoadBuses()
        {
            const string query = "SELECT BusID, BusNumber FROM Buses ORDER BY BusNumber";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                con.Open();

                ddlBus.Items.Clear();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        ddlBus.Items.Add(new System.Web.UI.WebControls.ListItem(
                            Convert.ToString(reader["BusNumber"]),
                            Convert.ToString(reader["BusID"])));
                    }
                }
            }
        }

        private void LoadJobTypes()
        {
            ddlType.Items.Clear();
            ddlType.Items.Add(new ListItem("Select type", string.Empty));
            foreach (string type in MaintenanceChecklist.JobTypes)
                ddlType.Items.Add(new ListItem(type, type));
        }

        private void LoadServiceChecklist()
        {
            cblService.Items.Clear();
            foreach (ChecklistItem item in MaintenanceChecklist.ServiceItems)
                cblService.Items.Add(new ListItem(item.Name, item.Name));
        }

        private bool IsRoutineService
        {
            get { return ddlType.SelectedValue == MaintenanceChecklist.RoutineServiceType; }
        }

        /// <summary>
        /// Type changed: show or hide the service checklist, and for a routine service
        /// derive the next service date from the interval if none has been set.
        /// </summary>
        protected void ddlType_SelectedIndexChanged(object sender, EventArgs e)
        {
            pnlServiceChecklist.Visible = IsRoutineService;

            DateTime date;
            if (IsRoutineService && string.IsNullOrWhiteSpace(txtNextService.Text) &&
                DateTime.TryParse(txtDate.Text, out date))
            {
                txtNextService.Text = date.AddDays(MaintenanceChecklist.ServiceIntervalDays)
                                          .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                ShowMessage("Next service set to " + MaintenanceChecklist.ServiceIntervalDays
                            + " days after this one. Change it if this bus is on a different interval.");
            }
        }

        private void LoadMaintenance()
        {
            // Inspections live in Maintenance since the BusConditions merge, but they
            // are recorded and reviewed on Bus Condition, not worked as jobs here.
            const string query = @"
                SELECT m.MaintenanceID, b.BusNumber, m.MaintenanceType,
                       m.MaintenanceDate, m.NextServiceDate, m.Cost, m.Status
                FROM   Maintenance m
                       INNER JOIN Buses b ON m.BusID = b.BusID
                WHERE  ISNULL(m.MaintenanceType, '') <> @Inspection
                ORDER BY m.MaintenanceDate DESC";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            using (var adapter = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.Add("@Inspection", SqlDbType.VarChar, 100).Value = MaintenanceChecklist.InspectionType;

                var table = new DataTable();
                adapter.Fill(table);

                gvMaintenance.DataSource = table;
                gvMaintenance.DataBind();

                litJobCount.Text = table.Rows.Count == 1 ? "1 job" : table.Rows.Count + " jobs";
            }
        }

        // ------------------------------------------------------------------
        // SAVE
        // ------------------------------------------------------------------

        protected void btnSave_Click(object sender, EventArgs e)
        {
            // --- validation (spec 1.5) ------------------------------------
            if (ddlBus.SelectedIndex < 0 || string.IsNullOrEmpty(ddlBus.SelectedValue))
            {
                ShowMessage("Choose the bus this job is for.");
                return;
            }

            if (string.IsNullOrWhiteSpace(ddlType.SelectedValue))
            {
                ShowMessage("Choose the type of maintenance.");
                return;
            }

            DateTime maintenanceDate;
            if (!DateTime.TryParse(txtDate.Text, out maintenanceDate))
            {
                ShowMessage("Enter a valid maintenance date.");
                return;
            }

            DateTime nextServiceDate;
            bool hasNextService = DateTime.TryParse(txtNextService.Text, out nextServiceDate);
            if (!hasNextService && !string.IsNullOrWhiteSpace(txtNextService.Text))
            {
                ShowMessage("The next service date is not a valid date. Leave it empty if it is not known yet.");
                return;
            }

            if (hasNextService && nextServiceDate < maintenanceDate)
            {
                ShowMessage("The next service cannot be earlier than the maintenance date.");
                return;
            }

            // Routine service: the checklist is the record of what was done.
            List<ChecklistResult> serviceResults = null;
            string description = txtDescription.Text.Trim();

            if (IsRoutineService)
            {
                serviceResults = cblService.Items.Cast<ListItem>()
                    .Select(i => new ChecklistResult(i.Value,
                        i.Selected ? MaintenanceChecklist.ResultPass : MaintenanceChecklist.ResultNotApplicable,
                        null))
                    .ToList();

                if (!serviceResults.Any(r => r.Result == MaintenanceChecklist.ResultPass))
                {
                    ShowMessage("Tick the service tasks that were done. A routine service needs at least one.");
                    return;
                }

                if (description.Length == 0)
                    description = MaintenanceChecklist.DescribeService(serviceResults);

                if (!hasNextService)
                {
                    nextServiceDate = maintenanceDate.AddDays(MaintenanceChecklist.ServiceIntervalDays);
                    hasNextService = true;
                }
            }

            if (description.Length > 255) description = description.Substring(0, 252) + "...";

            decimal cost = 0m;
            if (!string.IsNullOrWhiteSpace(txtCost.Text) && !TryParseAmount(txtCost.Text, out cost))
            {
                ShowMessage("Cost must be a number, for example 1250.00. It received \""
                            + txtCost.Text.Trim() + "\". Leave it empty if it is not known yet.");
                return;
            }

            if (cost < 0m)
            {
                ShowMessage("Cost cannot be negative.");
                return;
            }

            // --- write ----------------------------------------------------
            bool isUpdate = !string.IsNullOrEmpty(hfMaintenanceID.Value);

            const string insert = @"
                INSERT INTO Maintenance
                       (BusID, MaintenanceType, Description, MaintenanceDate, NextServiceDate, Cost, Status)
                VALUES (@BusID, @Type, @Desc, @Date, @Next, @Cost, @Status);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            const string update = @"
                UPDATE Maintenance
                SET    BusID = @BusID, MaintenanceType = @Type, Description = @Desc,
                       MaintenanceDate = @Date, NextServiceDate = @Next,
                       Cost = @Cost, Status = @Status
                WHERE  MaintenanceID = @ID";

            try
            {
                using (var con = new SqlConnection(ConnectionString))
                {
                    con.Open();
                    using (SqlTransaction tx = con.BeginTransaction())
                    using (var cmd = new SqlCommand(isUpdate ? update : insert, con, tx))
                    {
                        cmd.Parameters.Add("@BusID", SqlDbType.Int).Value = Convert.ToInt32(ddlBus.SelectedValue);
                        cmd.Parameters.Add("@Type", SqlDbType.VarChar, 100).Value = ddlType.SelectedValue;
                        cmd.Parameters.Add("@Desc", SqlDbType.VarChar, 255).Value =
                            description.Length == 0 ? (object)DBNull.Value : description;
                        cmd.Parameters.Add("@Date", SqlDbType.Date).Value = maintenanceDate;
                        cmd.Parameters.Add("@Next", SqlDbType.Date).Value =
                            hasNextService ? (object)nextServiceDate : DBNull.Value;
                        cmd.Parameters.Add("@Cost", SqlDbType.Decimal).Value = cost;
                        cmd.Parameters.Add("@Status", SqlDbType.VarChar, 50).Value = ddlStatus.SelectedValue;

                        int maintenanceId;
                        if (isUpdate)
                        {
                            maintenanceId = Convert.ToInt32(hfMaintenanceID.Value);
                            cmd.Parameters.Add("@ID", SqlDbType.Int).Value = maintenanceId;
                            cmd.ExecuteNonQuery();
                        }
                        else
                        {
                            maintenanceId = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        // Same transaction: a job is never saved with half a checklist. A job
                        // changed away from Routine service loses its checklist.
                        MaintenanceChecklist.SaveResults(con, tx, maintenanceId,
                            serviceResults ?? new List<ChecklistResult>());

                        tx.Commit();
                    }
                }

                ShowMessage(isUpdate
                    ? "Maintenance job updated."
                    : IsRoutineService
                        ? "Routine service logged. Next service due "
                          + nextServiceDate.ToString("dd MMM yyyy", CultureInfo.CurrentCulture) + "."
                        : "Maintenance job logged.");

                ClearForm();
                LoadMaintenance();
            }
            catch (SqlException)
            {
                ShowMessage("The job could not be saved. Please check the details and try again.");
            }
        }

        /// <summary>
        /// Parses an amount whichever decimal separator was used.
        ///
        /// Same defect as the one found on Manage Routes: parsing with
        /// CultureInfo.CurrentCulture alone rejects "1250.50" on a machine whose
        /// regional settings use a comma as the decimal separator, and rejects
        /// "1250,50" on one that uses a dot. A technician should not have to know
        /// which the server is set to, so both are accepted.
        /// </summary>
        private static bool TryParseAmount(string text, out decimal value)
        {
            value = 0m;
            if (string.IsNullOrWhiteSpace(text)) return false;

            text = text.Trim().Replace(" ", string.Empty).Replace("\u00A0", string.Empty)
                       .Replace("R", string.Empty).Replace("r", string.Empty);

            if (decimal.TryParse(text, NumberStyles.Any, CultureInfo.CurrentCulture, out value))
                return true;

            if (decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out value))
                return true;

            if (text.IndexOf(',') >= 0 && text.IndexOf('.') < 0)
                return decimal.TryParse(text.Replace(',', '.'), NumberStyles.Any,
                                        CultureInfo.InvariantCulture, out value);

            return false;
        }

        // ------------------------------------------------------------------
        // EDIT / CLEAR
        // ------------------------------------------------------------------

        protected void gvMaintenance_SelectedIndexChanged(object sender, EventArgs e)
        {
            const string query = @"
                SELECT BusID, MaintenanceType, Description, MaintenanceDate,
                       NextServiceDate, Cost, Status
                FROM   Maintenance
                WHERE  MaintenanceID = @ID";

            int id = Convert.ToInt32(gvMaintenance.SelectedDataKey.Value);

            try
            {
                using (var con = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                    con.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read())
                        {
                            ShowMessage("That job no longer exists. It may have been removed.");
                            return;
                        }

                        hfMaintenanceID.Value = id.ToString(CultureInfo.InvariantCulture);

                        ddlBus.SelectedValue    = Convert.ToString(reader["BusID"]);
                        SelectType(Convert.ToString(reader["MaintenanceType"]));
                        txtDescription.Text     = Convert.ToString(reader["Description"]);
                        txtDate.Text            = DateInput(reader["MaintenanceDate"]);
                        txtNextService.Text     = DateInput(reader["NextServiceDate"]);
                        txtCost.Text            = reader["Cost"] == DBNull.Value
                                                  ? string.Empty
                                                  : Convert.ToDecimal(reader["Cost"]).ToString("0.00", CultureInfo.CurrentCulture);
                        SelectIfPresent(ddlStatus, Convert.ToString(reader["Status"]));
                    }
                }

                // Re-tick the service checklist from what was stored.
                pnlServiceChecklist.Visible = IsRoutineService;
                LoadServiceChecklist();
                if (IsRoutineService)
                {
                    var done = new HashSet<string>(
                        MaintenanceChecklist.LoadResults(ConnectionString, id)
                            .Where(r => r.Result == MaintenanceChecklist.ResultPass)
                            .Select(r => r.ItemName),
                        StringComparer.OrdinalIgnoreCase);

                    foreach (ListItem item in cblService.Items)
                        item.Selected = done.Contains(item.Value);
                }

                litFormTitle.Text = "Update Maintenance Job";
                litFormNote.Text  = "You are editing an existing job. Save to update it, or choose "
                                  + "\"Start a New Job\" to log a different one.";
                btnSave.Text      = "Update Maintenance";
            }
            catch (SqlException)
            {
                ShowMessage("That job could not be opened. Please try again shortly.");
            }
        }

        protected void btnClear_Click(object sender, EventArgs e)
        {
            ClearForm();
            gvMaintenance.SelectedIndex = -1;
            ShowMessage(string.Empty);
        }

        // ------------------------------------------------------------------

        private void ClearForm()
        {
            hfMaintenanceID.Value = string.Empty;
            ddlType.SelectedIndex = 0;
            pnlServiceChecklist.Visible = false;
            LoadServiceChecklist();
            txtDescription.Text = string.Empty;
            txtCost.Text = string.Empty;
            txtNextService.Text = string.Empty;
            txtDate.Text = DateTime.Today.ToString("yyyy-MM-dd");
            ddlStatus.SelectedIndex = 0;
            if (ddlBus.Items.Count > 0) ddlBus.SelectedIndex = 0;

            litFormTitle.Text = "Log a Maintenance Job";
            litFormNote.Text  = "Fill this in when a bus goes into the workshop. Choose a job from "
                              + "the list on the right to update it instead.";
            btnSave.Text      = "Save Maintenance";
        }

        /// <summary>
        /// Selects a job type, adding it to the list first if it is not one of the
        /// standard types - jobs logged before the list existed keep their typed type.
        /// </summary>
        private void SelectType(string type)
        {
            if (string.IsNullOrWhiteSpace(type)) { ddlType.SelectedIndex = 0; return; }

            ListItem item = ddlType.Items.FindByValue(type);
            if (item == null)
            {
                item = new ListItem(type, type);
                ddlType.Items.Add(item);
            }

            ddlType.ClearSelection();
            item.Selected = true;
        }

        private void ShowMessage(string message)
        {
            lblMessage.Text = message;
        }

        /// <summary>Formats a date for an &lt;input type="date"&gt;, blank when NULL.</summary>
        private static string DateInput(object value)
        {
            if (value == null || value == DBNull.Value) return string.Empty;
            return Convert.ToDateTime(value).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Assigning SelectedValue directly throws when the stored value is not in
        /// the list - which happens as soon as a status is renamed.
        /// </summary>
        private static void SelectIfPresent(System.Web.UI.WebControls.ListControl list, string value)
        {
            var item = list.Items.FindByValue(value);
            list.ClearSelection();
            if (item != null) item.Selected = true;
            else if (list.Items.Count > 0) list.Items[0].Selected = true;
        }
    }
}
