<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/DepotManager.Master" AutoEventWireup="true" CodeBehind="IssueReports.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.IssueReports" %>
<%@ Import Namespace="ForteBusDepot.Web" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        /* MaintenanceView renders status pills with .pill; the maintenance master
           defines those classes and this one does not, so they are defined here. */
        .pill {
            display: inline-block;
            padding: 3px 10px;
            border-radius: 999px;
            font-size: .72rem;
            font-weight: 700;
            letter-spacing: .02em;
            white-space: nowrap;
        }

        .pill-ok { background: rgba(46,184,122,.16); color: #6ee7a0; border: 1px solid rgba(110,231,160,.35); }
        .pill-warn { background: rgba(232,184,75,.14); color: #e8b84b; border: 1px solid rgba(232,184,75,.35); }
        .pill-crit { background: rgba(248,113,113,.14); color: #f87171; border: 1px solid rgba(248,113,113,.35); }
        .pill-muted { background: rgba(148,163,184,.12); color: var(--text3, #94a3b8); border: 1px solid rgba(148,163,184,.3); }


        .filter-row {
            display: flex;
            gap: 18px;
            align-items: flex-end;
            flex-wrap: wrap;
            margin-bottom: 18px;
        }

            .filter-row .form-group { margin: 0; min-width: 200px; }

        .resolve-panel {
            border: 1px solid rgba(232,160,32,0.55);
            border-radius: 10px;
            padding: 16px 18px;
            margin-bottom: 18px;
            background: rgba(232,160,32,0.07);
        }

            .resolve-panel h3 { margin: 0 0 4px; font-size: 0.95rem; }
            .resolve-panel .resolve-sub { margin: 0 0 12px; font-size: 0.8rem; opacity: 0.85; }
            .resolve-panel .resolve-actions { display: flex; gap: 10px; margin-top: 12px; flex-wrap: wrap; }

        .row-actions { display: flex; gap: 6px; flex-wrap: wrap; }
        .muted-note { font-size: .78rem; opacity: .7; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <!-- PAGE HEADER -->
    <div class="page-header">
        <div>
            <div class="page-title">DRIVER ISSUE REPORTS</div>
            <div class="page-subtitle">
                EVERY ISSUE REPORTED FROM THE ROAD. YOU RESOLVE DELAYS, ACCIDENTS AND OTHER REPORTS; MAINTENANCE STAFF RESOLVE BREAKDOWNS AND FUEL PROBLEMS.
            </div>
        </div>
    </div>

    <asp:Panel ID="pnlSuccess" runat="server" Visible="false" CssClass="msg-success">
        <asp:Label ID="lblMessage" runat="server"></asp:Label>
    </asp:Panel>

    <%-- Operations pass (October 2026): mechanical reports (Breakdown, Fuel Problem)
         are picked up and resolved by Maintenance Staff on
         MaintenanceStaffPages/DriverReports.aspx and are view-only here.
         November 2026: the System Administrator picks up, resolves and reopens the
         operational reports (Delay, Accident, Other), which nobody else can act on. --%>

    <%-- RESOLVE PANEL - shown only after Resolve is selected on a row. The note is
         compulsory: it is what the driver reads under "What the depot did". --%>
    <asp:Panel ID="pnlResolve" runat="server" Visible="false" CssClass="resolve-panel">
        <asp:HiddenField ID="hfResolveId" runat="server" />

        <h3>Resolve this report</h3>
        <p class="resolve-sub">
            <asp:Literal ID="litResolveSummary" runat="server" />
        </p>

        <label class="form-label">WHAT WAS DONE &mdash; THE DRIVER READS THIS</label>
        <asp:TextBox ID="txtResolutionNotes" runat="server"
            CssClass="form-control"
            TextMode="MultiLine"
            Rows="3"
            MaxLength="500"
            placeholder="e.g. Passengers informed of the 30-minute delay; the trip continued once the road reopened."></asp:TextBox>

        <div class="resolve-actions">
            <asp:Button ID="btnConfirmResolve" runat="server"
                Text="Confirm resolution"
                CssClass="btn btn-primary"
                OnClick="btnConfirmResolve_Click" />

            <asp:Button ID="btnCancelResolve" runat="server"
                Text="Cancel"
                CssClass="btn btn-act btn-clear"
                CausesValidation="false"
                OnClick="btnCancelResolve_Click" />
        </div>
    </asp:Panel>

    <div class="card">

        <div class="card-title">
            <i class="ti ti-alert-triangle"></i>
            REPORTED ISSUES
            <span style="margin-left:10px; font-weight:400; opacity:.75;">
                <asp:Literal ID="litResultCount" runat="server" Text="" /></span>
        </div>

        <!-- FILTERS -->
        <div class="filter-row">

            <div class="form-group">
                <label class="form-label">SHOW</label>
                <asp:DropDownList ID="ddlStatusFilter" runat="server" CssClass="form-control"
                    AutoPostBack="true" OnSelectedIndexChanged="ddlStatusFilter_Changed">
                    <asp:ListItem Text="Open and in progress" Value="OPEN" Selected="True"></asp:ListItem>
                    <asp:ListItem Text="Resolved" Value="RESOLVED"></asp:ListItem>
                    <asp:ListItem Text="All reports" Value="ALL"></asp:ListItem>
                </asp:DropDownList>
            </div>

            <div class="form-group">
                <label class="form-label">TYPE</label>
                <asp:DropDownList ID="ddlTypeFilter" runat="server" CssClass="form-control"
                    AutoPostBack="true" OnSelectedIndexChanged="ddlStatusFilter_Changed">
                    <asp:ListItem Text="All types" Value="ALL" Selected="True"></asp:ListItem>
                    <asp:ListItem Text="Operational (delay, accident, other)" Value="OPERATIONAL"></asp:ListItem>
                    <asp:ListItem Text="Mechanical (breakdown, fuel)" Value="MECHANICAL"></asp:ListItem>
                </asp:DropDownList>
            </div>

        </div>

        <asp:GridView ID="gvReports" runat="server"
            AutoGenerateColumns="False"
            GridLines="None"
            CssClass="tbl"
            DataKeyNames="ReportID"
            ShowHeaderWhenEmpty="true"
            EmptyDataText="No reports match this filter."
            OnRowCommand="gvReports_RowCommand">

            <Columns>

                <asp:TemplateField HeaderText="REPORTED">
                    <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.DateTimeCell(Eval("ReportDate")) %></ItemTemplate>
                </asp:TemplateField>

                <asp:BoundField DataField="ReportType" HeaderText="TYPE" />
                <asp:BoundField DataField="DriverName" HeaderText="DRIVER" />

                <asp:TemplateField HeaderText="TRIP">
                    <ItemTemplate><%# ForteBusDepot.Web.DriverReportService.TripCell(Eval("RouteName"), Eval("DepartureDate")) %></ItemTemplate>
                </asp:TemplateField>

                <asp:TemplateField HeaderText="DESCRIPTION">
                    <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.Excerpt(Eval("Description"), 60) %></ItemTemplate>
                </asp:TemplateField>

                <asp:TemplateField HeaderText="STATUS">
                    <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.StatusPill(Eval("Status")) %></ItemTemplate>
                </asp:TemplateField>

                <asp:TemplateField HeaderText="RESOLUTION">
                    <ItemTemplate><%# ForteBusDepot.Web.DriverReportService.ResolutionCell(Eval("ResolutionNotes"), Eval("ResolvedByName"), Eval("ResolvedAt")) %></ItemTemplate>
                </asp:TemplateField>

                <asp:TemplateField HeaderText="ACTIONS">
                    <ItemTemplate>
                        <div class="row-actions">

                            <asp:LinkButton ID="btnPickUp" runat="server"
                                CssClass="btn btn-act btn-edit"
                                Text="Pick up"
                                CommandName="Acknowledge"
                                CommandArgument='<%# Eval("ReportID") %>'
                                CausesValidation="false"
                                Visible='<%# ForteBusDepot.Web.DriverReportService.IsOperational(Eval("ReportType")) && ForteBusDepot.Web.DriverReportService.IsNew(Eval("Status")) %>'>
                            </asp:LinkButton>

                            <asp:LinkButton ID="btnResolve" runat="server"
                                CssClass="btn btn-act btn-restore"
                                Text="Resolve"
                                CommandName="StartResolve"
                                CommandArgument='<%# Eval("ReportID") %>'
                                CausesValidation="false"
                                Visible='<%# ForteBusDepot.Web.DriverReportService.IsOperational(Eval("ReportType")) && ForteBusDepot.Web.DriverReportService.IsUnresolved(Eval("Status")) %>'>
                            </asp:LinkButton>

                            <asp:LinkButton ID="btnReopen" runat="server"
                                CssClass="btn btn-act btn-clear"
                                Text="Reopen"
                                CommandName="Reopen"
                                CommandArgument='<%# Eval("ReportID") %>'
                                CausesValidation="false"
                                OnClientClick="return confirm('Reopen this report? The resolution note will be cleared.');"
                                Visible='<%# ForteBusDepot.Web.DriverReportService.IsOperational(Eval("ReportType")) && !ForteBusDepot.Web.DriverReportService.IsUnresolved(Eval("Status")) %>'>
                            </asp:LinkButton>

                            <asp:Label ID="lblMaintenanceOwned" runat="server"
                                CssClass="muted-note"
                                Text="Maintenance Staff"
                                Visible='<%# !ForteBusDepot.Web.DriverReportService.IsOperational(Eval("ReportType")) %>'>
                            </asp:Label>

                        </div>
                    </ItemTemplate>
                </asp:TemplateField>

            </Columns>

        </asp:GridView>

    </div>

</asp:Content>
