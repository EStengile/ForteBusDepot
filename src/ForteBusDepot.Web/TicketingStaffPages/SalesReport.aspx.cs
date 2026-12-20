using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// Sales Report (replaces the old DailySales screen).
    ///
    /// One reporting screen for ticket sales that can be filtered to today, a
    /// chosen day, a month, a year, or all time. The old page was fixed to a
    /// single date, which meant the depot had no way of seeing a monthly or
    /// annual total without a second screen.
    ///
    /// Every figure on the page is read from the Tickets table for the selected
    /// period - nothing is hard-coded or estimated.
    /// </summary>
    public partial class SalesReport : System.Web.UI.Page
    {
        // Web.config connection name (change spec 1.1 - the name is ForteBusDB).
        private readonly string _connectionString =
            ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString;

        // Only paid tickets count as sales (group decision, 7 November 2026).
        // Pending bookings are not income until they are paid, and cancelled or
        // refunded tickets never are - the same rule as the Operating profit
        // report. Tickets with no recorded status pre-date the payment column
        // and were paid at the counter, so they count as paid.
        private const string PaidOnly =
            " AND ISNULL(t.PaymentStatus, 'Paid') = 'Paid' ";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Master is global::ForteBusDepot.Web.Admin adminMaster)
                adminMaster.PageBreadcrumb = "Sales Report";

            // Chart.js 4.4.1, the local copy the Reports screen already uses.
            litChartScript.Text = "<script src=\"" + ResolveUrl("~/Scripts/chartjs/chart.umd.min.js") + "\"></script>";

            if (!IsPostBack)
            {
                PopulateMonthList();
                PopulateYearLists();

                txtDate.Text = DateTime.Today.ToString("yyyy-MM-dd");

                ShowRelevantFilter();
                LoadReport();
            }
        }

        // ------------------------------------------------------------------
        // FILTER SET-UP
        // ------------------------------------------------------------------

        /// <summary>Fills the month dropdown with January..December.</summary>
        private void PopulateMonthList()
        {
            ddlMonth.Items.Clear();

            for (int month = 1; month <= 12; month++)
            {
                ddlMonth.Items.Add(new ListItem(
                    CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(month),
                    month.ToString()));
            }

            ddlMonth.SelectedValue = DateTime.Today.Month.ToString();
        }

        /// <summary>
        /// Fills both year dropdowns. The list runs from the year of the first
        /// recorded sale to the current year, so the user can only choose a year
        /// the system could actually have data for.
        /// </summary>
        private void PopulateYearLists()
        {
            int firstYear = GetEarliestSaleYear();
            int currentYear = DateTime.Today.Year;

            if (firstYear > currentYear) firstYear = currentYear;

            ddlYear.Items.Clear();
            ddlMonthYear.Items.Clear();

            for (int year = currentYear; year >= firstYear; year--)
            {
                ddlYear.Items.Add(new ListItem(year.ToString(), year.ToString()));
                ddlMonthYear.Items.Add(new ListItem(year.ToString(), year.ToString()));
            }

            ddlYear.SelectedValue = currentYear.ToString();
            ddlMonthYear.SelectedValue = currentYear.ToString();
        }

        /// <summary>Year of the earliest ticket on record, or this year if there are none.</summary>
        private int GetEarliestSaleYear()
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("SELECT MIN(YEAR(BookingDate)) FROM Tickets", con))
                {
                    con.Open();
                    object result = cmd.ExecuteScalar();

                    if (result != null && result != DBNull.Value)
                    {
                        return Convert.ToInt32(result);
                    }
                }
            }
            catch (Exception)
            {
                // Fall through to the safe default below.
            }

            return DateTime.Today.Year;
        }

        /// <summary>Shows only the extra controls the chosen period actually needs.</summary>
        private void ShowRelevantFilter()
        {
            string period = ddlPeriod.SelectedValue;

            pnlDay.Visible = (period == "DAY");
            pnlMonth.Visible = (period == "MONTH");
            pnlYear.Visible = (period == "YEAR");
        }

        // ------------------------------------------------------------------
        // EVENTS
        // ------------------------------------------------------------------

        protected void ddlPeriod_SelectedIndexChanged(object sender, EventArgs e)
        {
            ShowRelevantFilter();
            LoadReport();
        }

        protected void btnLoad_Click(object sender, EventArgs e)
        {
            LoadReport();
        }

        // ------------------------------------------------------------------
        // REPORT
        // ------------------------------------------------------------------

        /// <summary>
        /// Works out the date window for the chosen period, then fills the
        /// summary cards and the three grids from it.
        /// </summary>
        private void LoadReport()
        {
            lblMessage.Text = string.Empty;
            litChartJson.Text = string.Empty; // never leave the previous period's charts on screen

            DateTime? from;
            DateTime? to;
            string caption;

            if (!TryResolvePeriod(out from, out to, out caption))
            {
                return; // TryResolvePeriod has already written the message.
            }

            lblRangeCaption.Text = caption;

            try
            {
                using (SqlConnection con = new SqlConnection(_connectionString))
                {
                    con.Open();

                    LoadSummaryCards(con, from, to);
                    DataTable routes = LoadRouteBreakdown(con, from, to);
                    LoadPeriodBreakdown(con, from, to);
                    LoadTicketDetail(con, from, to);
                    LoadCharts(con, from, to, routes);
                }
            }
            catch (Exception ex)
            {
                lblMessage.Text = "The sales report could not be loaded: " + ex.Message;
            }
        }

        /// <summary>
        /// Turns the selected period into a half-open date range
        /// (from &lt;= BookingDate &lt; to). "All Time" returns nulls, which the
        /// query builder reads as "no date filter".
        /// </summary>
        private bool TryResolvePeriod(out DateTime? from, out DateTime? to, out string caption)
        {
            from = null;
            to = null;
            caption = string.Empty;

            switch (ddlPeriod.SelectedValue)
            {
                case "TODAY":
                    from = DateTime.Today;
                    to = DateTime.Today.AddDays(1);
                    caption = "Today - " + DateTime.Today.ToString("dd MMMM yyyy");
                    return true;

                case "DAY":
                    DateTime chosenDay;
                    if (!DateTime.TryParse(txtDate.Text, out chosenDay))
                    {
                        lblMessage.Text = "Please choose a valid date before running the report.";
                        return false;
                    }
                    if (chosenDay.Date > DateTime.Today)
                    {
                        lblMessage.Text = "That date is in the future - no sales can exist yet.";
                        return false;
                    }
                    from = chosenDay.Date;
                    to = chosenDay.Date.AddDays(1);
                    caption = chosenDay.ToString("dd MMMM yyyy");
                    return true;

                case "MONTH":
                    int month, monthYear;
                    if (!int.TryParse(ddlMonth.SelectedValue, out month) ||
                        !int.TryParse(ddlMonthYear.SelectedValue, out monthYear))
                    {
                        lblMessage.Text = "Please choose a month and a year.";
                        return false;
                    }
                    from = new DateTime(monthYear, month, 1);
                    to = from.Value.AddMonths(1);
                    caption = from.Value.ToString("MMMM yyyy");
                    return true;

                case "YEAR":
                    int year;
                    if (!int.TryParse(ddlYear.SelectedValue, out year))
                    {
                        lblMessage.Text = "Please choose a year.";
                        return false;
                    }
                    from = new DateTime(year, 1, 1);
                    to = from.Value.AddYears(1);
                    caption = "Year " + year;
                    return true;

                default: // ALL
                    caption = "All time";
                    return true;
            }
        }

        /// <summary>Appends the date filter and its parameters when a range is set.</summary>
        private static void ApplyRange(SqlCommand cmd, string sql, DateTime? from, DateTime? to)
        {
            if (from.HasValue && to.HasValue)
            {
                sql += " AND t.BookingDate >= @From AND t.BookingDate < @To ";
                cmd.Parameters.AddWithValue("@From", from.Value);
                cmd.Parameters.AddWithValue("@To", to.Value);
            }

            cmd.CommandText = sql;
        }

        private void LoadSummaryCards(SqlConnection con, DateTime? from, DateTime? to)
        {
            // Tickets, revenue and average in a single pass.
            using (SqlCommand cmd = new SqlCommand())
            {
                cmd.Connection = con;
                ApplyRange(cmd, @"
                    SELECT
                        COUNT(*)                        AS Tickets,
                        ISNULL(SUM(t.TicketPrice), 0)   AS Revenue,
                        ISNULL(AVG(t.TicketPrice), 0)   AS AveragePrice
                    FROM Tickets t
                    WHERE 1 = 1 " + PaidOnly, from, to);

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        lblTickets.Text = Convert.ToInt32(reader["Tickets"]).ToString("N0");
                        lblRevenue.Text = "R " + Convert.ToDecimal(reader["Revenue"]).ToString("N2");
                        lblAverage.Text = "R " + Convert.ToDecimal(reader["AveragePrice"]).ToString("N2");
                    }
                }
            }

            // Best-selling route by ticket count.
            using (SqlCommand cmd = new SqlCommand())
            {
                cmd.Connection = con;
                ApplyRange(cmd, @"
                    SELECT TOP 1
                        r.RouteName,
                        COUNT(*) AS Tickets
                    FROM Tickets t
                    INNER JOIN Schedules s ON t.ScheduleID = s.ScheduleID
                    INNER JOIN Routes r    ON s.RouteID    = r.RouteID
                    WHERE 1 = 1 " + PaidOnly, from, to);

                cmd.CommandText += " GROUP BY r.RouteName ORDER BY COUNT(*) DESC ";

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    lblTopRoute.Text = reader.Read()
                        ? reader["RouteName"] + " (" + reader["Tickets"] + ")"
                        : "&ndash;";
                }
            }
        }

        /// <summary>Fills the Sales by Route grid and returns its rows for the route chart.</summary>
        private DataTable LoadRouteBreakdown(SqlConnection con, DateTime? from, DateTime? to)
        {
            using (SqlCommand cmd = new SqlCommand())
            {
                cmd.Connection = con;
                ApplyRange(cmd, @"
                    SELECT
                        r.RouteName,
                        COUNT(*)                      AS Tickets,
                        ISNULL(SUM(t.TicketPrice), 0) AS Revenue
                    FROM Tickets t
                    INNER JOIN Schedules s ON t.ScheduleID = s.ScheduleID
                    INNER JOIN Routes r    ON s.RouteID    = r.RouteID
                    WHERE 1 = 1 " + PaidOnly, from, to);

                cmd.CommandText += " GROUP BY r.RouteName ORDER BY SUM(t.TicketPrice) DESC ";

                DataTable routes = Fill(cmd);
                gvRouteBreakdown.DataSource = routes;
                gvRouteBreakdown.DataBind();
                return routes;
            }
        }

        /// <summary>
        /// For a month the sales are grouped per day, for a year per month, and
        /// for all time per year. A single day needs no breakdown - the ticket
        /// list below already is one.
        /// </summary>
        private void LoadPeriodBreakdown(SqlConnection con, DateTime? from, DateTime? to)
        {
            string period = ddlPeriod.SelectedValue;

            if (period == "TODAY" || period == "DAY")
            {
                pnlPeriodBreakdown.Visible = false;
                return;
            }

            string groupExpression;
            string heading;

            if (period == "MONTH")
            {
                groupExpression = "CONVERT(CHAR(10), t.BookingDate, 23)";  // yyyy-MM-dd
                heading = "Daily Breakdown";
            }
            else if (period == "YEAR")
            {
                groupExpression = "CONVERT(CHAR(7), t.BookingDate, 126)";  // yyyy-MM
                heading = "Monthly Breakdown";
            }
            else
            {
                groupExpression = "CAST(YEAR(t.BookingDate) AS CHAR(4))";
                heading = "Yearly Breakdown";
            }

            litBreakdownHeading.Text = heading;
            pnlPeriodBreakdown.Visible = true;

            using (SqlCommand cmd = new SqlCommand())
            {
                cmd.Connection = con;
                ApplyRange(cmd, @"
                    SELECT
                        " + groupExpression + @"      AS Period,
                        COUNT(*)                      AS Tickets,
                        ISNULL(SUM(t.TicketPrice), 0) AS Revenue
                    FROM Tickets t
                    WHERE 1 = 1 " + PaidOnly, from, to);

                cmd.CommandText += " GROUP BY " + groupExpression + " ORDER BY 1 ";

                gvPeriodBreakdown.DataSource = Fill(cmd);
                gvPeriodBreakdown.DataBind();
            }
        }

        /// <summary>
        /// The ticket-by-ticket list. Only shown for a single day - over a month
        /// or a year the list would run to thousands of rows and the breakdown
        /// grid answers the question better.
        /// </summary>
        private void LoadTicketDetail(SqlConnection con, DateTime? from, DateTime? to)
        {
            string period = ddlPeriod.SelectedValue;

            if (period != "TODAY" && period != "DAY")
            {
                pnlTicketDetail.Visible = false;
                return;
            }

            pnlTicketDetail.Visible = true;

            using (SqlCommand cmd = new SqlCommand())
            {
                cmd.Connection = con;
                ApplyRange(cmd, @"
                    SELECT
                        ISNULL(t.TicketReference, '')    AS TicketReference,
                        ISNULL(p.FullName, 'Unknown')    AS PassengerName,
                        r.RouteName,
                        ISNULL(t.SeatNumber, '')         AS SeatNumber,
                        t.TicketPrice,
                        ISNULL(t.PaymentStatus, 'Paid')  AS PaymentStatus,
                        t.BookingDate
                    FROM Tickets t
                    LEFT  JOIN Passengers p ON t.PassengerID = p.PassengerID
                    INNER JOIN Schedules  s ON t.ScheduleID  = s.ScheduleID
                    INNER JOIN Routes     r ON s.RouteID     = r.RouteID
                    WHERE 1 = 1 " + PaidOnly, from, to);

                cmd.CommandText += " ORDER BY t.BookingDate DESC ";

                gvSales.DataSource = Fill(cmd);
                gvSales.DataBind();
            }
        }

        // ------------------------------------------------------------------
        // CHARTS
        // ------------------------------------------------------------------

        /// <summary>
        /// Builds the two charts and writes them to the page as JSON.
        ///
        /// Trend chart - a single day shows tickets sold per hour; a month shows
        /// revenue per day; a year revenue per month; all time revenue per year.
        /// Every slot in the period is shown, including those with no sales, so
        /// a quiet day reads as zero rather than disappearing from the line.
        ///
        /// Route chart - tickets sold per route, from the same rows as the
        /// Sales by Route grid, so the chart and the grid always agree.
        /// </summary>
        private void LoadCharts(SqlConnection con, DateTime? from, DateTime? to, DataTable routes)
        {
            string period = ddlPeriod.SelectedValue;
            bool singleDay = (period == "TODAY" || period == "DAY");

            // SQL expression for the slot each ticket falls into.
            string slotExpression;
            if (singleDay) slotExpression = "DATEPART(HOUR, t.BookingDate)";
            else if (period == "MONTH") slotExpression = "DAY(t.BookingDate)";
            else if (period == "YEAR") slotExpression = "MONTH(t.BookingDate)";
            else slotExpression = "YEAR(t.BookingDate)";

            var tickets = new Dictionary<int, decimal>();
            var revenue = new Dictionary<int, decimal>();

            using (SqlCommand cmd = new SqlCommand())
            {
                cmd.Connection = con;
                ApplyRange(cmd, @"
                    SELECT
                        " + slotExpression + @"       AS Slot,
                        COUNT(*)                      AS Tickets,
                        ISNULL(SUM(t.TicketPrice), 0) AS Revenue
                    FROM Tickets t
                    WHERE 1 = 1 " + PaidOnly, from, to);

                cmd.CommandText += " GROUP BY " + slotExpression;

                foreach (DataRow row in Fill(cmd).Rows)
                {
                    int slot = Convert.ToInt32(row["Slot"]);
                    tickets[slot] = Convert.ToDecimal(row["Tickets"]);
                    revenue[slot] = Convert.ToDecimal(row["Revenue"]);
                }
            }

            // Work out the slots to show and their labels.
            var slots = new List<int>();
            var labels = new List<string>();
            DateTime today = DateTime.Today;

            if (singleDay)
            {
                for (int hour = 0; hour < 24; hour++)
                {
                    slots.Add(hour);
                    labels.Add(hour.ToString("00") + ":00");
                }
            }
            else if (period == "MONTH")
            {
                DateTime monthStart = from.Value;
                int lastDay = DateTime.DaysInMonth(monthStart.Year, monthStart.Month);
                if (monthStart.Year == today.Year && monthStart.Month == today.Month) lastDay = today.Day;

                for (int day = 1; day <= lastDay; day++)
                {
                    slots.Add(day);
                    labels.Add(day.ToString());
                }
            }
            else if (period == "YEAR")
            {
                int lastMonth = (from.Value.Year == today.Year) ? today.Month : 12;

                for (int month = 1; month <= lastMonth; month++)
                {
                    slots.Add(month);
                    labels.Add(CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedMonthName(month));
                }
            }
            else
            {
                int firstYear = tickets.Count > 0 ? tickets.Keys.Min() : today.Year;

                for (int year = firstYear; year <= today.Year; year++)
                {
                    slots.Add(year);
                    labels.Add(year.ToString());
                }
            }

            Dictionary<int, decimal> source = singleDay ? tickets : revenue;
            List<decimal> trendData = slots.Select(s => source.ContainsKey(s) ? source[s] : 0m).ToList();

            if (singleDay) litTrendChartTitle.Text = "Tickets sold by hour";
            else if (period == "MONTH") litTrendChartTitle.Text = "Revenue per day";
            else if (period == "YEAR") litTrendChartTitle.Text = "Revenue per month";
            else litTrendChartTitle.Text = "Revenue per year";

            var trend = new Dictionary<string, object>
            {
                { "type", singleDay ? "bar" : "line" },
                { "labels", labels },
                { "data", trendData },
                { "label", singleDay ? "Tickets" : "Revenue" },
                { "valueLabel", singleDay ? "Tickets" : "Revenue (R)" },
                { "prefix", singleDay ? string.Empty : "R " },
                { "color", "#E8A020" },
                { "horizontal", false }
            };

            // Route chart: most tickets first.
            var routeRows = routes.AsEnumerable()
                .OrderByDescending(r => Convert.ToInt32(r["Tickets"]))
                .ToList();

            var route = new Dictionary<string, object>
            {
                { "type", "bar" },
                { "labels", routeRows.Select(r => Convert.ToString(r["RouteName"])).ToList() },
                { "data", routeRows.Select(r => Convert.ToDecimal(r["Tickets"])).ToList() },
                { "label", "Tickets" },
                { "valueLabel", "Tickets sold" },
                { "prefix", string.Empty },
                { "color", "#1EC8BC" },
                { "horizontal", true }
            };

            var charts = new Dictionary<string, object> { { "trend", trend }, { "route", route } };

            // JSON inside a <script> element: "</" would close the element early.
            litChartJson.Text = new JavaScriptSerializer().Serialize(charts).Replace("</", "<\\/");
        }

        /// <summary>Runs the command and returns the rows as a DataTable.</summary>
        private static DataTable Fill(SqlCommand cmd)
        {
            DataTable table = new DataTable();

            using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
            {
                adapter.Fill(table);
            }

            return table;
        }
    }
}
