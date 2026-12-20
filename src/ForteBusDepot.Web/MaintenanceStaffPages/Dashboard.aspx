<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/MaintenanceStaff.Master" AutoEventWireup="true" CodeBehind="Dashboard.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.Dashboard" %>

<%-- MaintenanceView lives in the ForteBusDepot.Web namespace, but a data-binding
     expression in markup is compiled into ASP.NET's own generated namespace, not
     into this page's, so an unqualified name does not resolve. That is the CS0103
     "The name 'MaintenanceView' does not exist in the current context" error. The
     calls below use the full name, and this import makes the short name work too. --%>
<%@ Import Namespace="ForteBusDepot.Web" %>

<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Maintenance Dashboard
</asp:Content>

<%-- The master exposes a toolbar slot beside the page heading. None of the
     maintenance pages used it, so the toolbar carried a title and nothing else. --%>
<asp:Content ID="Content2" ContentPlaceHolderID="ToolbarActions" runat="server">
    <a class="btn btn-secondary" href="ServicesSchedule.aspx">Service Schedule</a>
    <a class="btn" href="BusMaintenance.aspx">Log a Job</a>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="MainContent" runat="server">

    <div class="dashboard-grid">

        <%-- ============================================================
             HERO - workshop photograph behind a steel wash.
             ============================================================ --%>
        <section class="hero" style="background-image: url('<%= ResolveUrl("~/Images/Hero/maintenance-hero.jpg") %>');">

            <div class="hero-plate">
                <div class="hero-plate-label">Fleet Size</div>
                <div class="hero-plate-value">
                    <asp:Literal ID="litFleetPlate" runat="server" Text="0 buses" /></div>
            </div>

            <div class="hero-body">
                <span class="hero-eyebrow">Forte Bus Depot &middot; Workshop</span>
                <h1 class="hero-title">Safe buses keep our <span>communities moving</span></h1>
                <p class="hero-sub">
                    Everything in the workshop right now &mdash; jobs under way, repairs waiting to start,
                    and the services that are already late.
                </p>
                <div class="hero-actions">
                    <a class="btn" href="BusMaintenance.aspx">Log a Maintenance Job</a>
                    <a class="btn btn-secondary" href="BusCondition.aspx">Record an Inspection</a>
                </div>
            </div>
        </section>

        <%-- ============================================================
             KPI CARDS - same four figures, same queries. The coloured top
             bar comes from the master's nth-child rules, so the order of
             these four cards is what gives each one its colour.
             ============================================================ --%>
        <div class="card-row">

            <div class="dash-card">
                <svg class="card-icon" viewBox="0 0 24 24">
                    <path d="M17 3H7C5.3 3 4 4.3 4 6v10c0 1.3.8 2.4 2 2.8V20c0 .6.4 1 1 1h1c.6 0 1-.4 1-1v-1h6v1c0 .6.4 1 1 1h1c.6 0 1-.4 1-1v-1.2c1.2-.4 2-1.5 2-2.8V6c0-1.7-1.3-3-3-3z" />
                    <circle cx="8" cy="14" r="1" />
                    <circle cx="16" cy="14" r="1" />
                    <line x1="5" y1="9" x2="19" y2="9" />
                </svg>
                <h3>Total Buses</h3>
                <asp:Label ID="lblTotalBuses" runat="server" Text="0"></asp:Label>
                <div class="dash-sub">Vehicles on the depot register</div>
            </div>

            <div class="dash-card">
                <svg class="card-icon" viewBox="0 0 24 24">
                    <path d="M14.7 6.3a1 1 0 000 1.4l1.6 1.6a1 1 0 001.4 0l3-3a8 8 0 01-9.1 10.9L8 21H5v-3l-3.3-3.6a8 8 0 0110.9-9.1l-3 3z" />
                </svg>
                <h3>Active Maintenance</h3>
                <asp:Label ID="lblActiveMaintenance" runat="server" Text="0"></asp:Label>
                <div class="dash-sub">Jobs currently in progress</div>
            </div>

            <div class="dash-card">
                <svg class="card-icon" viewBox="0 0 24 24">
                    <circle cx="12" cy="12" r="9" />
                    <polyline points="12 7 12 12 15.5 14" />
                </svg>
                <h3>Pending Repairs</h3>
                <asp:Label ID="lblPendingRepairs" runat="server" Text="0"></asp:Label>
                <div class="dash-sub">Logged but not yet started</div>
            </div>

            <div class="dash-card">
                <svg class="card-icon" viewBox="0 0 24 24">
                    <path d="M10.3 3.9L1.8 18a2 2 0 001.7 3h16.9a2 2 0 001.7-3L13.7 3.9a2 2 0 00-3.4 0z" />
                    <line x1="12" y1="9" x2="12" y2="13" />
                    <line x1="12" y1="17" x2="12.01" y2="17" />
                </svg>
                <h3>Overdue Services</h3>
                <asp:Label ID="lblOverdue" runat="server" Text="0"></asp:Label>
                <div class="dash-sub">Past their next-service date</div>
            </div>

        </div>

        <%-- ============================================================
             BREAKDOWN ALERTS
             ============================================================ --%>
        <div class="dash-section">

            <h2>Recent Driver Reports
                <span class="count">
                    <asp:Literal ID="litBreakdownCount" runat="server" Text="" /></span>
            </h2>

            <p style="margin: 0 0 14px; font-size: .82rem; opacity: .85;">
                Breakdowns and fuel problems, newest first, unresolved at the top.
                <a href="DriverReports.aspx">Open the full queue</a> to pick one up or resolve it.
            </p>

            <asp:GridView ID="gvBreakdowns" runat="server"
                AutoGenerateColumns="False"
                GridLines="None"
                CssClass="table"
                EmptyDataText="No mechanical faults have been reported. Good news.">

                <Columns>
                    <asp:BoundField DataField="BusNumber" HeaderText="Bus" />
                    <asp:BoundField DataField="ReportType" HeaderText="Type" />

                    <asp:TemplateField HeaderText="Description">
                        <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.Excerpt(Eval("Description"), 70) %></ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Reported">
                        <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.DateTimeCell(Eval("ReportDate")) %></ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Status">
                        <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.StatusPill(Eval("Status")) %></ItemTemplate>
                    </asp:TemplateField>
                </Columns>

            </asp:GridView>

        </div>

        <%-- ============================================================
             UPCOMING SERVICES
             ============================================================ --%>
        <div class="dash-section">

            <h2>Upcoming Services
                <span class="count">
                    <asp:Literal ID="litServiceCount" runat="server" Text="" /></span>
            </h2>

            <asp:GridView ID="gvServices" runat="server"
                AutoGenerateColumns="False"
                GridLines="None"
                CssClass="table"
                EmptyDataText="Nothing is due. Every bus is inside its service interval.">

                <Columns>
                    <asp:BoundField DataField="BusNumber" HeaderText="Bus" />
                    <asp:BoundField DataField="MaintenanceType" HeaderText="Type" />

                    <asp:TemplateField HeaderText="Next Service">
                        <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.DateCell(Eval("NextServiceDate")) %></ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Due">
                        <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.DueLabel(Eval("NextServiceDate"), Eval("Status"), Eval("IsCurrent")) %></ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Status">
                        <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.StatusPill(Eval("Status")) %></ItemTemplate>
                    </asp:TemplateField>
                </Columns>

            </asp:GridView>

        </div>

    </div>

</asp:Content>
