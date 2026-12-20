<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/MaintenanceStaff.Master" AutoEventWireup="true" CodeBehind="DriverReports.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.DriverReports" %>

<%-- Helpers are called from data-binding expressions, which compile into ASP.NET's
     own namespace rather than this page's, so they are imported here as well as
     being written out in full below. Same reason as RepairLogs.aspx. --%>
<%@ Import Namespace="ForteBusDepot.Web" %>

<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Driver Reports
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ToolbarActions" runat="server">
    <a class="btn btn-secondary" href="BusMaintenance.aspx">Log a Job</a>
    <a class="btn btn-secondary" href="Dashboard.aspx">Dashboard</a>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .resolve-panel {
            border: 1px solid var(--warn, #e8b84b);
            border-radius: 10px;
            padding: 16px 18px;
            margin-bottom: 18px;
            background: rgba(232, 184, 75, 0.07);
        }

            .resolve-panel h3 {
                margin: 0 0 4px;
                font-size: 0.95rem;
            }

            .resolve-panel .resolve-sub {
                margin: 0 0 12px;
                font-size: 0.8rem;
                opacity: 0.85;
            }

            .resolve-panel .resolve-actions {
                display: flex;
                gap: 10px;
                margin-top: 12px;
                flex-wrap: wrap;
            }

        .row-actions {
            display: flex;
            gap: 6px;
            flex-wrap: wrap;
        }
    </style>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="MainContent" runat="server">

    <div class="logs-container">

        <asp:Label ID="lblMessage" runat="server" Visible="false"></asp:Label>

        <%-- ============================================================
             RESOLVE PANEL
             Shown only after Resolve is clicked on a row. The note is
             compulsory: it is the entire answer to "how was my issue
             sorted out", so a resolution without one is not accepted.
             ============================================================ --%>
        <asp:Panel ID="pnlResolve" runat="server" Visible="false" CssClass="resolve-panel">
            <asp:HiddenField ID="hfResolveId" runat="server" />

            <h3>Resolve this report</h3>
            <p class="resolve-sub">
                <asp:Literal ID="litResolveSummary" runat="server" />
            </p>

            <label>What was done &mdash; the driver reads this</label>
            <asp:TextBox ID="txtResolutionNotes" runat="server"
                CssClass="input"
                TextMode="MultiLine"
                Rows="3"
                MaxLength="500"
                placeholder="e.g. Front-left brake pads replaced and the bus road-tested. Back in service."></asp:TextBox>

            <div class="resolve-actions">
                <asp:Button ID="btnConfirmResolve" runat="server"
                    Text="Confirm resolution"
                    CssClass="btn"
                    OnClick="btnConfirmResolve_Click" />

                <asp:Button ID="btnCancelResolve" runat="server"
                    Text="Cancel"
                    CssClass="btn btn-secondary"
                    CausesValidation="false"
                    OnClick="btnCancelResolve_Click" />
            </div>
        </asp:Panel>

        <!-- FILTER BAR -->
        <div class="filter-bar">
            <label>Show</label>
            <asp:DropDownList ID="ddlStatusFilter" runat="server" CssClass="input"
                AutoPostBack="true" OnSelectedIndexChanged="ddlStatusFilter_Changed">
                <asp:ListItem Text="Open and in progress" Value="OPEN" Selected="True"></asp:ListItem>
                <asp:ListItem Text="Resolved" Value="RESOLVED"></asp:ListItem>
                <asp:ListItem Text="All reports" Value="ALL"></asp:ListItem>
            </asp:DropDownList>
        </div>

        <div class="dash-section">

            <h2>Mechanical Reports from Drivers
                <span class="count"><asp:Literal ID="litResultCount" runat="server" Text="" /></span>
            </h2>

            <p style="margin: 0 0 14px; font-size: .82rem; opacity: .85;">
                Breakdowns and fuel problems only &mdash; the two types this workshop can act on.
                Delays, accidents and other reports go to the System Administrator.
            </p>

            <asp:GridView ID="gvReports" runat="server"
                AutoGenerateColumns="False"
                GridLines="None"
                CssClass="table"
                DataKeyNames="ReportID"
                ShowHeaderWhenEmpty="true"
                EmptyDataText="Nothing here. No mechanical reports match this filter."
                OnRowCommand="gvReports_RowCommand">

                <Columns>

                    <asp:TemplateField HeaderText="Reported">
                        <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.DateTimeCell(Eval("ReportDate")) %></ItemTemplate>
                    </asp:TemplateField>

                    <asp:BoundField DataField="ReportType" HeaderText="Type" />
                    <asp:BoundField DataField="DriverName" HeaderText="Driver" />

                    <asp:TemplateField HeaderText="Bus">
                        <ItemTemplate>
                            <%# Eval("BusNumber") == null || Eval("BusNumber") is System.DBNull
                                ? "<span class=\"muted-cell\">&mdash;</span>"
                                : System.Web.HttpUtility.HtmlEncode(Eval("BusNumber")) %>
                        </ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Trip">
                        <ItemTemplate><%# ForteBusDepot.Web.DriverReportService.TripCell(Eval("RouteName"), Eval("DepartureDate")) %></ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Description">
                        <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.Excerpt(Eval("Description"), 60) %></ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Status">
                        <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.StatusPill(Eval("Status")) %></ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Resolution">
                        <ItemTemplate><%# ForteBusDepot.Web.DriverReportService.ResolutionCell(Eval("ResolutionNotes"), Eval("ResolvedByName"), Eval("ResolvedAt")) %></ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Actions">
                        <ItemTemplate>
                            <div class="row-actions">

                                <asp:LinkButton ID="btnPickUp" runat="server"
                                    CssClass="btn btn-act btn-act-blue"
                                    Text="Pick up"
                                    CommandName="Acknowledge"
                                    CommandArgument='<%# Eval("ReportID") %>'
                                    CausesValidation="false"
                                    Visible='<%# ForteBusDepot.Web.DriverReportService.IsNew(Eval("Status")) %>'>
                                </asp:LinkButton>

                                <asp:LinkButton ID="btnResolve" runat="server"
                                    CssClass="btn btn-act btn-act-green"
                                    Text="Resolve"
                                    CommandName="StartResolve"
                                    CommandArgument='<%# Eval("ReportID") %>'
                                    CausesValidation="false"
                                    Visible='<%# ForteBusDepot.Web.DriverReportService.IsUnresolved(Eval("Status")) %>'>
                                </asp:LinkButton>

                                <asp:LinkButton ID="btnReopen" runat="server"
                                    CssClass="btn btn-act btn-act-amber"
                                    Text="Reopen"
                                    CommandName="Reopen"
                                    CommandArgument='<%# Eval("ReportID") %>'
                                    CausesValidation="false"
                                    OnClientClick="return confirm('Reopen this report? The resolution note will be cleared.');"
                                    Visible='<%# !ForteBusDepot.Web.DriverReportService.IsUnresolved(Eval("Status")) %>'>
                                </asp:LinkButton>

                            </div>
                        </ItemTemplate>
                    </asp:TemplateField>

                </Columns>

            </asp:GridView>

        </div>

    </div>

</asp:Content>
