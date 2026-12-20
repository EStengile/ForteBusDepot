<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/Admin.Master" AutoEventWireup="true" CodeBehind="GenerateReports.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.GenerateReports" %>
<%--
    Generate Reports - the System Administrator's reporting hub (v1.0 Part 3.4).

    OPERATIONS PASS (October 2026): rebuilt for "more appealing and informative in a
    visual sense". Moved into the Admin.Master shell like the other admin screens.
    Every report now has headline figures, two charts and a readable table, the
    period is a preset rather than two typed dates (Addendum A section A1), and the
    table exports to CSV or prints.

    Charts use Chart.js 4.4.1 (MIT), hosted locally in Scripts/chartjs/ so the page
    works without internet (Addendum A sections A7 and A8). If the script is missing,
    the chart panels are hidden and the figures and table still show.
--%>

<asp:Content ID="ctPageTitle" ContentPlaceHolderID="PageTitle" runat="server">
    Reports
</asp:Content>

<asp:Content ID="ctHead" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .report-page .report-filters {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(210px, 1fr));
            gap: 14px 18px;
            align-items: end;
        }
        .report-page .report-filters label {
            display: block;
            font-size: 11px;
            text-transform: uppercase;
            letter-spacing: .08em;
            color: var(--muted);
            margin-bottom: 6px;
        }
        .report-page .custom-range { display: contents; }

        .report-page .report-heading {
            display: flex;
            flex-wrap: wrap;
            align-items: baseline;
            justify-content: space-between;
            gap: 8px 18px;
            margin: 6px 0 18px;
        }
        .report-page .report-heading h2 { font-family: var(--display); font-size: 1.35rem; color: var(--white); }
        .report-page .report-period { color: var(--muted); font-size: .9rem; }
        .report-page .report-blurb { color: var(--grey-200); font-size: .9rem; margin: -8px 0 20px; max-width: 820px; line-height: 1.55; }

        .report-page .dash-stat-value--text { font-size: 1.35rem; }

        .report-page .chart-grid {
            display: grid;
            grid-template-columns: minmax(0, 1.65fr) minmax(0, 1fr);
            gap: 20px;
            margin-bottom: 20px;
        }
        @media (max-width: 1100px) { .report-page .chart-grid { grid-template-columns: 1fr; } }
        .report-page .chart-card { margin-bottom: 0; }
        .report-page .chart-box { position: relative; height: 300px; }
        .report-page .chart-empty { color: var(--muted); font-size: .9rem; padding: 40px 0; text-align: center; }

        .report-page .num { text-align: right; white-space: nowrap; }
        .report-page .table-note { color: var(--muted); font-size: 12px; margin: -6px 0 12px; }

        .report-page .msg-error {
            display: block;
            margin: 0 0 20px;
            padding: 10px 14px;
            border-radius: 8px;
            font-size: 13px;
            background: rgba(231,76,60,.12);
            border: 1px solid rgba(231,76,60,.4);
            color: #ffb4b4;
        }

        @media print {
            .admin-sidebar, .admin-header, .admin-footer, .sidebar-backdrop,
            .report-page .report-filter-section, .header-page-actions { display: none !important; }
            .admin-main { margin: 0 !important; padding: 0 !important; }
            body, .page-content { background: #fff !important; color: #111 !important; }
            .report-page .dash-section, .report-page .dash-stat, .report-page .table-card {
                background: #fff !important; box-shadow: none !important; border: 1px solid #ccc !important;
            }
            .report-page .report-heading h2, .report-page .dash-section-head h2,
            .report-page .dash-stat-value, .report-page .admin-table td { color: #111 !important; }
            .report-page .chart-grid { grid-template-columns: 1fr 1fr; }
            .report-page .chart-box { height: 240px; }
        }
    </style>
</asp:Content>

<asp:Content ID="ctActions" ContentPlaceHolderID="PageActions" runat="server">
    <asp:Button ID="btnExport" runat="server"
        Text="Export CSV"
        CssClass="btn btn-ghost"
        CausesValidation="false"
        OnClick="btnExport_Click" />
    <button type="button" class="btn btn-primary" onclick="window.print();">Print</button>
</asp:Content>

<asp:Content ID="ctMain" ContentPlaceHolderID="MainContent" runat="server">

    <div class="dashboard-container dashboard-home report-page">

        <div class="admin-page-head">
            <div class="admin-page-title-row">
                <div class="admin-page-icon" aria-hidden="true">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <line x1="18" y1="20" x2="18" y2="10"/><line x1="12" y1="20" x2="12" y2="4"/><line x1="6" y1="20" x2="6" y2="14"/>
                    </svg>
                </div>
                <div class="admin-page-title-text">
                    <h1>Reports</h1>
                </div>
            </div>
            <span class="admin-page-divider" aria-hidden="true"></span>
        </div>

        <asp:Label ID="lblMessage" runat="server" CssClass="msg-error" Visible="false"></asp:Label>

        <!-- FILTERS: report and period. Changing either runs the report. -->
        <div class="dash-section report-filter-section">
            <div class="report-filters">

                <div>
                    <asp:Label runat="server" AssociatedControlID="ddlReportType" Text="Report" />
                    <asp:DropDownList ID="ddlReportType" runat="server" CssClass="admin-input"
                        AutoPostBack="true" OnSelectedIndexChanged="Filter_Changed">
                        <asp:ListItem Text="Fleet utilisation" Value="FLEET" />
                        <asp:ListItem Text="Driver performance" Value="DRIVER" />
                        <asp:ListItem Text="Route activity and revenue" Value="ROUTE" />
                        <asp:ListItem Text="Schedule summary" Value="SCHEDULE" />
                        <asp:ListItem Text="Maintenance and cost" Value="MAINTENANCE" />
                        <asp:ListItem Text="Fuel use and efficiency" Value="FUEL" />
                        <asp:ListItem Text="Operating profit" Value="PROFIT" />
                        <asp:ListItem Text="Fleet condition (inspections)" Value="CONDITION" />
                    </asp:DropDownList>
                </div>

                <div>
                    <asp:Label runat="server" AssociatedControlID="ddlPeriod" Text="Period" />
                    <asp:DropDownList ID="ddlPeriod" runat="server" CssClass="admin-input"
                        AutoPostBack="true" OnSelectedIndexChanged="Filter_Changed">
                        <asp:ListItem Text="Today" Value="TODAY" />
                        <asp:ListItem Text="This week" Value="WEEK" />
                        <asp:ListItem Text="This month" Value="MONTH" />
                        <asp:ListItem Text="Last 30 days" Value="LAST30" Selected="True" />
                        <asp:ListItem Text="Last 90 days" Value="LAST90" />
                        <asp:ListItem Text="Custom range" Value="CUSTOM" />
                    </asp:DropDownList>
                </div>

                <%-- Custom range: behind a disclosure, as Addendum A section A1 asks. --%>
                <asp:Panel ID="pnlCustom" runat="server" CssClass="custom-range" Visible="false">
                    <div>
                        <asp:Label runat="server" AssociatedControlID="txtFromDate" Text="From" />
                        <asp:TextBox ID="txtFromDate" runat="server" TextMode="Date" CssClass="admin-input" />
                    </div>
                    <div>
                        <asp:Label runat="server" AssociatedControlID="txtToDate" Text="To" />
                        <asp:TextBox ID="txtToDate" runat="server" TextMode="Date" CssClass="admin-input" />
                    </div>
                    <div>
                        <asp:Button ID="btnApply" runat="server" Text="Apply range"
                            CssClass="btn-create-user" OnClick="Filter_Changed" />
                    </div>
                </asp:Panel>

            </div>
        </div>

        <!-- HEADING -->
        <div class="report-heading">
            <h2><asp:Literal ID="litReportTitle" runat="server" /></h2>
            <span class="report-period"><asp:Literal ID="litPeriod" runat="server" /></span>
        </div>
        <p class="report-blurb"><asp:Literal ID="litBlurb" runat="server" /></p>

        <!-- HEADLINE FIGURES -->
        <div class="card-row">
            <article class="dash-stat dash-stat--accent">
                <div class="dash-stat-body">
                    <div class="dash-stat-label"><asp:Literal ID="litKpi1Label" runat="server" /></div>
                    <asp:Label ID="lblKpi1" runat="server" CssClass="dash-stat-value" />
                    <div class="dash-stat-meta"><asp:Literal ID="litKpi1Meta" runat="server" /></div>
                </div>
            </article>
            <article class="dash-stat dash-stat--navy">
                <div class="dash-stat-body">
                    <div class="dash-stat-label"><asp:Literal ID="litKpi2Label" runat="server" /></div>
                    <asp:Label ID="lblKpi2" runat="server" CssClass="dash-stat-value" />
                    <div class="dash-stat-meta"><asp:Literal ID="litKpi2Meta" runat="server" /></div>
                </div>
            </article>
            <article class="dash-stat dash-stat--success">
                <div class="dash-stat-body">
                    <div class="dash-stat-label"><asp:Literal ID="litKpi3Label" runat="server" /></div>
                    <asp:Label ID="lblKpi3" runat="server" CssClass="dash-stat-value" />
                    <div class="dash-stat-meta"><asp:Literal ID="litKpi3Meta" runat="server" /></div>
                </div>
            </article>
            <article class="dash-stat dash-stat--tickets">
                <div class="dash-stat-body">
                    <div class="dash-stat-label"><asp:Literal ID="litKpi4Label" runat="server" /></div>
                    <asp:Label ID="lblKpi4" runat="server" CssClass="dash-stat-value" />
                    <div class="dash-stat-meta"><asp:Literal ID="litKpi4Meta" runat="server" /></div>
                </div>
            </article>
        </div>

        <!-- CHARTS -->
        <div class="chart-grid" id="chartGrid">
            <div class="dash-section chart-card">
                <div class="dash-section-head"><h2><asp:Literal ID="litMainChartTitle" runat="server" /></h2></div>
                <div class="chart-box"><canvas id="chartMain" aria-label="Main report chart" role="img"></canvas></div>
            </div>
            <div class="dash-section chart-card">
                <div class="dash-section-head"><h2><asp:Literal ID="litSideChartTitle" runat="server" /></h2></div>
                <div class="chart-box"><canvas id="chartSide" aria-label="Second report chart" role="img"></canvas></div>
            </div>
        </div>

        <!-- TABLE -->
        <div class="dash-section dash-section--table">
            <div class="dash-section-head">
                <h2><asp:Literal ID="litTableTitle" runat="server" Text="Detail" /></h2>
                <span class="tag"><asp:Literal ID="litRowCount" runat="server" /></span>
            </div>
            <p class="table-note"><asp:Literal ID="litTableNote" runat="server" /></p>

            <div class="table-card">
                <asp:GridView ID="gvReport" runat="server"
                    CssClass="admin-table"
                    AutoGenerateColumns="True"
                    GridLines="None"
                    ShowHeaderWhenEmpty="true"
                    EmptyDataText="Nothing to report for this period."
                    OnRowDataBound="gvReport_RowDataBound" />
            </div>
        </div>

    </div>

    <%-- Chart definitions written by the code-behind. JSON, not script, so nothing
         in a route or bus name can execute. --%>
    <script type="application/json" id="reportCharts"><asp:Literal ID="litChartJson" runat="server" Mode="PassThrough" /></script>

    <asp:Literal ID="litChartScript" runat="server" Mode="PassThrough" />
    <script type="text/javascript">
        (function () {
            var grid = document.getElementById('chartGrid');
            var source = document.getElementById('reportCharts');
            if (!grid || !source) return;

            // No Chart.js (file missing): hide the panels; figures and table remain.
            if (typeof Chart === 'undefined') { grid.style.display = 'none'; return; }

            var spec;
            try { spec = JSON.parse(source.textContent || '{}'); } catch (e) { grid.style.display = 'none'; return; }

            var palette = ['#E8A020', '#1EC8BC', '#5B8DEF', '#2EB87A', '#E74C3C', '#A78BFA', '#F472B6', '#94A3B8'];

            Chart.defaults.color = '#C8D3E0';
            Chart.defaults.borderColor = 'rgba(255,255,255,0.08)';
            Chart.defaults.font.family = getComputedStyle(document.body).fontFamily;

            function money(prefix, v) {
                return (prefix || '') + Number(v).toLocaleString(undefined, { maximumFractionDigits: 2 });
            }

            function build(canvasId, def) {
                var canvas = document.getElementById(canvasId);
                if (!canvas) return;
                var box = canvas.parentNode;

                var hasData = def && def.labels && def.labels.length > 0 &&
                    def.datasets.some(function (d) { return d.data.some(function (v) { return Number(v) !== 0; }); });
                if (!hasData) {
                    box.innerHTML = '<div class="chart-empty">No data for this period.</div>';
                    return;
                }

                var round = def.type === 'doughnut';
                var datasets = def.datasets.map(function (d, i) {
                    var colour = d.color || palette[i % palette.length];
                    return {
                        label: d.label,
                        data: d.data,
                        backgroundColor: round ? def.labels.map(function (_, j) { return palette[j % palette.length]; })
                                               : (def.type === 'line' ? colour + '33' : colour),
                        borderColor: round ? '#0b1628' : colour,
                        borderWidth: round ? 2 : (def.type === 'line' ? 2 : 0),
                        borderRadius: def.type === 'bar' ? 4 : 0,
                        fill: def.type === 'line',
                        tension: 0.3,
                        pointRadius: def.type === 'line' ? 3 : 0
                    };
                });

                var options = {
                    responsive: true,
                    maintainAspectRatio: false,
                    plugins: {
                        legend: { display: round || datasets.length > 1, position: 'bottom' },
                        tooltip: {
                            callbacks: {
                                label: function (ctx) {
                                    var v = round ? ctx.parsed : (def.horizontal ? ctx.parsed.x : ctx.parsed.y);
                                    return (ctx.dataset.label ? ctx.dataset.label + ': ' : '') + money(def.prefix, v) + (def.suffix || '');
                                }
                            }
                        }
                    }
                };

                if (!round) {
                    // Counts get whole-number ticks; money and km/l keep their decimals.
                    var wholeNumbers = def.datasets.every(function (d) {
                        return d.data.every(function (v) { return Number(v) % 1 === 0; });
                    });
                    var valueAxis = {
                        beginAtZero: true,
                        stacked: !!def.stacked,
                        title: { display: !!def.valueLabel, text: def.valueLabel || '' },
                        ticks: {
                            precision: wholeNumbers ? 0 : undefined,
                            callback: function (v) { return money(def.prefix, v) + (def.suffix || ''); }
                        }
                    };
                    var categoryAxis = { stacked: !!def.stacked, grid: { display: false } };
                    options.indexAxis = def.horizontal ? 'y' : 'x';
                    options.scales = def.horizontal ? { x: valueAxis, y: categoryAxis } : { x: categoryAxis, y: valueAxis };
                } else {
                    options.cutout = '62%';
                }

                new Chart(canvas, { type: def.type, data: { labels: def.labels, datasets: datasets }, options: options });
            }

            build('chartMain', spec.main);
            build('chartSide', spec.side);
        })();
    </script>

</asp:Content>
