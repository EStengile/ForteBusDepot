<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/Admin.Master" AutoEventWireup="true" CodeBehind="SalesReport.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.SalesReport" %>

<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Sales Report
</asp:Content>

<%--
    Sales Report
    ------------
    Replaces the old DailySales.aspx, which could only ever show one hard-wired
    day. The same screen now answers "how did we sell today", "on a chosen day",
    "this month", "this year" and "since we opened", so the System Administrator
    has one sales screen instead of several near-identical ones (change spec
    Part 3 - remove screen repetition).

    Part of the System Administrator's ticketing screens, so it uses
    Admin.Master like Sell Ticket and Bus Availability.

    Nothing on this page is hard-coded: every figure is read from the Tickets
    table for the selected period.
--%>

<asp:Content ID="ContentHead" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .sales-page .filter-bar .input { min-width: 165px; }
        .sales-page .field-group { display: flex; align-items: flex-end; gap: 14px; flex-wrap: wrap; }

        /* Caption describing exactly which period is on screen */
        .sales-page .range-caption {
            margin-left: auto;
            font-size: .8rem;
            color: var(--accent);
            background: rgba(232, 160, 32, .12);
            border: 1px solid rgba(232, 160, 32, .35);
            border-radius: 20px;
            padding: 6px 14px;
            font-weight: 500;
            white-space: nowrap;
        }
        .sales-page .range-caption:empty { display: none; }

        .sales-page .sales-msg:empty { display: none; }
        .sales-page .sales-msg {
            margin: 0 0 18px;
            background: rgba(231, 76, 60, .1);
            border: 1px solid rgba(231, 76, 60, .4);
            color: #ff9b9b;
        }

        .sales-page .stat-text { font-size: 1.15rem; word-break: break-word; }

        /* Charts - same layout as the Reports screen */
        .sales-page .chart-grid {
            display: grid;
            grid-template-columns: minmax(0, 1.65fr) minmax(0, 1fr);
            gap: 20px;
            margin-bottom: 20px;
        }
        @media (max-width: 1100px) { .sales-page .chart-grid { grid-template-columns: 1fr; } }
        .sales-page .chart-card { margin-bottom: 0; }
        .sales-page .chart-box { position: relative; height: 300px; }
        .sales-page .chart-empty { color: var(--muted); font-size: .9rem; padding: 40px 0; text-align: center; }

        @media (max-width: 760px) {
            .sales-page .range-caption { margin-left: 0; white-space: normal; }
            .sales-page .filter-bar .input { min-width: 0; width: 100%; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="MainContent" runat="server">

    <div class="dashboard-container dashboard-home sales-page">

        <div class="admin-page-head">
            <div class="admin-page-title-row">
                <div class="admin-page-icon" aria-hidden="true">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <line x1="18" y1="20" x2="18" y2="10"/>
                        <line x1="12" y1="20" x2="12" y2="4"/>
                        <line x1="6" y1="20" x2="6" y2="14"/>
                    </svg>
                </div>
                <div class="admin-page-title-text">
                    <h1>Sales report</h1>
                </div>
            </div>
            <span class="admin-page-divider" aria-hidden="true"></span>
        </div>

        <!-- ============ PERIOD FILTER ============ -->
        <div class="filter-bar">

            <div class="filter-field">
                <asp:Label runat="server" AssociatedControlID="ddlPeriod" Text="Report period" />
                <asp:DropDownList ID="ddlPeriod" runat="server" CssClass="input"
                    AutoPostBack="true"
                    OnSelectedIndexChanged="ddlPeriod_SelectedIndexChanged">
                    <asp:ListItem Text="Today" Value="TODAY" Selected="True" />
                    <asp:ListItem Text="Specific Day" Value="DAY" />
                    <asp:ListItem Text="Monthly" Value="MONTH" />
                    <asp:ListItem Text="Yearly" Value="YEAR" />
                    <asp:ListItem Text="All Time" Value="ALL" />
                </asp:DropDownList>
            </div>

            <!-- Shown only when "Specific Day" is chosen -->
            <asp:Panel ID="pnlDay" runat="server" Visible="false" CssClass="filter-field">
                <asp:Label runat="server" AssociatedControlID="txtDate" Text="Date" />
                <asp:TextBox ID="txtDate" runat="server" TextMode="Date" CssClass="input" />
            </asp:Panel>

            <!-- Shown only when "Monthly" is chosen -->
            <asp:Panel ID="pnlMonth" runat="server" Visible="false" CssClass="field-group">
                <div class="filter-field">
                    <asp:Label runat="server" AssociatedControlID="ddlMonth" Text="Month" />
                    <asp:DropDownList ID="ddlMonth" runat="server" CssClass="input" />
                </div>
                <div class="filter-field">
                    <asp:Label runat="server" AssociatedControlID="ddlMonthYear" Text="Year" />
                    <asp:DropDownList ID="ddlMonthYear" runat="server" CssClass="input" />
                </div>
            </asp:Panel>

            <!-- Shown only when "Yearly" is chosen -->
            <asp:Panel ID="pnlYear" runat="server" Visible="false" CssClass="filter-field">
                <asp:Label runat="server" AssociatedControlID="ddlYear" Text="Year" />
                <asp:DropDownList ID="ddlYear" runat="server" CssClass="input" />
            </asp:Panel>

            <asp:Button ID="btnLoad" runat="server"
                Text="Run report"
                CssClass="btn btn-primary"
                OnClick="btnLoad_Click" />

            <asp:Label ID="lblRangeCaption" runat="server" CssClass="range-caption" />

        </div>

        <asp:Label ID="lblMessage" runat="server" CssClass="admin-msg sales-msg" />

        <!-- ============ SUMMARY CARDS ============ -->
        <div class="card-row">

            <article class="dash-stat dash-stat--accent">
                <div class="dash-stat-icon">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M3 9a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2 2 2 0 0 0 0 6 2 2 0 0 1-2 2H5a2 2 0 0 1-2-2 2 2 0 0 0 0-6z"/><line x1="13" y1="7" x2="13" y2="17"/></svg>
                </div>
                <div class="dash-stat-body">
                    <div class="dash-stat-label">Tickets sold</div>
                    <asp:Label ID="lblTickets" runat="server" CssClass="dash-stat-value" Text="0" />
                    <div class="dash-stat-meta">Paid, in the selected period</div>
                </div>
            </article>

            <article class="dash-stat dash-stat--success">
                <div class="dash-stat-icon">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><line x1="12" y1="1" x2="12" y2="23"/><path d="M17 5H9.5a3.5 3.5 0 0 0 0 7h5a3.5 3.5 0 0 1 0 7H6"/></svg>
                </div>
                <div class="dash-stat-body">
                    <div class="dash-stat-label">Total revenue</div>
                    <asp:Label ID="lblRevenue" runat="server" CssClass="dash-stat-value" Text="R 0.00" />
                    <div class="dash-stat-meta">Paid tickets only</div>
                </div>
            </article>

            <article class="dash-stat dash-stat--navy">
                <div class="dash-stat-icon">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><line x1="18" y1="20" x2="18" y2="10"/><line x1="12" y1="20" x2="12" y2="4"/><line x1="6" y1="20" x2="6" y2="14"/></svg>
                </div>
                <div class="dash-stat-body">
                    <div class="dash-stat-label">Average ticket</div>
                    <asp:Label ID="lblAverage" runat="server" CssClass="dash-stat-value" Text="R 0.00" />
                    <div class="dash-stat-meta">Revenue per ticket</div>
                </div>
            </article>

            <article class="dash-stat dash-stat--tickets">
                <div class="dash-stat-icon">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="6" cy="19" r="3"/><circle cx="18" cy="5" r="3"/><path d="M9 19h4a5 5 0 0 0 0-10H9a5 5 0 0 1 0-10h1"/></svg>
                </div>
                <div class="dash-stat-body">
                    <div class="dash-stat-label">Best-selling route</div>
                    <asp:Label ID="lblTopRoute" runat="server" CssClass="dash-stat-value stat-text" Text="&ndash;" />
                    <div class="dash-stat-meta">Most tickets sold</div>
                </div>
            </article>

        </div>

        <!-- ============ CHARTS (every period) ============ -->
        <div class="chart-grid" id="chartGrid">
            <div class="dash-section chart-card">
                <div class="dash-section-head"><h2><asp:Literal ID="litTrendChartTitle" runat="server" Text="Revenue over time" /></h2></div>
                <div class="chart-box"><canvas id="chartTrend" aria-label="Ticket sales over the selected period" role="img"></canvas></div>
            </div>
            <div class="dash-section chart-card">
                <div class="dash-section-head"><h2>Tickets by route</h2></div>
                <div class="chart-box"><canvas id="chartRoute" aria-label="Tickets sold per route" role="img"></canvas></div>
            </div>
        </div>

        <!-- ============ PERIOD BREAKDOWN (multi-day periods only) ============ -->
        <asp:Panel ID="pnlPeriodBreakdown" runat="server" Visible="false" CssClass="dash-section dash-section--table">
            <div class="dash-section-head">
                <h2><asp:Literal ID="litBreakdownHeading" runat="server" Text="Breakdown" /></h2>
            </div>
            <div class="table-card">
                <asp:GridView ID="gvPeriodBreakdown" runat="server"
                    AutoGenerateColumns="False"
                    CssClass="admin-table"
                    GridLines="None"
                    EmptyDataText="No sales recorded for this period.">
                    <Columns>
                        <asp:BoundField DataField="Period" HeaderText="Period" />
                        <asp:BoundField DataField="Tickets" HeaderText="Tickets" />
                        <asp:BoundField DataField="Revenue" HeaderText="Revenue (R)" DataFormatString="{0:N2}" />
                    </Columns>
                </asp:GridView>
            </div>
        </asp:Panel>

        <!-- ============ ROUTE BREAKDOWN (every period) ============ -->
        <div class="dash-section dash-section--table">
            <div class="dash-section-head">
                <h2>Sales by route</h2>
            </div>
            <div class="table-card">
                <asp:GridView ID="gvRouteBreakdown" runat="server"
                    AutoGenerateColumns="False"
                    CssClass="admin-table"
                    GridLines="None"
                    EmptyDataText="No sales recorded for this period.">
                    <Columns>
                        <asp:BoundField DataField="RouteName" HeaderText="Route" />
                        <asp:BoundField DataField="Tickets" HeaderText="Tickets" />
                        <asp:BoundField DataField="Revenue" HeaderText="Revenue (R)" DataFormatString="{0:N2}" />
                    </Columns>
                </asp:GridView>
            </div>
        </div>

        <!-- ============ TICKET DETAIL (single-day periods only) ============ -->
        <asp:Panel ID="pnlTicketDetail" runat="server" CssClass="dash-section dash-section--table">
            <div class="dash-section-head">
                <h2>Individual ticket sales</h2>
            </div>
            <div class="table-card">
                <asp:GridView ID="gvSales" runat="server"
                    AutoGenerateColumns="False"
                    CssClass="admin-table"
                    GridLines="None"
                    EmptyDataText="No tickets sold on this day.">
                    <Columns>
                        <asp:BoundField DataField="TicketReference" HeaderText="Reference" />
                        <asp:BoundField DataField="PassengerName" HeaderText="Passenger" />
                        <asp:BoundField DataField="RouteName" HeaderText="Route" />
                        <asp:BoundField DataField="SeatNumber" HeaderText="Seat" />
                        <asp:BoundField DataField="TicketPrice" HeaderText="Price (R)" DataFormatString="{0:N2}" />
                        <asp:BoundField DataField="PaymentStatus" HeaderText="Payment" />
                        <asp:BoundField DataField="BookingDate" HeaderText="Time" DataFormatString="{0:HH:mm}" />
                    </Columns>
                </asp:GridView>
            </div>
        </asp:Panel>

    </div>

    <%-- Chart data written by the code-behind as JSON, not script, so nothing in
         a route name can execute. Chart.js 4.4.1 is the local copy in
         Scripts/chartjs/ that the Reports screen already uses. --%>
    <script type="application/json" id="salesCharts"><asp:Literal ID="litChartJson" runat="server" Mode="PassThrough" /></script>

    <asp:Literal ID="litChartScript" runat="server" Mode="PassThrough" />
    <script type="text/javascript">
        (function () {
            var grid = document.getElementById('chartGrid');
            var source = document.getElementById('salesCharts');
            if (!grid || !source) return;

            // No Chart.js (file missing): hide the charts; the cards and grids remain.
            if (typeof Chart === 'undefined') { grid.style.display = 'none'; return; }

            var spec;
            try { spec = JSON.parse(source.textContent || '{}'); } catch (e) { grid.style.display = 'none'; return; }

            Chart.defaults.color = '#C8D3E0';
            Chart.defaults.borderColor = 'rgba(255,255,255,0.08)';
            Chart.defaults.font.family = getComputedStyle(document.body).fontFamily;

            function format(def, v) {
                return (def.prefix || '') + Number(v).toLocaleString(undefined, { maximumFractionDigits: 2 });
            }

            function build(canvasId, def) {
                var canvas = document.getElementById(canvasId);
                if (!canvas) return;

                var hasData = def && def.labels && def.labels.length > 0 &&
                    def.data.some(function (v) { return Number(v) !== 0; });
                if (!hasData) {
                    canvas.parentNode.innerHTML = '<div class="chart-empty">No sales recorded for this period.</div>';
                    return;
                }

                var line = def.type === 'line';
                var valueAxis = {
                    beginAtZero: true,
                    title: { display: true, text: def.valueLabel },
                    ticks: {
                        precision: def.prefix ? undefined : 0,
                        callback: function (v) { return format(def, v); }
                    }
                };
                var categoryAxis = { grid: { display: false } };

                new Chart(canvas, {
                    type: def.type,
                    data: {
                        labels: def.labels,
                        datasets: [{
                            label: def.label,
                            data: def.data,
                            backgroundColor: line ? def.color + '33' : def.color,
                            borderColor: def.color,
                            borderWidth: line ? 2 : 0,
                            borderRadius: line ? 0 : 4,
                            fill: line,
                            tension: 0.3,
                            cubicInterpolationMode: 'monotone', // the line never dips below zero
                            pointRadius: line ? 3 : 0
                        }]
                    },
                    options: {
                        responsive: true,
                        maintainAspectRatio: false,
                        indexAxis: def.horizontal ? 'y' : 'x',
                        plugins: {
                            legend: { display: false },
                            tooltip: {
                                callbacks: {
                                    label: function (ctx) {
                                        var v = def.horizontal ? ctx.parsed.x : ctx.parsed.y;
                                        return def.label + ': ' + format(def, v);
                                    }
                                }
                            }
                        },
                        scales: def.horizontal ? { x: valueAxis, y: categoryAxis } : { x: categoryAxis, y: valueAxis }
                    }
                });
            }

            build('chartTrend', spec.trend);
            build('chartRoute', spec.route);
        })();
    </script>

</asp:Content>
