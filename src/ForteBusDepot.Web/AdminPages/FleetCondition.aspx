<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/Admin.Master" AutoEventWireup="true" CodeBehind="FleetCondition.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.FleetCondition" %>
<%@ Import Namespace="ForteBusDepot.Web" %>

<%--
    Fleet Condition - the administrator's view of what Maintenance Staff inspect.
    Read-only on purpose: the workshop records inspections (Bus Condition), the
    administrator sees the result and decides what to do about the bus.
--%>

<asp:Content ID="ctPageTitle" ContentPlaceHolderID="PageTitle" runat="server">
    Fleet Condition
</asp:Content>

<asp:Content ID="ctHead" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        /* MaintenanceView and MaintenanceChecklist render .pill / .muted-cell, which
           Admin.Master does not define. Mapped onto the admin badge colours here. */
        .fleet-page .pill {
            display: inline-block;
            padding: 3px 10px;
            border-radius: 999px;
            font-size: 11px;
            font-weight: 600;
            white-space: nowrap;
        }
        .fleet-page .pill-ok    { background: rgba(26,122,74,.25);   color: #6ee7a0;      border: 1px solid rgba(110,231,160,.35); }
        .fleet-page .pill-warn  { background: rgba(251,191,36,.12);  color: var(--warn);  border: 1px solid rgba(251,191,36,.35); }
        .fleet-page .pill-crit  { background: rgba(248,113,113,.14); color: #ff9b9b;      border: 1px solid rgba(248,113,113,.4); }
        .fleet-page .pill-muted { background: rgba(148,163,184,.12); color: var(--muted); border: 1px solid var(--border); }
        .fleet-page .muted-cell { color: var(--muted); }
        .fleet-page .sub-line { display: block; font-size: 11px; color: var(--muted); margin-top: 3px; }
        .fleet-page .num { text-align: right; white-space: nowrap; }

        .fleet-page .detail-head {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            gap: 12px;
            margin-bottom: 14px;
            color: var(--grey-100);
        }
        .fleet-page .detail-notes {
            margin: 0 0 14px;
            padding: 10px 14px;
            border-left: 3px solid var(--accent);
            background: rgba(255,255,255,.04);
            border-radius: 4px;
            color: var(--grey-100);
            font-size: 13px;
        }
        .fleet-page .filter-inline { display: flex; align-items: center; gap: 10px; }
        .fleet-page .filter-inline label { font-size: 11px; text-transform: uppercase; letter-spacing: .08em; color: var(--muted); }
        .fleet-page .filter-inline .admin-input { min-width: 180px; }
        .fleet-page .stat-text { font-size: 1.35rem; }
    </style>
</asp:Content>

<asp:Content ID="ctMain" ContentPlaceHolderID="MainContent" runat="server">

    <div class="dashboard-container dashboard-home fleet-page">

        <div class="admin-page-head">
            <div class="admin-page-title-row">
                <div class="admin-page-icon" aria-hidden="true">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <path d="M22 11.08V12a10 10 0 1 1-5.93-9.14"/>
                        <polyline points="22 4 12 14.01 9 11.01"/>
                    </svg>
                </div>
                <div class="admin-page-title-text">
                    <h1>Fleet condition</h1>
                </div>
            </div>
            <span class="admin-page-divider" aria-hidden="true"></span>
        </div>

        <asp:Label ID="lblMessage" runat="server" CssClass="admin-msg admin-msg--warn" Visible="false"></asp:Label>

        <!-- STATS -->
        <div class="card-row">

            <article class="dash-stat dash-stat--success">
                <div class="dash-stat-icon">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M22 11.08V12a10 10 0 1 1-5.93-9.14"/><polyline points="22 4 12 14.01 9 11.01"/></svg>
                </div>
                <div class="dash-stat-body">
                    <div class="dash-stat-label">Inspected in 30 days</div>
                    <asp:Label ID="lblInspected" runat="server" CssClass="dash-stat-value" Text="0" />
                    <div class="dash-stat-meta"><asp:Literal ID="litInspectedMeta" runat="server" Text="-" /></div>
                </div>
            </article>

            <article class="dash-stat dash-stat--accent">
                <div class="dash-stat-icon">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"/><line x1="12" y1="9" x2="12" y2="13"/><line x1="12" y1="17" x2="12.01" y2="17"/></svg>
                </div>
                <div class="dash-stat-body">
                    <div class="dash-stat-label">Unroadworthy</div>
                    <asp:Label ID="lblUnroadworthy" runat="server" CssClass="dash-stat-value" Text="0" />
                    <div class="dash-stat-meta">A critical item failed at the last inspection</div>
                </div>
            </article>

            <article class="dash-stat dash-stat--navy">
                <div class="dash-stat-icon">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M14.7 6.3a1 1 0 0 0 0 1.4l1.6 1.6a1 1 0 0 0 1.4 0l3-3a8 8 0 0 1-9.1 10.9L8 21H5v-3l-3.3-3.6a8 8 0 0 1 10.9-9.1l-3 3z"/></svg>
                </div>
                <div class="dash-stat-body">
                    <div class="dash-stat-label">Poor or fair</div>
                    <asp:Label ID="lblDegraded" runat="server" CssClass="dash-stat-value" Text="0" />
                    <div class="dash-stat-meta">Roadworthy, with faults to fix</div>
                </div>
            </article>

            <article class="dash-stat dash-stat--tickets">
                <div class="dash-stat-icon">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"/><path d="M12 6v6l4 2"/></svg>
                </div>
                <div class="dash-stat-body">
                    <div class="dash-stat-label">Inspection overdue</div>
                    <asp:Label ID="lblOverdue" runat="server" CssClass="dash-stat-value" Text="0" />
                    <div class="dash-stat-meta">Not inspected in the last 30 days</div>
                </div>
            </article>

        </div>

        <!-- CHECKLIST DETAIL (opened from either table) -->
        <asp:Panel ID="pnlDetail" runat="server" CssClass="dash-section dash-section--table" Visible="false">

            <div class="dash-section-head">
                <h2><asp:Literal ID="litDetailTitle" runat="server" /></h2>
                <asp:LinkButton ID="btnCloseDetail" runat="server" CssClass="btn-table btn-table--primary"
                    CausesValidation="false" OnClick="btnCloseDetail_Click" Text="Close" />
            </div>

            <div class="detail-head">
                <asp:Literal ID="litDetailRating" runat="server" />
                <asp:Literal ID="litDetailSummary" runat="server" />
            </div>

            <asp:Literal ID="litDetailNotes" runat="server" />

            <div class="table-card">
                <asp:GridView ID="gvChecklist" runat="server"
                    CssClass="admin-table"
                    AutoGenerateColumns="False"
                    GridLines="None"
                    ShowHeaderWhenEmpty="true"
                    EmptyDataText="This inspection was recorded before the checklist existed, so it has no item results.">
                    <Columns>
                        <asp:TemplateField HeaderText="Check">
                            <ItemTemplate>
                                <%# Server.HtmlEncode(Convert.ToString(Eval("ItemName"))) %>
                                <%# ForteBusDepot.Web.MaintenanceChecklist.IsCritical(Convert.ToString(Eval("ItemName"))) ? "<span class=\"sub-line\">critical</span>" : "" %>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Result">
                            <ItemTemplate><%# ForteBusDepot.Web.MaintenanceChecklist.ResultPill(Eval("Result")) %></ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="What is wrong">
                            <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.Excerpt(Eval("Note"), 120) %></ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>

        </asp:Panel>

        <!-- LATEST CONDITION PER BUS -->
        <div class="dash-section dash-section--table">

            <div class="dash-section-head">
                <h2>Latest condition per bus</h2>
                <span class="tag">Worst first</span>
            </div>

            <div class="table-card">
                <asp:GridView ID="gvFleet" runat="server"
                    CssClass="admin-table"
                    AutoGenerateColumns="False"
                    GridLines="None"
                    ShowHeaderWhenEmpty="true"
                    EmptyDataText="No buses are registered."
                    OnRowCommand="Inspection_RowCommand">
                    <Columns>
                        <asp:TemplateField HeaderText="Bus">
                            <ItemTemplate>
                                <%# Server.HtmlEncode(Convert.ToString(Eval("BusNumber"))) %>
                                <span class="sub-line"><%# Server.HtmlEncode(Convert.ToString(Eval("Model"))) %></span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Condition">
                            <ItemTemplate><%# ConditionCell(Eval("ConditionRating"), Eval("MaintenanceID")) %></ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Last inspected">
                            <ItemTemplate><%# InspectedCell(Eval("MaintenanceDate")) %></ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Failed items">
                            <ItemTemplate><%# ForteBusDepot.Web.MaintenanceChecklist.FailedCell(Eval("FailedItems"), Eval("ChecklistCount")) %></ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Open jobs" HeaderStyle-CssClass="num" ItemStyle-CssClass="num">
                            <ItemTemplate><%# Eval("OpenJobs") %></ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="">
                            <ItemTemplate>
                                <asp:LinkButton ID="btnView" runat="server"
                                    Text="View checklist"
                                    CssClass="btn-table btn-table--edit"
                                    CausesValidation="false"
                                    CommandName="ViewInspection"
                                    CommandArgument='<%# Eval("MaintenanceID") %>'
                                    Visible='<%# Eval("MaintenanceID") != DBNull.Value %>' />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>

        </div>

        <!-- INSPECTION HISTORY -->
        <div class="dash-section dash-section--table">

            <div class="dash-section-head">
                <h2>Inspection history</h2>
                <div class="filter-inline">
                    <asp:Label runat="server" AssociatedControlID="ddlBusFilter" Text="Bus" />
                    <asp:DropDownList ID="ddlBusFilter" runat="server" CssClass="admin-input"
                        AutoPostBack="true" OnSelectedIndexChanged="ddlBusFilter_SelectedIndexChanged" />
                </div>
            </div>

            <div class="table-card">
                <asp:GridView ID="gvHistory" runat="server"
                    CssClass="admin-table"
                    AutoGenerateColumns="False"
                    GridLines="None"
                    ShowHeaderWhenEmpty="true"
                    EmptyDataText="No inspections have been recorded."
                    OnRowCommand="Inspection_RowCommand">
                    <Columns>
                        <asp:TemplateField HeaderText="Inspected">
                            <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.DateCell(Eval("MaintenanceDate")) %></ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="BusNumber" HeaderText="Bus" />
                        <asp:TemplateField HeaderText="Condition">
                            <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.ConditionPill(Eval("ConditionRating")) %></ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Failed items">
                            <ItemTemplate><%# ForteBusDepot.Web.MaintenanceChecklist.FailedCell(Eval("FailedItems"), Eval("ChecklistCount")) %></ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Notes">
                            <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.Excerpt(Eval("Description"), 60) %></ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="">
                            <ItemTemplate>
                                <asp:LinkButton ID="btnViewHistory" runat="server"
                                    Text="View"
                                    CssClass="btn-table btn-table--edit"
                                    CausesValidation="false"
                                    CommandName="ViewInspection"
                                    CommandArgument='<%# Eval("MaintenanceID") %>' />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>

        </div>

    </div>

</asp:Content>
