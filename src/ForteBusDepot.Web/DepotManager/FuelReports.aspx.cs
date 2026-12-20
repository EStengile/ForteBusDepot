using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web;
using System.Web.UI.WebControls;
using ForteBusDepot.Web;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// Fuel Reports (System Administrator).
    ///
    /// OPERATIONS PASS (October 2026)
    /// ------------------------------
    /// "Fuel capturing should be done by the driver but reflect on the admin. The
    /// system should be able to monitor and verify the fuel and cost details."
    ///
    /// Before: the administrator typed every fill from a slip, so the figures were
    /// only as good as the transcription, and nothing checked them.
    ///
    /// Now:
    ///   * the DRIVER captures the fill against their trip (BusDriver/LogFuel.aspx);
    ///   * the SYSTEM checks it (FuelVerification) and verifies it, or flags it with
    ///     the reasons;
    ///   * the ADMINISTRATOR sees it here at once, and only has to decide on what
    ///     was flagged - approve, or reject with a note the driver can read.
    ///
    /// The entry form that used to be on this page is gone: an administrator typing
    /// fills would bypass the driver, the trip link and the checks. Rejected fills are
    /// kept for the record and excluded from every total and from the efficiency
    /// figures (v1.0 Part 5: km/l per bus from consecutive odometer readings).
    /// </summary>
    public partial class FuelReports : System.Web.UI.Page
    {
        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Master is global::ForteBusDepot.Web.Admin adminMaster)
                adminMaster.PageBreadcrumb = "Fuel Reports";

            if (IsPostBack) return;

            try
            {
                LoadBusFilter();
                LoadAll();
            }
            catch (SqlException ex)
            {
                // The database's own message is shown so a failure can be diagnosed
                // without a debugger (development build).
                ShowMessage("Fuel data could not be loaded. Database message: " + ex.Message, "error");
            }
        }

        private void LoadAll()
        {
            LoadStats();
            LoadFlagged();
            LoadEfficiency();
            LoadHistory();
        }

        // ------------------------------------------------------------------
        //  HEADLINE FIGURES
        // ------------------------------------------------------------------

        private void LoadStats()
        {
            DateTime monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            using (var con = new SqlConnection(ConnectionString))
            {
                con.Open();

                using (var cmd = new SqlCommand(@"
                    SELECT SUM(CASE WHEN VerificationStatus = 'Flagged' THEN 1 ELSE 0 END) AS Flagged,
                           SUM(CASE WHEN VerificationStatus = 'Verified' AND FuelDate >= @From
                                    THEN FuelCost ELSE 0 END) AS Spend,
                           SUM(CASE WHEN VerificationStatus = 'Verified' AND FuelDate >= @From
                                    THEN LitresFilled ELSE 0 END) AS Litres,
                           SUM(CASE WHEN VerificationStatus = 'Verified' AND FuelDate >= @From
                                    THEN 1 ELSE 0 END) AS Fills
                    FROM   FuelLogs", con))
                {
                    cmd.Parameters.Add("@From", SqlDbType.Date).Value = monthStart;

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int flagged = ToInt(reader["Flagged"]);
                            lblFlagged.Text = flagged.ToString(CultureInfo.CurrentCulture);
                            litFlaggedTag.Text = flagged == 0 ? "All clear" : flagged + " to decide";

                            lblSpend.Text = ToDecimal(reader["Spend"]).ToString("N2", CultureInfo.CurrentCulture);
                            lblLitres.Text = ToDecimal(reader["Litres"]).ToString("N0", CultureInfo.CurrentCulture);
                            int fills = ToInt(reader["Fills"]);
                            litLitresMeta.Text = string.Format(CultureInfo.CurrentCulture,
                                "{0} verified fill{1} in {2}", fills, fills == 1 ? "" : "s",
                                monthStart.ToString("MMMM", CultureInfo.CurrentCulture));
                        }
                    }
                }

                using (var cmd = new SqlCommand(FuelVerification.FillsCte + @"
                    SELECT SUM(KmSincePrevious) / NULLIF(SUM(CASE WHEN KmSincePrevious IS NOT NULL THEN LitresFilled END), 0)
                    FROM   fills
                    WHERE  FuelDate >= DATEADD(DAY, -90, CAST(GETDATE() AS DATE))", con))
                {
                    object value = cmd.ExecuteScalar();
                    lblKmPerLitre.Text = value == null || value == DBNull.Value
                        ? "Not enough data"
                        : Convert.ToDecimal(value).ToString("N2", CultureInfo.CurrentCulture) + " km/l";
                }
            }
        }

        // ------------------------------------------------------------------
        //  AWAITING REVIEW
        // ------------------------------------------------------------------

        private void LoadFlagged()
        {
            gvFlagged.DataSource = Query(@"
                SELECT f.FuelLogID, f.FuelDate, b.BusNumber, f.LitresFilled, f.FuelCost,
                       f.OdometerReading, f.ReceiptNumber, f.VerificationNotes,
                       ISNULL(u.FullName, 'Unknown') AS RecordedByName
                FROM   FuelLogs f
                       INNER JOIN Buses b ON b.BusID = f.BusID
                       LEFT  JOIN Users u ON u.UserID = f.RecordedBy
                WHERE  f.VerificationStatus = 'Flagged'
                ORDER BY f.FuelDate, f.FuelLogID");
            gvFlagged.DataBind();
        }

        protected void gvFlagged_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "ApproveFuel" && e.CommandName != "RejectFuel") return;

            int fuelLogId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out fuelLogId)) return;

            // The note box sits in the same row as the button that was pressed.
            var row = (e.CommandSource as System.Web.UI.Control)?.NamingContainer as GridViewRow;
            var noteBox = row == null ? null : row.FindControl("txtReviewNote") as TextBox;
            string note = noteBox == null ? string.Empty : noteBox.Text.Trim();
            if (note.Length > 255) note = note.Substring(0, 255);

            bool approve = e.CommandName == "ApproveFuel";
            if (!approve && note.Length == 0)
            {
                ShowMessage("Add a note before rejecting, so the driver can see why the fill was rejected.", "warn");
                return;
            }

            int reviewer;
            object reviewerId = int.TryParse(Convert.ToString(Session["UserID"]), out reviewer)
                ? (object)reviewer : DBNull.Value;

            try
            {
                int changed;
                using (var con = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand(@"
                    UPDATE FuelLogs
                       SET VerificationStatus = @Status,
                           ReviewedByUserID   = @Reviewer,
                           ReviewedAt         = GETDATE(),
                           ReviewNote         = @Note
                     WHERE FuelLogID = @ID
                       AND VerificationStatus = 'Flagged'", con))
                {
                    cmd.Parameters.Add("@Status", SqlDbType.VarChar, 20).Value =
                        approve ? FuelVerification.StatusVerified : FuelVerification.StatusRejected;
                    cmd.Parameters.Add("@Reviewer", SqlDbType.Int).Value = reviewerId;
                    cmd.Parameters.Add("@Note", SqlDbType.VarChar, 255).Value =
                        note.Length == 0 ? (object)DBNull.Value : note;
                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = fuelLogId;

                    con.Open();
                    changed = cmd.ExecuteNonQuery();
                }

                if (changed == 0)
                {
                    ShowMessage("That fill has already been reviewed.", "warn");
                }
                else
                {
                    AuditLog.Write((approve ? "Approved" : "Rejected") + " flagged fuel log " + fuelLogId);
                    ShowMessage(approve
                        ? "Fill approved. It now counts towards spend and efficiency."
                        : "Fill rejected. It is kept for the record but left out of every total.",
                        approve ? "success" : "warn");
                }

                LoadAll();
            }
            catch (SqlException)
            {
                ShowMessage("The decision could not be saved. Please try again.", "error");
            }
        }

        // ------------------------------------------------------------------
        //  EFFICIENCY (v1.0 Part 5)
        // ------------------------------------------------------------------

        private void LoadEfficiency()
        {
            gvEfficiency.DataSource = Query(FuelVerification.FillsCte + @"
                SELECT b.BusNumber,
                       COUNT(*)                         AS Fills,
                       SUM(fl.LitresFilled)             AS Litres,
                       SUM(fl.FuelCost)                 AS Spend,
                       ISNULL(SUM(fl.KmSincePrevious), 0) AS DistanceKm,
                       SUM(fl.KmSincePrevious)
                         / NULLIF(SUM(CASE WHEN fl.KmSincePrevious IS NOT NULL THEN fl.LitresFilled END), 0) AS KmPerLitre,
                       SUM(CASE WHEN fl.KmSincePrevious IS NOT NULL THEN fl.FuelCost END)
                         / NULLIF(SUM(fl.KmSincePrevious), 0) AS CostPerKm
                FROM   fills fl
                       INNER JOIN Buses b ON b.BusID = fl.BusID
                GROUP BY b.BusNumber
                ORDER BY KmPerLitre");
            gvEfficiency.DataBind();
        }

        // ------------------------------------------------------------------
        //  HISTORY
        // ------------------------------------------------------------------

        private void LoadBusFilter()
        {
            ddlBusFilter.Items.Clear();
            ddlBusFilter.Items.Add(new ListItem("All buses", string.Empty));

            foreach (DataRow row in Query("SELECT BusID, BusNumber FROM Buses ORDER BY BusNumber").Rows)
                ddlBusFilter.Items.Add(new ListItem(Convert.ToString(row["BusNumber"]), Convert.ToString(row["BusID"])));
        }

        protected void Filter_Changed(object sender, EventArgs e)
        {
            try { LoadHistory(); }
            catch (SqlException) { ShowMessage("The fuel history could not be loaded.", "error"); }
        }

        private void LoadHistory()
        {
            int busId;
            object busParam = int.TryParse(ddlBusFilter.SelectedValue, out busId) ? (object)busId : DBNull.Value;
            object statusParam = string.IsNullOrEmpty(ddlStatusFilter.SelectedValue)
                ? (object)DBNull.Value : ddlStatusFilter.SelectedValue;

            gvFuelLogs.DataSource = Query(@"
                SELECT TOP (200)
                       f.FuelLogID, f.FuelDate, b.BusNumber, f.LitresFilled, f.FuelCost,
                       f.OdometerReading, f.VerificationStatus, f.ReviewedAt, f.ReviewNote,
                       ISNULL(u.FullName, 'Unknown') AS RecordedByName,
                       rv.FullName AS ReviewedByName
                FROM   FuelLogs f
                       INNER JOIN Buses b  ON b.BusID   = f.BusID
                       LEFT  JOIN Users u  ON u.UserID  = f.RecordedBy
                       LEFT  JOIN Users rv ON rv.UserID = f.ReviewedByUserID
                WHERE  (@BusID IS NULL OR f.BusID = @BusID)
                  AND  (@Status IS NULL OR f.VerificationStatus = @Status)
                ORDER BY f.FuelDate DESC, f.FuelLogID DESC",
                cmd =>
                {
                    cmd.Parameters.Add("@BusID", SqlDbType.Int).Value = busParam;
                    cmd.Parameters.Add("@Status", SqlDbType.VarChar, 20).Value = statusParam;
                });
            gvFuelLogs.DataBind();
        }

        // ------------------------------------------------------------------
        //  PRESENTATION HELPERS (called from the markup)
        // ------------------------------------------------------------------

        /// <summary>A ratio cell, or a dash when there is not enough data to divide.</summary>
        protected string Ratio(object value, string format, string prefix)
        {
            if (value == null || value == DBNull.Value) return "<span class=\"muted-cell\">&mdash;</span>";
            return HttpUtility.HtmlEncode(prefix + Convert.ToDecimal(value).ToString(format, CultureInfo.CurrentCulture));
        }

        /// <summary>"by Thandi, 14 Oct - receipt does not match" under a reviewed status.</summary>
        protected string ReviewLine(object reviewer, object reviewedAt, object note)
        {
            if (reviewedAt == null || reviewedAt == DBNull.Value) return string.Empty;

            string text = "by " + (Convert.ToString(reviewer) == string.Empty ? "an administrator" : Convert.ToString(reviewer))
                        + ", " + Convert.ToDateTime(reviewedAt).ToString("dd MMM", CultureInfo.CurrentCulture);
            string n = Convert.ToString(note);
            if (!string.IsNullOrWhiteSpace(n)) text += " - " + n;

            return "<span class=\"sub-line\">" + HttpUtility.HtmlEncode(text) + "</span>";
        }

        // ------------------------------------------------------------------

        private DataTable Query(string sql, Action<SqlCommand> addParameters = null)
        {
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            using (var adapter = new SqlDataAdapter(cmd))
            {
                if (addParameters != null) addParameters(cmd);
                var table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        private static int ToInt(object value)
        {
            return value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value);
        }

        private static decimal ToDecimal(object value)
        {
            return value == null || value == DBNull.Value ? 0m : Convert.ToDecimal(value);
        }

        private void ShowMessage(string message, string type)
        {
            lblMessage.CssClass = type == "success" ? "msg-success"
                                : type == "warn" ? "msg-warn"
                                : "msg-error";
            lblMessage.Text = HttpUtility.HtmlEncode(message);
        }
    }
}
