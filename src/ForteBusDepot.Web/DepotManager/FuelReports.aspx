<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/Admin.Master" AutoEventWireup="true" CodeBehind="FuelReports.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.FuelReports" %>
<%@ Import Namespace="ForteBusDepot.Web" %>
<%--
    Fuel Reports is hosted inside the System Administrator shell (Admin.Master) so it
    is reached from the admin sidebar under "Reports & governance". The page stays in
    the DepotManager folder.

    OPERATIONS PASS (October 2026): drivers now capture fuel (BusDriver/LogFuel.aspx)
    and the system checks every fill. This page is where the administrator sees the
    result: what needs a decision, how efficient each bus is, and the full history.
    The administrator no longer types fills in.
--%>

<asp:Content ID="ctPageTitle" ContentPlaceHolderID="PageTitle" runat="server">
    Fuel Reports
</asp:Content>

<asp:Content ID="ctHead" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        /* The code-behind sets lblMessage.CssClass to msg-success / msg-warn / msg-error.
           Admin.Master styles messages as .admin-msg, so the same look is mapped here. */
        .fuel-page .msg-success,
        .fuel-page .msg-warn,
        .fuel-page .msg-error {
            display: block;
            margin: 0 0 20px;
            padding: 10px 14px;
            border-radius: 8px;
            font-size: 13px;
            font-family: var(--mono);
        }
        .fuel-page .msg-success { background: rgba(74,222,128,.1);  border: 1px solid rgba(74,222,128,.35);  color: #6ee7a0; }
        .fuel-page .msg-warn    { background: rgba(251,191,36,.08); border: 1px solid rgba(251,191,36,.35); color: var(--warn); }
        .fuel-page .msg-error   { background: rgba(231,76,60,.12);  border: 1px solid rgba(231,76,60,.4);   color: #ffb4b4; }

        .fuel-page .dash-stat-value--text { font-size: 1.35rem; }
        .fuel-page .row-actions { display: flex; gap: 6px; flex-wrap: wrap; align-items: center; }
        .fuel-page .num { text-align: right; white-space: nowrap; }
        .fuel-page .sub-line { display: block; font-size: 11px; color: var(--muted); margin-top: 3px; }
        .fuel-page .review-note { min-width: 170px; padding: 6px 9px; font-size: 12px; }

        /* Pills rendered by FuelVerification - Admin.Master has no .pill. */
        .fuel-page .pill { display: inline-block; padding: 3px 10px; border-radius: 999px; font-size: 11px; font-weight: 600; white-space: nowrap; }
        .fuel-page .pill-ok    { background: rgba(26,122,74,.25);   color: #6ee7a0;      border: 1px solid rgba(110,231,160,.35); }
        .fuel-page .pill-warn  { background: rgba(251,191,36,.12);  color: var(--warn);  border: 1px solid rgba(251,191,36,.35); }
        .fuel-page .pill-crit  { background: rgba(248,113,113,.14); color: #ff9b9b;      border: 1px solid rgba(248,113,113,.4); }
        .fuel-page .pill-muted { background: rgba(148,163,184,.12); color: var(--muted); border: 1px solid var(--border); }
        .fuel-page .muted-cell { color: var(--muted); }

        .fuel-page ul.findings { margin: 0; padding-left: 16px; font-size: 12px; color: var(--grey-100); max-width: 380px; }
        .fuel-page ul.findings li { margin: 2px 0; }

        .fuel-page .filter-inline { display: flex; align-items: center; gap: 10px; flex-wrap: wrap; }
        .fuel-page .filter-inline label { font-size: 11px; text-transform: uppercase; letter-spacing: .08em; color: var(--muted); }
        .fuel-page .filter-inline .admin-input { min-width: 150px; }
        .fuel-page .section-note { font-size: 12px; color: var(--muted); margin: -8px 0 14px; max-width: 760px; line-height: 1.5; }
    </style>
</asp:Content>

<asp:Content ID="ctActions" ContentPlaceHolderID="PageActions" runat="server">
    <asp:HyperLink ID="lnkFuelChart" runat="server"
        NavigateUrl="~/DepotManager/GenerateReports.aspx?report=FUEL"
        CssClass="btn btn-primary"
        Text="Fuel charts" />
</asp:Content>

<asp:Content ID="ctMain" ContentPlaceHolderID="MainContent" runat="server">

    <div class="dashboard-container dashboard-home fuel-page">

        <!-- PAGE HEADER (admin style) -->
        <div class="admin-page-head">
            <div class="admin-page-title-row">
                <div class="admin-page-icon" aria-hidden="true">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <rect x="3" y="3" width="10" height="18" rx="2"/>
                        <line x1="3" y1="9" x2="13" y2="9"/>
                        <path d="M17 8v9a2 2 0 0 0 4 0V9l-3-3"/>
                    </svg>
                </div>
                <div class="admin-page-title-text">
                    <h1>Fuel reports</h1>
                </div>
            </div>
            <span class="admin-page-divider" aria-hidden="true"></span>
        </div>

        <!-- MESSAGE -->
        <asp:Label ID="lblMessage" runat="server"></asp:Label>

        <!-- STATS -->
        <div class="card-row">

            <article class="dash-stat dash-stat--accent">
                <div class="dash-stat-icon">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"/><line x1="12" y1="9" x2="12" y2="13"/><line x1="12" y1="17" x2="12.01" y2="17"/></svg>
                </div>
                <div class="dash-stat-body">
                    <div class="dash-stat-label">Awaiting review</div>
                    <asp:Label ID="lblFlagged" runat="server" CssClass="dash-stat-value" Text="0" />
                    <div class="dash-stat-meta">Fills the system could not verify</div>
                </div>
            </article>

            <article class="dash-stat dash-stat--navy">
                <div class="dash-stat-icon">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="2" y="6" width="20" height="12" rx="2"/><circle cx="12" cy="12" r="2.5"/></svg>
                </div>
                <div class="dash-stat-body">
                    <div class="dash-stat-label">Fuel spend this month</div>
                    <div class="dash-stat-value">R<asp:Label ID="lblSpend" runat="server" Text="0" /></div>
                    <div class="dash-stat-meta"><asp:Literal ID="litSpendMeta" runat="server" Text="Verified fills only" /></div>
                </div>
            </article>

            <article class="dash-stat dash-stat--success">
                <div class="dash-stat-icon">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M12 2.69l5.66 5.66a8 8 0 1 1-11.31 0z"/></svg>
                </div>
                <div class="dash-stat-body">
                    <div class="dash-stat-label">Litres this month</div>
                    <asp:Label ID="lblLitres" runat="server" CssClass="dash-stat-value" Text="0" />
                    <div class="dash-stat-meta"><asp:Literal ID="litLitresMeta" runat="server" Text="-" /></div>
                </div>
            </article>

            <article class="dash-stat dash-stat--tickets">
                <div class="dash-stat-icon">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"/><path d="M12 6v6l4 2"/></svg>
                </div>
                <div class="dash-stat-body">
                    <div class="dash-stat-label">Fleet efficiency</div>
                    <asp:Label ID="lblKmPerLitre" runat="server" CssClass="dash-stat-value dash-stat-value--text" Text="-" />
                    <div class="dash-stat-meta">km per litre, verified fills</div>
                </div>
            </article>

        </div>

        <!-- AWAITING REVIEW -->
        <div class="dash-section dash-section--table">

            <div class="dash-section-head">
                <h2>Awaiting review</h2>
                <span class="tag"><asp:Literal ID="litFlaggedTag" runat="server" Text="" /></span>
            </div>
            <p class="section-note">
                Drivers capture fuel at the pump. A fill that passes every check is verified
                automatically; these did not. Approve one that is genuinely correct, or reject it
                with a note so the driver can see why. Rejected fills are kept but left out of
                every total.
            </p>

            <div class="table-card">
                <asp:GridView ID="gvFlagged" runat="server"
                    CssClass="admin-table"
                    AutoGenerateColumns="False"
                    GridLines="None"
                    ShowHeaderWhenEmpty="true"
                    DataKeyNames="FuelLogID"
                    EmptyDataText="Nothing to review - every fill passed the checks."
                    OnRowCommand="gvFlagged_RowCommand">
                    <Columns>
                        <asp:TemplateField HeaderText="Fill">
                            <ItemTemplate>
                                <%# ForteBusDepot.Web.MaintenanceView.DateCell(Eval("FuelDate")) %>
                                <span class="sub-line"><%# Server.HtmlEncode(Convert.ToString(Eval("BusNumber"))) %> &middot; <%# Server.HtmlEncode(Convert.ToString(Eval("RecordedByName"))) %></span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="LitresFilled" HeaderText="Litres" DataFormatString="{0:N2}"
                            ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
                        <asp:BoundField DataField="FuelCost" HeaderText="Cost" DataFormatString="R {0:N2}"
                            ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
                        <asp:TemplateField HeaderText="Per litre" ItemStyle-CssClass="num" HeaderStyle-CssClass="num">
                            <ItemTemplate><%# ForteBusDepot.Web.FuelVerification.PricePerLitre(Eval("FuelCost"), Eval("LitresFilled")) %></ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Odometer" ItemStyle-CssClass="num" HeaderStyle-CssClass="num">
                            <ItemTemplate>
                                <%# Eval("OdometerReading", "{0:N0} km") %>
                                <span class="sub-line"><%# Server.HtmlEncode(Convert.ToString(Eval("ReceiptNumber"))) %></span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Why it was flagged">
                            <ItemTemplate><%# ForteBusDepot.Web.FuelVerification.FindingsCell(Eval("VerificationNotes")) %></ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Decision">
                            <ItemTemplate>
                                <div class="row-actions">
                                    <asp:TextBox ID="txtReviewNote" runat="server" CssClass="admin-input review-note"
                                        MaxLength="255" placeholder="Note (needed to reject)" />
                                    <asp:LinkButton ID="btnApprove" runat="server"
                                        Text="Approve"
                                        CssClass="btn-table btn-table--ok"
                                        CausesValidation="false"
                                        CommandName="ApproveFuel"
                                        CommandArgument='<%# Eval("FuelLogID") %>' />
                                    <asp:LinkButton ID="btnReject" runat="server"
                                        Text="Reject"
                                        CssClass="btn-table btn-table--danger"
                                        CausesValidation="false"
                                        CommandName="RejectFuel"
                                        CommandArgument='<%# Eval("FuelLogID") %>' />
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>

        </div>

        <!-- EFFICIENCY BY BUS -->
        <div class="dash-section dash-section--table">

            <div class="dash-section-head">
                <h2>Fuel efficiency by bus</h2>
                <span class="tag">Verified fills</span>
            </div>
            <p class="section-note">
                Kilometres between consecutive odometer readings, divided by the litres put in.
                A bus's first fill has no earlier reading, so it counts towards spend but not towards km per litre.
            </p>

            <div class="table-card">
                <asp:GridView ID="gvEfficiency" runat="server"
                    CssClass="admin-table"
                    AutoGenerateColumns="False"
                    GridLines="None"
                    ShowHeaderWhenEmpty="true"
                    EmptyDataText="No verified fills with odometer readings yet.">
                    <Columns>
                        <asp:BoundField DataField="BusNumber" HeaderText="Bus" />
                        <asp:BoundField DataField="Fills" HeaderText="Fills" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
                        <asp:BoundField DataField="Litres" HeaderText="Litres" DataFormatString="{0:N0}" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
                        <asp:BoundField DataField="Spend" HeaderText="Spend" DataFormatString="R {0:N2}" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
                        <asp:BoundField DataField="DistanceKm" HeaderText="Distance" DataFormatString="{0:N0} km" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
                        <asp:TemplateField HeaderText="km per litre" ItemStyle-CssClass="num" HeaderStyle-CssClass="num">
                            <ItemTemplate><%# Ratio(Eval("KmPerLitre"), "N2", "") %></ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Cost per km" ItemStyle-CssClass="num" HeaderStyle-CssClass="num">
                            <ItemTemplate><%# Ratio(Eval("CostPerKm"), "N2", "R ") %></ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>

        </div>

        <!-- FUEL HISTORY -->
        <div class="dash-section dash-section--table">

            <div class="dash-section-head">
                <h2>Fuel history</h2>
                <div class="filter-inline">
                    <asp:Label runat="server" AssociatedControlID="ddlStatusFilter" Text="Status" />
                    <asp:DropDownList ID="ddlStatusFilter" runat="server" CssClass="admin-input"
                        AutoPostBack="true" OnSelectedIndexChanged="Filter_Changed">
                        <asp:ListItem Text="All" Value="" Selected="True" />
                        <asp:ListItem Text="Verified" Value="Verified" />
                        <asp:ListItem Text="Flagged" Value="Flagged" />
                        <asp:ListItem Text="Rejected" Value="Rejected" />
                    </asp:DropDownList>
                    <asp:Label runat="server" AssociatedControlID="ddlBusFilter" Text="Bus" />
                    <asp:DropDownList ID="ddlBusFilter" runat="server" CssClass="admin-input"
                        AutoPostBack="true" OnSelectedIndexChanged="Filter_Changed" />
                </div>
            </div>

            <div class="table-card">
                <asp:GridView ID="gvFuelLogs" runat="server"
                    CssClass="admin-table"
                    AutoGenerateColumns="False"
                    GridLines="None"
                    ShowHeaderWhenEmpty="true"
                    EmptyDataText="No fuel entries match.">
                    <Columns>
                        <asp:TemplateField HeaderText="Date">
                            <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.DateCell(Eval("FuelDate")) %></ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="BusNumber" HeaderText="Bus" />
                        <asp:BoundField DataField="LitresFilled" HeaderText="Litres"
                            DataFormatString="{0:N2}" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
                        <asp:BoundField DataField="FuelCost" HeaderText="Cost"
                            DataFormatString="R {0:N2}" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
                        <asp:TemplateField HeaderText="Per litre" ItemStyle-CssClass="num" HeaderStyle-CssClass="num">
                            <ItemTemplate><%# ForteBusDepot.Web.FuelVerification.PricePerLitre(Eval("FuelCost"), Eval("LitresFilled")) %></ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="OdometerReading" HeaderText="Odometer"
                            DataFormatString="{0:N0} km" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
                        <asp:BoundField DataField="RecordedByName" HeaderText="Recorded by" />
                        <asp:TemplateField HeaderText="Status">
                            <ItemTemplate>
                                <%# ForteBusDepot.Web.FuelVerification.StatusPill(Eval("VerificationStatus")) %>
                                <%# ReviewLine(Eval("ReviewedByName"), Eval("ReviewedAt"), Eval("ReviewNote")) %>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>

        </div>

    </div>

</asp:Content>
