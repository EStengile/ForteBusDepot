using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.UI.WebControls;
using ForteBusDepot.Web;
using ForteBusDepot.Core.Maintenance;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// Generate Reports - the System Administrator's reporting hub.
    ///
    /// OPERATIONS PASS (October 2026) - "IMPROVE REPORTING"
    /// ----------------------------------------------------
    /// The old page ran SELECT * style queries into an auto-generated grid, ignored the
    /// two date boxes it asked for, and showed "0" in three of its four figures for most
    /// reports (v1.0 Part 5: "computed figures replace the literal 0 labels"). Rebuilt:
    ///
    ///   * Period presets - Today / This week / This month / Last 30 / Last 90 days -
    ///     with a custom range behind a disclosure (Addendum A section A1). Every query
    ///     is filtered by the period it says it is for.
    ///   * Four headline figures per report, each computed, each with a caption.
    ///   * Two charts per report (Chart.js, hosted locally - Addendum A section A7).
    ///   * A readable table: named columns, formatted numbers and dates, right-aligned
    ///     figures, exportable to CSV and printable.
    ///   * Seven reports, including three the new data makes possible: punctuality from
    ///     Schedules.StartedAt, fuel efficiency (km/l) from verified fills, and the most
    ///     failed inspection checks from ChecklistResults.
    ///
    /// NOVEMBER 2026 - an eighth report, Operating profit: ticket sales income less fuel
    /// and maintenance expenses (driver salaries excluded), by bus and per day.
    ///
    /// Prerequisite: 04_Sprint3_OperationsPass.sql.
    /// </summary>
    public partial class GenerateReports : System.Web.UI.Page
    {
        /// <summary>A trip started within this many minutes of departure counts as on time.</summary>
        private const int OnTimeGraceMinutes = 10;

        /// <summary>Longest custom range accepted, so a report cannot be asked for a decade.</summary>
        private const int MaxRangeDays = 366;

        private static CultureInfo Display { get { return CultureInfo.CurrentCulture; } }

        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        /// <summary>Columns of the table being bound that hold figures (right-aligned).</summary>
        private HashSet<int> _numericColumns = new HashSet<int>();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Master is global::ForteBusDepot.Web.Admin adminMaster)
                adminMaster.PageBreadcrumb = "Reports";

            litChartScript.Text = "<script src=\"" + ResolveUrl("~/Scripts/chartjs/chart.umd.min.js") + "\"></script>";

            if (IsPostBack) return;

            // Other pages link straight to a report, e.g. ?report=FUEL.
            string requested = (Request.QueryString["report"] ?? string.Empty).Trim().ToUpperInvariant();
            if (ddlReportType.Items.FindByValue(requested) != null)
                ddlReportType.SelectedValue = requested;

            txtFromDate.Text = DateTime.Today.AddDays(-29).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            txtToDate.Text = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            Run();
        }

        protected void Filter_Changed(object sender, EventArgs e)
        {
            pnlCustom.Visible = ddlPeriod.SelectedValue == "CUSTOM";
            Run();
        }

        // ==================================================================
        //  RUN AND RENDER
        // ==================================================================

        private void Run()
        {
            lblMessage.Visible = false;

            DateTime from, to;
            string problem;
            if (!TryGetPeriod(out from, out to, out problem))
            {
                ShowError(problem);
                return;
            }

            try
            {
                ReportResult report = Build(ddlReportType.SelectedValue, from, to);
                Render(report, from, to);
            }
            catch (SqlException)
            {
                ShowError("The report could not be produced. Check the database connection and that "
                        + "04_Sprint3_OperationsPass.sql has been run.");
            }
        }

        private ReportResult Build(string type, DateTime from, DateTime to)
        {
            switch (type)
            {
                case "DRIVER": return DriverReport(from, to);
                case "ROUTE": return RouteReport(from, to);
                case "SCHEDULE": return ScheduleReport(from, to);
                case "MAINTENANCE": return MaintenanceReport(from, to);
                case "FUEL": return FuelReport(from, to);
                case "PROFIT": return ProfitReport(from, to);
                case "CONDITION": return ConditionReport(from, to);
                default: return FleetReport(from, to);
            }
        }

        private void Render(ReportResult report, DateTime from, DateTime to)
        {
            litReportTitle.Text = Encode(report.Title);
            litPeriod.Text = Encode(DescribePeriod(from, to));
            litBlurb.Text = Encode(report.Blurb);

            SetKpi(litKpi1Label, lblKpi1, litKpi1Meta, report.Kpis[0]);
            SetKpi(litKpi2Label, lblKpi2, litKpi2Meta, report.Kpis[1]);
            SetKpi(litKpi3Label, lblKpi3, litKpi3Meta, report.Kpis[2]);
            SetKpi(litKpi4Label, lblKpi4, litKpi4Meta, report.Kpis[3]);

            litMainChartTitle.Text = Encode(report.Main.Title);
            litSideChartTitle.Text = Encode(report.Side.Title);

            var charts = new Dictionary<string, object>
            {
                { "main", report.Main.ToJson() },
                { "side", report.Side.ToJson() }
            };
            // JSON inside a <script> element: "</" would close the element early.
            litChartJson.Text = new JavaScriptSerializer().Serialize(charts).Replace("</", "<\\/");

            litTableTitle.Text = Encode(report.TableTitle);
            litTableNote.Text = Encode(report.TableNote);
            litRowCount.Text = report.Table.Rows.Count == 1 ? "1 row" : report.Table.Rows.Count + " rows";

            gvReport.DataSource = ToDisplayTable(report.Table);
            gvReport.DataBind();
        }

        private static void SetKpi(Literal label, Label value, Literal meta, Kpi kpi)
        {
            label.Text = Encode(kpi.Label);
            value.Text = Encode(kpi.Value);
            value.CssClass = kpi.IsText ? "dash-stat-value dash-stat-value--text" : "dash-stat-value";
            meta.Text = Encode(kpi.Meta);
        }

        protected void gvReport_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            foreach (int index in _numericColumns)
                if (index < e.Row.Cells.Count)
                    e.Row.Cells[index].CssClass = "num";
        }

        // ==================================================================
        //  PERIOD
        // ==================================================================

        private bool TryGetPeriod(out DateTime from, out DateTime to, out string problem)
        {
            DateTime today = DateTime.Today;
            to = today;
            from = today;
            problem = null;

            switch (ddlPeriod.SelectedValue)
            {
                case "TODAY":
                    return true;

                case "WEEK":
                    int sinceMonday = ((int)today.DayOfWeek + 6) % 7;
                    from = today.AddDays(-sinceMonday);
                    return true;

                case "MONTH":
                    from = new DateTime(today.Year, today.Month, 1);
                    return true;

                case "LAST90":
                    from = today.AddDays(-89);
                    return true;

                case "CUSTOM":
                    if (!DateTime.TryParse(txtFromDate.Text, Display, DateTimeStyles.None, out from) ||
                        !DateTime.TryParse(txtToDate.Text, Display, DateTimeStyles.None, out to))
                    {
                        problem = "Enter both dates of the custom range.";
                        return false;
                    }
                    from = from.Date;
                    to = to.Date;
                    if (to < from)
                    {
                        problem = "The end of the range cannot be before the start.";
                        return false;
                    }
                    if ((to - from).Days > MaxRangeDays)
                    {
                        problem = "A report can cover at most one year. Choose a shorter range.";
                        return false;
                    }
                    return true;

                default:   // LAST30
                    from = today.AddDays(-29);
                    return true;
            }
        }

        private static string DescribePeriod(DateTime from, DateTime to)
        {
            if (from == to) return from.ToString("dddd dd MMMM yyyy", Display);
            return from.ToString(from.Year == to.Year ? "dd MMM" : "dd MMM yyyy", Display)
                 + " to " + to.ToString("dd MMM yyyy", Display)
                 + " (" + ((to - from).Days + 1) + " days)";
        }

        // ==================================================================
        //  REPORTS
        // ==================================================================

        // ---------------------------------------------------------- FLEET
        private ReportResult FleetReport(DateTime from, DateTime to)
        {
            DataTable t = Query(@"
                SELECT b.BusNumber                     AS [Bus],
                       ISNULL(b.Model, '')             AS [Model],
                       ISNULL(b.Status, 'Active')      AS [Status],
                       COUNT(s.ScheduleID)             AS [Trips],
                       SUM(CASE WHEN s.Status = 'Completed' THEN 1 ELSE 0 END) AS [Completed],
                       SUM(CASE WHEN s.Status = 'Cancelled' THEN 1 ELSE 0 END) AS [Cancelled],
                       CAST(ISNULL(SUM(CASE WHEN s.Status = 'Completed' THEN r.DistanceKM END), 0) AS DECIMAL(12,0)) AS [Km driven]
                FROM   Buses b
                       LEFT JOIN Schedules s ON s.BusID = b.BusID AND s.DepartureDate BETWEEN @From AND @To
                       LEFT JOIN Routes    r ON r.RouteID = s.RouteID
                WHERE  ISNULL(b.Status, 'Active') <> 'Retired'
                GROUP BY b.BusNumber, b.Model, b.Status
                ORDER BY [Trips] DESC, [Bus]", from, to);

            int buses = t.Rows.Count;
            int active = t.AsEnumerable().Count(r => Str(r["Status"]) == "Active");
            int trips = Sum(t, "Trips"), completed = Sum(t, "Completed"), cancelled = Sum(t, "Cancelled");
            decimal km = SumDec(t, "Km driven");
            DataRow busiest = t.AsEnumerable().FirstOrDefault(r => Int(r["Trips"]) > 0);

            var report = new ReportResult
            {
                Title = "Fleet utilisation",
                Blurb = "How hard each bus is working: trips assigned, completed and cancelled, and the distance covered on completed trips.",
                TableTitle = "Buses in service",
                TableNote = "Km driven is the route distance of each completed trip.",
                Table = t
            };

            report.Kpis[0] = new Kpi("Buses in service", N(buses), string.Format(Display, "{0} active, {1} otherwise", active, buses - active));
            report.Kpis[1] = new Kpi("Trips", N(trips), string.Format(Display, "{0} completed, {1} cancelled", completed, cancelled));
            report.Kpis[2] = new Kpi("Km driven", N(km) + " km", "On completed trips");
            report.Kpis[3] = busiest == null
                ? new Kpi("Busiest bus", "-", "No trips in this period", true)
                : new Kpi("Busiest bus", Str(busiest["Bus"]), N(Int(busiest["Trips"])) + " trips", true);

            report.Main = new ChartSpec("Trips per bus", "bar") { Stacked = true, ValueLabel = "Trips" };
            report.Main.Labels = t.AsEnumerable().Select(r => Str(r["Bus"])).ToList();
            report.Main.Add("Completed", t.AsEnumerable().Select(r => (decimal)Int(r["Completed"])), "#2EB87A");
            report.Main.Add("Not yet completed", t.AsEnumerable().Select(r => (decimal)(Int(r["Trips"]) - Int(r["Completed"]) - Int(r["Cancelled"]))), "#E8A020");
            report.Main.Add("Cancelled", t.AsEnumerable().Select(r => (decimal)Int(r["Cancelled"])), "#E74C3C");

            var byStatus = t.AsEnumerable().GroupBy(r => Str(r["Status"])).OrderByDescending(g => g.Count()).ToList();
            report.Side = new ChartSpec("Fleet by status", "doughnut");
            report.Side.Labels = byStatus.Select(g => g.Key).ToList();
            report.Side.Add("Buses", byStatus.Select(g => (decimal)g.Count()));

            return report;
        }

        // ---------------------------------------------------------- DRIVER
        private ReportResult DriverReport(DateTime from, DateTime to)
        {
            DataTable t = Query(@"
                SELECT u.FullName AS [Driver],
                       COUNT(s.ScheduleID) AS [Trips],
                       SUM(CASE WHEN s.Status = 'Completed' THEN 1 ELSE 0 END) AS [Completed],
                       SUM(CASE WHEN s.Status = 'Cancelled' THEN 1 ELSE 0 END) AS [Cancelled],
                       SUM(CASE WHEN s.StartedAt IS NOT NULL
                                 AND s.StartedAt <= DATEADD(MINUTE, @Grace, CAST(s.DepartureDate AS DATETIME) + CAST(s.DepartureTime AS DATETIME))
                                THEN 1 ELSE 0 END) AS [Started on time],
                       SUM(CASE WHEN s.StartedAt IS NOT NULL
                                 AND s.StartedAt >  DATEADD(MINUTE, @Grace, CAST(s.DepartureDate AS DATETIME) + CAST(s.DepartureTime AS DATETIME))
                                THEN 1 ELSE 0 END) AS [Started late],
                       (SELECT COUNT(*) FROM DriverReports dr
                         WHERE dr.DriverID = d.DriverID
                           AND CAST(dr.ReportDate AS DATE) BETWEEN @From AND @To) AS [Issues reported],
                       (SELECT COUNT(*) FROM FuelLogs f
                         WHERE f.RecordedBy = d.UserID AND f.FuelDate BETWEEN @From AND @To) AS [Fuel fills],
                       (SELECT COUNT(*) FROM FuelLogs f
                         WHERE f.RecordedBy = d.UserID AND f.FuelDate BETWEEN @From AND @To
                           AND f.VerificationStatus = 'Rejected') AS [Fills rejected]
                FROM   Drivers d
                       INNER JOIN Users u ON u.UserID = d.UserID
                       LEFT  JOIN Schedules s ON s.DriverID = d.DriverID AND s.DepartureDate BETWEEN @From AND @To
                WHERE  ISNULL(d.Status, 'Available') <> 'Retired'
                GROUP BY d.DriverID, d.UserID, u.FullName
                ORDER BY [Trips] DESC, [Driver]", from, to,
                cmd => cmd.Parameters.Add("@Grace", SqlDbType.Int).Value = OnTimeGraceMinutes);

            AddPercent(t, "Completion %", "Completed", "Trips", excludeColumn: "Cancelled");
            AddPercent(t, "On time %", "Started on time", r => Int(r["Started on time"]) + Int(r["Started late"]));

            int drivers = t.Rows.Count;
            int onDuty = t.AsEnumerable().Count(r => Int(r["Trips"]) > 0);
            int trips = Sum(t, "Trips"), completed = Sum(t, "Completed"), cancelled = Sum(t, "Cancelled");
            int onTime = Sum(t, "Started on time"), late = Sum(t, "Started late");
            int issues = Sum(t, "Issues reported");

            var report = new ReportResult
            {
                Title = "Driver performance",
                Blurb = "Trips each driver completed, and whether they started on time - recorded when the driver presses Start trip, "
                      + "which cannot happen before the departure time.",
                TableTitle = "Drivers",
                TableNote = string.Format(Display,
                    "On time means started within {0} minutes of departure. Completion % leaves cancelled trips out.", OnTimeGraceMinutes),
                Table = t
            };

            report.Kpis[0] = new Kpi("Drivers on duty", N(onDuty), "of " + N(drivers) + " drivers had a trip");
            report.Kpis[1] = new Kpi("Completion rate", Pct(completed, trips - cancelled), N(completed) + " of " + N(trips - cancelled) + " trips that ran");
            report.Kpis[2] = new Kpi("On-time starts", Pct(onTime, onTime + late), N(onTime + late) + " trips with a recorded start");
            report.Kpis[3] = new Kpi("Issues reported", N(issues), "By drivers in this period");

            var withTrips = t.AsEnumerable().Where(r => Int(r["Trips"]) > 0).ToList();
            report.Main = new ChartSpec("Trips per driver", "bar") { ValueLabel = "Trips" };
            report.Main.Labels = withTrips.Select(r => Str(r["Driver"])).ToList();
            report.Main.Add("Completed", withTrips.Select(r => (decimal)Int(r["Completed"])), "#2EB87A");
            report.Main.Add("Cancelled", withTrips.Select(r => (decimal)Int(r["Cancelled"])), "#E74C3C");

            int notRecorded = Math.Max(0, completed - onTime - late);
            report.Side = new ChartSpec("Start punctuality", "doughnut");
            report.Side.Labels = new List<string> { "On time", "Late", "Completed, no start time" };
            report.Side.Add("Trips", new decimal[] { onTime, late, notRecorded });

            return report;
        }

        // ---------------------------------------------------------- ROUTE
        private ReportResult RouteReport(DateTime from, DateTime to)
        {
            DataTable t = Query(@"
                SELECT r.RouteName AS [Route],
                       COUNT(s.ScheduleID) AS [Trips],
                       SUM(CASE WHEN s.Status = 'Completed' THEN 1 ELSE 0 END) AS [Completed],
                       SUM(CASE WHEN s.Status = 'Cancelled' THEN 1 ELSE 0 END) AS [Cancelled],
                       (SELECT COUNT(*)
                          FROM Tickets tk INNER JOIN Schedules s2 ON s2.ScheduleID = tk.ScheduleID
                         WHERE s2.RouteID = r.RouteID AND s2.DepartureDate BETWEEN @From AND @To
                           AND ISNULL(tk.PaymentStatus, 'Paid') = 'Paid') AS [Tickets sold],
                       (SELECT CAST(ISNULL(SUM(tk.TicketPrice), 0) AS DECIMAL(12,2))
                          FROM Tickets tk INNER JOIN Schedules s2 ON s2.ScheduleID = tk.ScheduleID
                         WHERE s2.RouteID = r.RouteID AND s2.DepartureDate BETWEEN @From AND @To
                           AND ISNULL(tk.PaymentStatus, 'Paid') = 'Paid') AS [Revenue (R)]
                FROM   Routes r
                       LEFT JOIN Schedules s ON s.RouteID = r.RouteID AND s.DepartureDate BETWEEN @From AND @To
                WHERE  ISNULL(r.IsActive, 1) = 1
                GROUP BY r.RouteID, r.RouteName
                ORDER BY [Revenue (R)] DESC, [Trips] DESC", from, to);

            AddPercent(t, "Completion %", "Completed", "Trips", excludeColumn: "Cancelled");
            AddRatio(t, "Passengers per trip", "Tickets sold", "Trips");

            int trips = Sum(t, "Trips"), tickets = Sum(t, "Tickets sold");
            decimal revenue = SumDec(t, "Revenue (R)");
            int routesUsed = t.AsEnumerable().Count(r => Int(r["Trips"]) > 0);

            var report = new ReportResult
            {
                Title = "Route activity and revenue",
                Blurb = "Which routes carry the passengers and earn the revenue. Only paid tickets are counted, matching the Sales Report.",
                TableTitle = "Active routes",
                TableNote = "Tickets and revenue are counted on the trip's departure date.",
                Table = t
            };

            report.Kpis[0] = new Kpi("Routes in use", N(routesUsed), "of " + N(t.Rows.Count) + " active routes");
            report.Kpis[1] = new Kpi("Trips", N(trips), "On all active routes");
            report.Kpis[2] = new Kpi("Tickets sold", N(tickets), trips == 0 ? "-" : (tickets / (decimal)trips).ToString("N1", Display) + " per trip");
            report.Kpis[3] = new Kpi("Revenue", "R " + revenue.ToString("N2", Display), "Paid tickets only");

            report.Main = new ChartSpec("Revenue by route", "bar") { Prefix = "R ", Horizontal = true };
            report.Main.Labels = t.AsEnumerable().Select(r => Str(r["Route"])).ToList();
            report.Main.Add("Revenue", t.AsEnumerable().Select(r => Dec(r["Revenue (R)"])), "#E8A020");

            var sold = t.AsEnumerable().Where(r => Int(r["Tickets sold"]) > 0).ToList();
            report.Side = new ChartSpec("Share of tickets", "doughnut");
            report.Side.Labels = sold.Select(r => Str(r["Route"])).ToList();
            report.Side.Add("Tickets", sold.Select(r => (decimal)Int(r["Tickets sold"])));

            return report;
        }

        // ---------------------------------------------------------- SCHEDULE
        private ReportResult ScheduleReport(DateTime from, DateTime to)
        {
            DataTable t = Query(@"
                SELECT s.DepartureDate AS [Date],
                       COUNT(*) AS [Trips],
                       SUM(CASE WHEN ISNULL(s.Status,'Scheduled') = 'Completed'  THEN 1 ELSE 0 END) AS [Completed],
                       SUM(CASE WHEN ISNULL(s.Status,'Scheduled') = 'InProgress' THEN 1 ELSE 0 END) AS [On the road],
                       SUM(CASE WHEN ISNULL(s.Status,'Scheduled') = 'Scheduled'  THEN 1 ELSE 0 END) AS [Scheduled],
                       SUM(CASE WHEN ISNULL(s.Status,'Scheduled') = 'Cancelled'  THEN 1 ELSE 0 END) AS [Cancelled],
                       SUM(CASE WHEN ISNULL(s.Status,'Scheduled') <> 'Cancelled'
                                 AND ( (s.StartedAt IS NOT NULL AND s.StartedAt >
                                         DATEADD(MINUTE, @Grace, CAST(s.DepartureDate AS DATETIME) + CAST(s.DepartureTime AS DATETIME)))
                                    OR (s.StartedAt IS NULL AND ISNULL(s.Status,'Scheduled') = 'Scheduled' AND
                                         DATEADD(MINUTE, @Grace, CAST(s.DepartureDate AS DATETIME) + CAST(s.DepartureTime AS DATETIME)) < GETDATE()) )
                                THEN 1 ELSE 0 END) AS [Late or not started]
                FROM   Schedules s
                WHERE  s.DepartureDate BETWEEN @From AND @To
                GROUP BY s.DepartureDate
                ORDER BY s.DepartureDate", from, to,
                cmd => cmd.Parameters.Add("@Grace", SqlDbType.Int).Value = OnTimeGraceMinutes);

            int trips = Sum(t, "Trips"), completed = Sum(t, "Completed"), cancelled = Sum(t, "Cancelled");
            int onRoad = Sum(t, "On the road"), scheduled = Sum(t, "Scheduled"), late = Sum(t, "Late or not started");

            var report = new ReportResult
            {
                Title = "Schedule summary",
                Blurb = "Every trip in the period by day and by where it got to - completed, on the road, still scheduled or cancelled.",
                TableTitle = "Trips by day",
                TableNote = string.Format(Display,
                    "Late or not started: started more than {0} minutes after departure, or still not started that long after it.", OnTimeGraceMinutes),
                Table = t
            };

            report.Kpis[0] = new Kpi("Trips", N(trips), N(t.Rows.Count) + " days with trips");
            report.Kpis[1] = new Kpi("Completed", N(completed), Pct(completed, trips - cancelled) + " of trips that ran");
            report.Kpis[2] = new Kpi("Cancelled", N(cancelled), Pct(cancelled, trips) + " of all trips");
            report.Kpis[3] = new Kpi("Late or not started", N(late), "Needs a word with the driver");

            report.Main = new ChartSpec("Trips per day", "bar") { Stacked = true, ValueLabel = "Trips" };
            report.Main.Labels = t.AsEnumerable().Select(r => Convert.ToDateTime(r["Date"]).ToString("dd MMM", Display)).ToList();
            report.Main.Add("Completed", t.AsEnumerable().Select(r => (decimal)Int(r["Completed"])), "#2EB87A");
            report.Main.Add("On the road", t.AsEnumerable().Select(r => (decimal)Int(r["On the road"])), "#1EC8BC");
            report.Main.Add("Scheduled", t.AsEnumerable().Select(r => (decimal)Int(r["Scheduled"])), "#5B8DEF");
            report.Main.Add("Cancelled", t.AsEnumerable().Select(r => (decimal)Int(r["Cancelled"])), "#E74C3C");

            report.Side = new ChartSpec("Where the trips got to", "doughnut");
            report.Side.Labels = new List<string> { "Completed", "On the road", "Scheduled", "Cancelled" };
            report.Side.Add("Trips", new decimal[] { completed, onRoad, scheduled, cancelled });

            return report;
        }

        // ---------------------------------------------------------- MAINTENANCE
        private ReportResult MaintenanceReport(DateTime from, DateTime to)
        {
            DataTable t = Query(@"
                SELECT m.MaintenanceDate              AS [Date],
                       b.BusNumber                    AS [Bus],
                       ISNULL(m.MaintenanceType, '')  AS [Type],
                       ISNULL(m.Status, 'Pending')    AS [Status],
                       CAST(ISNULL(m.Cost, 0) AS DECIMAL(12,2)) AS [Cost (R)],
                       m.NextServiceDate              AS [Next service],
                       CASE WHEN cur.MaintenanceID IS NOT NULL
                             AND m.NextServiceDate < CAST(GETDATE() AS DATE)
                            THEN DATEDIFF(DAY, m.NextServiceDate, CAST(GETDATE() AS DATE)) END AS [Days overdue]
                FROM   Maintenance m
                       INNER JOIN Buses b ON b.BusID = m.BusID
                       LEFT JOIN (" + MaintenanceView.CurrentServiceSql + @") cur
                              ON cur.MaintenanceID = m.MaintenanceID
                WHERE  ISNULL(m.MaintenanceType, '') <> @Inspection
                  AND  m.MaintenanceDate BETWEEN @From AND @To
                ORDER BY m.MaintenanceDate DESC, m.MaintenanceID DESC", from, to);

            int overdueNow = Convert.ToInt32(Scalar(MaintenanceView.OverdueCountSql));

            int jobs = t.Rows.Count;
            int open = t.AsEnumerable().Count(r => Str(r["Status"]) != "Completed");
            decimal cost = SumDec(t, "Cost (R)");

            var report = new ReportResult
            {
                Title = "Maintenance and cost",
                Blurb = "Workshop jobs logged in the period and what they cost. Inspections are reported under Fleet condition.",
                TableTitle = "Jobs",
                TableNote = "Days overdue is shown for any job still open after its next-service date.",
                Table = t
            };

            report.Kpis[0] = new Kpi("Jobs logged", N(jobs), N(t.AsEnumerable().Select(r => Str(r["Bus"])).Distinct().Count()) + " buses");
            report.Kpis[1] = new Kpi("Maintenance cost", "R " + cost.ToString("N2", Display), jobs == 0 ? "-" : "R " + (cost / jobs).ToString("N0", Display) + " per job");
            report.Kpis[2] = new Kpi("Still open", N(open), "Pending or in progress");
            report.Kpis[3] = new Kpi("Services overdue now", N(overdueNow), "Across the fleet, any period");

            var byBus = t.AsEnumerable().GroupBy(r => Str(r["Bus"]))
                         .Select(g => new { Bus = g.Key, Cost = g.Sum(r => Dec(r["Cost (R)"])) })
                         .OrderByDescending(x => x.Cost).ToList();
            report.Main = new ChartSpec("Cost by bus", "bar") { Prefix = "R " };
            report.Main.Labels = byBus.Select(x => x.Bus).ToList();
            report.Main.Add("Cost", byBus.Select(x => x.Cost), "#E8A020");

            var byType = t.AsEnumerable().GroupBy(r => Str(r["Type"]) == string.Empty ? "Other" : Str(r["Type"]))
                          .OrderByDescending(g => g.Count()).ToList();
            report.Side = new ChartSpec("Jobs by type", "doughnut");
            report.Side.Labels = byType.Select(g => g.Key).ToList();
            report.Side.Add("Jobs", byType.Select(g => (decimal)g.Count()));

            return report;
        }

        // ---------------------------------------------------------- FUEL
        private ReportResult FuelReport(DateTime from, DateTime to)
        {
            DataTable t = Query(FuelVerification.FillsCte + @"
                SELECT b.BusNumber AS [Bus],
                       COUNT(f.FuelLogID) AS [Fills],
                       CAST(SUM(f.LitresFilled) AS DECIMAL(12,2)) AS [Litres],
                       CAST(SUM(f.FuelCost) AS DECIMAL(12,2)) AS [Spend (R)],
                       CAST(SUM(f.FuelCost) / NULLIF(SUM(f.LitresFilled), 0) AS DECIMAL(12,2)) AS [Per litre (R)],
                       CAST(SUM(fl.KmSincePrevious) AS DECIMAL(12,0)) AS [Distance (km)],
                       CAST(SUM(fl.KmSincePrevious)
                            / NULLIF(SUM(CASE WHEN fl.KmSincePrevious IS NOT NULL THEN f.LitresFilled END), 0) AS DECIMAL(12,2)) AS [km per litre],
                       CAST(SUM(CASE WHEN fl.KmSincePrevious IS NOT NULL THEN f.FuelCost END)
                            / NULLIF(SUM(fl.KmSincePrevious), 0) AS DECIMAL(12,2)) AS [Cost per km (R)]
                FROM   FuelLogs f
                       INNER JOIN Buses b ON b.BusID = f.BusID
                       LEFT  JOIN fills fl ON fl.FuelLogID = f.FuelLogID
                WHERE  f.VerificationStatus = 'Verified'
                  AND  f.FuelDate BETWEEN @From AND @To
                GROUP BY b.BusID, b.BusNumber
                ORDER BY [Spend (R)] DESC", from, to);

            DataTable daily = Query(@"
                SELECT FuelDate, SUM(FuelCost) AS Spend
                FROM   FuelLogs
                WHERE  VerificationStatus = 'Verified' AND FuelDate BETWEEN @From AND @To
                GROUP BY FuelDate", from, to);

            int flagged = Convert.ToInt32(Scalar(@"
                SELECT COUNT(*) FROM FuelLogs
                WHERE VerificationStatus = 'Flagged' AND FuelDate BETWEEN @From AND @To", from, to));

            decimal spend = SumDec(t, "Spend (R)"), litres = SumDec(t, "Litres");
            decimal distance = SumDec(t, "Distance (km)");
            decimal efficiencyLitres = t.AsEnumerable()
                .Where(r => r["km per litre"] != DBNull.Value && Dec(r["km per litre"]) > 0)
                .Sum(r => Dec(r["Distance (km)"]) / Dec(r["km per litre"]));

            var report = new ReportResult
            {
                Title = "Fuel use and efficiency",
                Blurb = "Verified fills only - drivers capture each fill and the system checks it, so these figures need no re-keying. "
                      + "Flagged fills join the totals once approved; rejected fills never do.",
                TableTitle = "Fuel by bus",
                TableNote = "km per litre pairs consecutive odometer readings; a bus's first fill has no earlier reading to pair with.",
                Table = t
            };

            report.Kpis[0] = new Kpi("Fuel spend", "R " + spend.ToString("N2", Display),
                flagged == 0 ? "No fills awaiting review" : N(flagged) + " flagged fill" + (flagged == 1 ? "" : "s") + " awaiting review");
            report.Kpis[1] = new Kpi("Litres", N(litres), N(Sum(t, "Fills")) + " verified fills");
            report.Kpis[2] = new Kpi("Average price", litres == 0 ? "-" : "R " + (spend / litres).ToString("N2", Display), "Per litre");
            report.Kpis[3] = new Kpi("Fleet efficiency", efficiencyLitres == 0 ? "-" : (distance / efficiencyLitres).ToString("N2", Display) + " km/l",
                N(distance) + " km measured", true);

            // Spend per day, with the empty days present so the line shows the gaps.
            var spendByDay = daily.AsEnumerable().ToDictionary(r => Convert.ToDateTime(r["FuelDate"]).Date, r => Dec(r["Spend"]));
            var days = new List<DateTime>();
            for (DateTime d = from; d <= to; d = d.AddDays(1)) days.Add(d);
            report.Main = new ChartSpec("Fuel spend per day", "line") { Prefix = "R " };
            report.Main.Labels = days.Select(d => d.ToString("dd MMM", Display)).ToList();
            report.Main.Add("Spend", days.Select(d => spendByDay.ContainsKey(d) ? spendByDay[d] : 0m), "#E8A020");

            var measured = t.AsEnumerable().Where(r => r["km per litre"] != DBNull.Value).ToList();
            report.Side = new ChartSpec("km per litre by bus", "bar") { Horizontal = true, Suffix = " km/l" };
            report.Side.Labels = measured.Select(r => Str(r["Bus"])).ToList();
            report.Side.Add("km per litre", measured.Select(r => Dec(r["km per litre"])), "#1EC8BC");

            return report;
        }

        // ---------------------------------------------------------- PROFIT
        /// <summary>
        /// Operating profit: ticket sales income less fuel and maintenance expenses
        /// (group decision, 7 November 2026). Driver salaries are excluded.
        ///
        /// Each figure uses the same rule as the report it comes from, so the totals
        /// agree with those reports:
        ///   * income   - paid tickets only, dated by booking date (Sales Report);
        ///                Pending bookings are not income until they are paid;
        ///   * fuel     - verified fills only (Fuel use and efficiency);
        ///   * maintenance - workshop jobs, inspections excluded (Maintenance and cost).
        /// Income is credited to the bus that ran the trip.
        /// </summary>
        private ReportResult ProfitReport(DateTime from, DateTime to)
        {
            DataTable t = Query(@"
                WITH income AS (
                    SELECT s.BusID,
                           COUNT(*)                         AS Tickets,
                           SUM(ISNULL(tk.TicketPrice, 0))   AS Amount
                    FROM   Tickets tk
                           INNER JOIN Schedules s ON s.ScheduleID = tk.ScheduleID
                    WHERE  ISNULL(tk.PaymentStatus, 'Paid') = 'Paid'
                      AND  tk.BookingDate >= @From
                      AND  tk.BookingDate <  DATEADD(DAY, 1, @To)
                    GROUP BY s.BusID),
                fuel AS (
                    SELECT BusID, SUM(ISNULL(FuelCost, 0)) AS Amount
                    FROM   FuelLogs
                    WHERE  VerificationStatus = 'Verified'
                      AND  FuelDate BETWEEN @From AND @To
                    GROUP BY BusID),
                upkeep AS (
                    SELECT BusID, SUM(ISNULL(Cost, 0)) AS Amount
                    FROM   Maintenance
                    WHERE  ISNULL(MaintenanceType, '') <> @Inspection
                      AND  MaintenanceDate BETWEEN @From AND @To
                    GROUP BY BusID)
                SELECT b.BusNumber                                           AS [Bus],
                       ISNULL(i.Tickets, 0)                                  AS [Paid tickets],
                       CAST(ISNULL(i.Amount, 0) AS DECIMAL(12,2))            AS [Ticket income (R)],
                       CAST(ISNULL(f.Amount, 0) AS DECIMAL(12,2))            AS [Fuel (R)],
                       CAST(ISNULL(u.Amount, 0) AS DECIMAL(12,2))            AS [Maintenance (R)],
                       CAST(ISNULL(i.Amount, 0) - ISNULL(f.Amount, 0) - ISNULL(u.Amount, 0)
                            AS DECIMAL(12,2))                                AS [Operating profit (R)]
                FROM   Buses b
                       LEFT JOIN income i ON i.BusID = b.BusID
                       LEFT JOIN fuel   f ON f.BusID = b.BusID
                       LEFT JOIN upkeep u ON u.BusID = b.BusID
                WHERE  i.BusID IS NOT NULL OR f.BusID IS NOT NULL OR u.BusID IS NOT NULL
                ORDER BY [Operating profit (R)] DESC, b.BusNumber", from, to);

            // Margin per bus: profit as a share of that bus's ticket income.
            t.Columns.Add("Margin %", typeof(decimal));
            foreach (DataRow r in t.Rows)
            {
                decimal busIncome = Dec(r["Ticket income (R)"]);
                r["Margin %"] = busIncome <= 0 ? (object)DBNull.Value
                              : Math.Round(Dec(r["Operating profit (R)"]) * 100m / busIncome, 1);
            }

            DataTable daily = Query(@"
                SELECT [Day], SUM(Income) AS Income, SUM(Expense) AS Expense
                FROM (
                    SELECT CAST(tk.BookingDate AS DATE) AS [Day],
                           CAST(ISNULL(tk.TicketPrice, 0) AS DECIMAL(12,2)) AS Income,
                           CAST(0 AS DECIMAL(12,2)) AS Expense
                    FROM   Tickets tk
                    WHERE  ISNULL(tk.PaymentStatus, 'Paid') = 'Paid'
                      AND  tk.BookingDate >= @From
                      AND  tk.BookingDate <  DATEADD(DAY, 1, @To)
                    UNION ALL
                    SELECT FuelDate, CAST(0 AS DECIMAL(12,2)), CAST(ISNULL(FuelCost, 0) AS DECIMAL(12,2))
                    FROM   FuelLogs
                    WHERE  VerificationStatus = 'Verified' AND FuelDate BETWEEN @From AND @To
                    UNION ALL
                    SELECT MaintenanceDate, CAST(0 AS DECIMAL(12,2)), CAST(ISNULL(Cost, 0) AS DECIMAL(12,2))
                    FROM   Maintenance
                    WHERE  ISNULL(MaintenanceType, '') <> @Inspection
                      AND  MaintenanceDate BETWEEN @From AND @To
                ) x
                GROUP BY [Day]", from, to);

            int unpaid = Convert.ToInt32(Scalar(@"
                SELECT COUNT(*) FROM Tickets
                WHERE  PaymentStatus = 'Pending'
                  AND  BookingDate >= @From AND BookingDate < DATEADD(DAY, 1, @To)", from, to));

            decimal income = SumDec(t, "Ticket income (R)");
            decimal fuel = SumDec(t, "Fuel (R)");
            decimal upkeep = SumDec(t, "Maintenance (R)");
            decimal expenses = fuel + upkeep;
            decimal profit = income - expenses;

            var report = new ReportResult
            {
                Title = "Operating profit",
                Blurb = "Ticket sales income less fuel and maintenance expenses. Only paid tickets count as income; "
                      + "fuel uses verified fills and maintenance uses workshop jobs, so the figures agree with the "
                      + "Fuel and Maintenance reports. Driver salaries are not included.",
                TableTitle = "Profit by bus",
                TableNote = "Ticket income is credited to the bus that ran the trip. Margin is operating profit as a "
                          + "share of that bus's ticket income.",
                Table = t
            };

            report.Kpis[0] = new Kpi("Ticket income", Money(income),
                N(Sum(t, "Paid tickets")) + " paid tickets"
                + (unpaid == 0 ? "" : "; " + N(unpaid) + " unpaid not counted"));
            report.Kpis[1] = new Kpi("Operating expenses", Money(expenses),
                "Fuel " + Money(fuel) + "; maintenance " + Money(upkeep));
            report.Kpis[2] = new Kpi(profit < 0 ? "Operating loss" : "Operating profit", Money(Math.Abs(profit)),
                "Income less fuel and maintenance");
            report.Kpis[3] = new Kpi("Profit margin",
                income <= 0 ? "-" : Math.Round(profit * 100m / income, 1).ToString("0.0", Display) + "%",
                "Of ticket income");

            // Income and expenses per day, with the empty days present so the lines show the gaps.
            var byDay = daily.AsEnumerable().ToDictionary(r => Convert.ToDateTime(r["Day"]).Date,
                                                          r => new { In = Dec(r["Income"]), Out = Dec(r["Expense"]) });
            var days = new List<DateTime>();
            for (DateTime d = from; d <= to; d = d.AddDays(1)) days.Add(d);
            report.Main = new ChartSpec("Income and expenses per day", "line") { Prefix = "R " };
            report.Main.Labels = days.Select(d => d.ToString("dd MMM", Display)).ToList();
            report.Main.Add("Ticket income", days.Select(d => byDay.ContainsKey(d) ? byDay[d].In : 0m), "#2EB87A");
            report.Main.Add("Expenses", days.Select(d => byDay.ContainsKey(d) ? byDay[d].Out : 0m), "#E74C3C");

            report.Side = new ChartSpec("Operating profit by bus", "bar") { Horizontal = true, Prefix = "R " };
            report.Side.Labels = t.AsEnumerable().Select(r => Str(r["Bus"])).ToList();
            report.Side.Add("Operating profit", t.AsEnumerable().Select(r => Dec(r["Operating profit (R)"])), "#1EC8BC");

            return report;
        }

        // ---------------------------------------------------------- CONDITION
        private ReportResult ConditionReport(DateTime from, DateTime to)
        {
            DataTable t = Query(@"
                SELECT cr.ItemName AS [Check],
                       COUNT(*) AS [Times checked],
                       SUM(CASE WHEN cr.Result = 'Fail' THEN 1 ELSE 0 END) AS [Failed],
                       SUM(CASE WHEN cr.Result = 'N/A'  THEN 1 ELSE 0 END) AS [Not applicable]
                FROM   ChecklistResults cr
                       INNER JOIN Maintenance m ON m.MaintenanceID = cr.MaintenanceID
                WHERE  m.MaintenanceType = @Inspection
                  AND  m.MaintenanceDate BETWEEN @From AND @To
                GROUP BY cr.ItemName
                ORDER BY [Failed] DESC, cr.ItemName", from, to);

            AddPercent(t, "Fail rate %", "Failed", r => Int(r["Times checked"]) - Int(r["Not applicable"]));
            t.Columns.Add("Critical", typeof(string));
            foreach (DataRow r in t.Rows)
                r["Critical"] = MaintenanceChecklist.IsCritical(Str(r["Check"])) ? "Yes" : "No";

            DataTable ratings = Query(@"
                SELECT ISNULL(ConditionRating, 'Not rated') AS Rating, COUNT(*) AS Inspections,
                       COUNT(DISTINCT BusID) AS Buses
                FROM   Maintenance
                WHERE  MaintenanceType = @Inspection AND MaintenanceDate BETWEEN @From AND @To
                GROUP BY ISNULL(ConditionRating, 'Not rated')", from, to);

            int busesInspected = Convert.ToInt32(Scalar(@"
                SELECT COUNT(DISTINCT BusID) FROM Maintenance
                WHERE  MaintenanceType = @Inspection AND MaintenanceDate BETWEEN @From AND @To", from, to));
            int fleet = Convert.ToInt32(Scalar("SELECT COUNT(*) FROM Buses WHERE ISNULL(Status,'Active') <> 'Retired'"));

            int inspections = Sum(ratings, "Inspections");
            int unroadworthy = ratings.AsEnumerable()
                .Where(r => Str(r["Rating"]) == MaintenanceChecklist.RatingUnroadworthy || Str(r["Rating"]) == "Out of Service")
                .Sum(r => Int(r["Inspections"]));
            DataRow worst = t.AsEnumerable().FirstOrDefault(r => Int(r["Failed"]) > 0);

            var report = new ReportResult
            {
                Title = "Fleet condition",
                Blurb = "What the walk-around inspections found. Every inspection is a checklist, so faults can be counted: "
                      + "the checks that fail most often are where the fleet is wearing.",
                TableTitle = "Checklist items",
                TableNote = "Fail rate leaves out items marked not applicable. A critical failure makes the bus unroadworthy.",
                Table = t
            };

            report.Kpis[0] = new Kpi("Inspections", N(inspections), "Walk-around checks recorded");
            report.Kpis[1] = new Kpi("Buses inspected", N(busesInspected), "of " + N(fleet) + " in service");
            report.Kpis[2] = new Kpi("Unroadworthy results", N(unroadworthy), "A critical check failed");
            report.Kpis[3] = worst == null
                ? new Kpi("Most failed check", "-", "Nothing failed", true)
                : new Kpi("Most failed check", Str(worst["Check"]), N(Int(worst["Failed"])) + " failures", true);

            var failing = t.AsEnumerable().Where(r => Int(r["Failed"]) > 0).Take(12).ToList();
            report.Main = new ChartSpec("Failures by check", "bar") { Horizontal = true, ValueLabel = "Failures" };
            report.Main.Labels = failing.Select(r => Str(r["Check"])).ToList();
            report.Main.Add("Failures", failing.Select(r => (decimal)Int(r["Failed"])), "#E74C3C");

            string[] order = { "Good", "Fair", "Poor", "Unroadworthy", "Out of Service", "Not rated" };
            var byRating = ratings.AsEnumerable()
                .OrderBy(r => Array.IndexOf(order, Str(r["Rating"])) < 0 ? 99 : Array.IndexOf(order, Str(r["Rating"])))
                .ToList();
            report.Side = new ChartSpec("Inspection results", "doughnut");
            report.Side.Labels = byRating.Select(r => Str(r["Rating"])).ToList();
            report.Side.Add("Inspections", byRating.Select(r => (decimal)Int(r["Inspections"])));

            return report;
        }

        // ==================================================================
        //  CSV EXPORT
        // ==================================================================

        protected void btnExport_Click(object sender, EventArgs e)
        {
            DateTime from, to;
            string problem;
            if (!TryGetPeriod(out from, out to, out problem)) { ShowError(problem); return; }

            ReportResult report;
            try { report = Build(ddlReportType.SelectedValue, from, to); }
            catch (SqlException) { ShowError("The report could not be exported. Check the database connection."); return; }

            var csv = new StringBuilder();
            csv.AppendLine(string.Join(",", report.Table.Columns.Cast<DataColumn>().Select(c => CsvField(c.ColumnName))));
            foreach (DataRow row in report.Table.Rows)
                csv.AppendLine(string.Join(",", row.ItemArray.Select(v => CsvField(CsvValue(v)))));

            string fileName = string.Format(CultureInfo.InvariantCulture, "ForteBusDepot_{0}_{1:yyyyMMdd}-{2:yyyyMMdd}.csv",
                report.Title.Replace(" ", "-").Replace("(", "").Replace(")", ""), from, to);

            AuditLog.Write("Exported report: " + report.Title);

            Response.Clear();
            Response.ContentType = "text/csv";
            Response.ContentEncoding = Encoding.UTF8;
            Response.AddHeader("Content-Disposition", "attachment; filename=\"" + fileName + "\"");
            Response.BinaryWrite(Encoding.UTF8.GetPreamble());   // so Excel reads the R and accents correctly
            Response.Write(csv.ToString());
            Response.Flush();
            Response.SuppressContent = true;
            Context.ApplicationInstance.CompleteRequest();
        }

        private static string CsvValue(object value)
        {
            if (value == null || value == DBNull.Value) return string.Empty;
            if (value is DateTime) return ((DateTime)value).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (value is decimal) return ((decimal)value).ToString("0.##", CultureInfo.InvariantCulture);
            if (value is double) return ((double)value).ToString("0.##", CultureInfo.InvariantCulture);
            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static string CsvField(string text)
        {
            if (text.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0) return text;
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }

        // ==================================================================
        //  TABLE PRESENTATION
        // ==================================================================

        /// <summary>
        /// A copy of the report table with every value formatted for reading: thousands
        /// separators, two decimals for money, dates as "Tue 13 Oct 2026", a dash for
        /// nothing. The raw table is kept for the charts and the CSV.
        /// </summary>
        private DataTable ToDisplayTable(DataTable raw)
        {
            var display = new DataTable();
            _numericColumns = new HashSet<int>();

            for (int i = 0; i < raw.Columns.Count; i++)
            {
                display.Columns.Add(raw.Columns[i].ColumnName, typeof(string));
                if (IsNumeric(raw.Columns[i].DataType)) _numericColumns.Add(i);
            }

            foreach (DataRow row in raw.Rows)
            {
                var values = new object[raw.Columns.Count];
                for (int i = 0; i < raw.Columns.Count; i++)
                    values[i] = FormatCell(row[i], raw.Columns[i]);
                display.Rows.Add(values);
            }

            return display;
        }

        private static string FormatCell(object value, DataColumn column)
        {
            if (value == null || value == DBNull.Value) return "—";

            if (value is DateTime) return ((DateTime)value).ToString("ddd dd MMM yyyy", Display);

            if (column.ColumnName.EndsWith("%", StringComparison.Ordinal))
                return Convert.ToDecimal(value).ToString("0", Display) + "%";

            if (value is int || value is long || value is short) return Convert.ToInt64(value).ToString("N0", Display);

            if (value is decimal || value is double)
            {
                decimal d = Convert.ToDecimal(value);
                bool whole = column.ColumnName.Contains("(km)") || column.ColumnName == "Km driven";
                return d.ToString(whole ? "N0" : "N2", Display);
            }

            return Convert.ToString(value);
        }

        private static bool IsNumeric(Type type)
        {
            return type == typeof(int) || type == typeof(long) || type == typeof(short)
                || type == typeof(decimal) || type == typeof(double);
        }

        // ==================================================================
        //  DATA HELPERS
        // ==================================================================

        private DataTable Query(string sql, DateTime from, DateTime to, Action<SqlCommand> extra = null)
        {
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            using (var adapter = new SqlDataAdapter(cmd))
            {
                AddCommon(cmd, from, to);
                if (extra != null) extra(cmd);
                var table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        private object Scalar(string sql, DateTime? from = null, DateTime? to = null)
        {
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                AddCommon(cmd, from ?? DateTime.Today, to ?? DateTime.Today);
                con.Open();
                object value = cmd.ExecuteScalar();
                return value == null || value == DBNull.Value ? 0 : value;
            }
        }

        private static void AddCommon(SqlCommand cmd, DateTime from, DateTime to)
        {
            cmd.Parameters.Add("@From", SqlDbType.Date).Value = from.Date;
            cmd.Parameters.Add("@To", SqlDbType.Date).Value = to.Date;
            cmd.Parameters.Add("@Inspection", SqlDbType.VarChar, 100).Value = MaintenanceChecklist.InspectionType;
        }

        /// <summary>Adds a percentage column: part / whole (less an excluded column).</summary>
        private static void AddPercent(DataTable t, string name, string part, string whole, string excludeColumn = null)
        {
            AddPercent(t, name, part, r => Int(r[whole]) - (excludeColumn == null ? 0 : Int(r[excludeColumn])));
        }

        private static void AddPercent(DataTable t, string name, string part, Func<DataRow, int> whole)
        {
            t.Columns.Add(name, typeof(decimal));
            foreach (DataRow r in t.Rows)
            {
                int w = whole(r);
                r[name] = w <= 0 ? (object)DBNull.Value : Math.Round(Int(r[part]) * 100m / w, 1);
            }
        }

        private static void AddRatio(DataTable t, string name, string numerator, string denominator)
        {
            t.Columns.Add(name, typeof(decimal));
            foreach (DataRow r in t.Rows)
            {
                int d = Int(r[denominator]);
                r[name] = d <= 0 ? (object)DBNull.Value : Math.Round(Int(r[numerator]) / (decimal)d, 2);
            }
        }

        private static int Int(object v) { return v == null || v == DBNull.Value ? 0 : Convert.ToInt32(v); }
        private static decimal Dec(object v) { return v == null || v == DBNull.Value ? 0m : Convert.ToDecimal(v); }
        private static string Str(object v) { return v == null || v == DBNull.Value ? string.Empty : Convert.ToString(v); }
        private static int Sum(DataTable t, string c) { return t.AsEnumerable().Sum(r => Int(r[c])); }
        private static decimal SumDec(DataTable t, string c) { return t.AsEnumerable().Sum(r => Dec(r[c])); }
        private static string N(decimal v) { return v.ToString("N0", Display); }
        private static string N(int v) { return v.ToString("N0", Display); }
        private static string Money(decimal v) { return (v < 0 ? "-R " : "R ") + Math.Abs(v).ToString("N2", Display); }
        private static string Pct(int part, int whole) { return whole <= 0 ? "-" : Math.Round(part * 100m / whole).ToString("0", Display) + "%"; }
        private static string Encode(string text) { return HttpUtility.HtmlEncode(text ?? string.Empty); }

        private void ShowError(string message)
        {
            lblMessage.Text = Encode(message);
            lblMessage.Visible = true;
        }

        // ==================================================================
        //  REPORT MODEL
        // ==================================================================

        private sealed class ReportResult
        {
            public string Title;
            public string Blurb;
            public string TableTitle;
            public string TableNote;
            public DataTable Table;
            public Kpi[] Kpis = new Kpi[4];
            public ChartSpec Main;
            public ChartSpec Side;
        }

        private sealed class Kpi
        {
            public Kpi(string label, string value, string meta, bool isText = false)
            {
                Label = label; Value = value; Meta = meta; IsText = isText;
            }

            public string Label;
            public string Value;
            public string Meta;

            /// <summary>A name rather than a number - shown in a smaller size.</summary>
            public bool IsText;
        }

        /// <summary>One chart, serialised for the page script.</summary>
        private sealed class ChartSpec
        {
            public ChartSpec(string title, string type)
            {
                Title = title;
                Type = type;
                Labels = new List<string>();
            }

            public string Title;
            public string Type;               // bar | line | doughnut
            public List<string> Labels;
            public bool Stacked;
            public bool Horizontal;
            public string Prefix = string.Empty;
            public string Suffix = string.Empty;
            public string ValueLabel = string.Empty;

            private readonly List<Dictionary<string, object>> _datasets = new List<Dictionary<string, object>>();

            public void Add(string label, IEnumerable<decimal> data, string color = null)
            {
                var set = new Dictionary<string, object>
                {
                    { "label", label },
                    { "data", data.Select(v => Math.Round(v, 2)).ToList() }
                };
                if (color != null) set["color"] = color;
                _datasets.Add(set);
            }

            public Dictionary<string, object> ToJson()
            {
                return new Dictionary<string, object>
                {
                    { "type", Type },
                    { "labels", Labels },
                    { "datasets", _datasets },
                    { "stacked", Stacked },
                    { "horizontal", Horizontal },
                    { "prefix", Prefix },
                    { "suffix", Suffix },
                    { "valueLabel", ValueLabel }
                };
            }
        }
    }
}
