<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/Admin.Master" AutoEventWireup="true" CodeBehind="AdminDashboard.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.AdminDashboard" %>
<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Dashboard
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .attention-list { list-style: none; margin: 0; padding: 0; display: grid; gap: 10px; }
        .attention-list li a {
            display: flex;
            align-items: center;
            gap: 14px;
            padding: 12px 16px;
            border-radius: 10px;
            background: rgba(11, 22, 40, .45);
            border: 1px solid var(--border);
            color: var(--grey-100);
            transition: border-color .15s, background .15s;
        }
        .attention-list li a:hover { border-color: var(--accent); background: rgba(232, 160, 32, .08); }
        .attention-count {
            min-width: 38px;
            text-align: center;
            font-family: var(--display);
            font-size: 1.25rem;
            font-weight: 700;
        }
        .attention-list .is-crit .attention-count { color: #ff9b9b; }
        .attention-list .is-warn .attention-count { color: var(--warn); }
        .attention-text { flex: 1; font-size: .9rem; }
        .attention-go { font-size: .75rem; color: var(--muted); text-transform: uppercase; letter-spacing: .08em; }
        .attention-clear { color: #6ee7a0; font-size: .9rem; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <div class="dashboard-container dashboard-home">

        <div class="admin-page-head">
            <div class="admin-page-title-row">
                <div class="admin-page-icon" aria-hidden="true">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <rect x="3" y="3" width="7" height="7"/><rect x="14" y="3" width="7" height="7"/>
                        <rect x="14" y="14" width="7" height="7"/><rect x="3" y="14" width="7" height="7"/>
                    </svg>
                </div>
                <div class="admin-page-title-text">
                    <h1>System overview</h1>
                </div>
            </div>
            <span class="admin-page-divider" aria-hidden="true"></span>
        </div>

        <div class="card-row">

            <article class="dash-stat dash-stat--accent">
                <div class="dash-stat-icon">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/>
                        <circle cx="9" cy="7" r="4"/>
                        <path d="M23 21v-2a4 4 0 0 0-3-3.87"/>
                        <path d="M16 3.13a4 4 0 0 1 0 7.75"/>
                    </svg>
                </div>
                <div class="dash-stat-body">
                    <div class="dash-stat-label">Registered users</div>
                    <asp:Label ID="lblUsers" runat="server" CssClass="dash-stat-value" Text="0" />
                    <div class="dash-stat-meta"><asp:Literal ID="litUsersMeta" runat="server" Text="-" /></div>
                </div>
            </article>

            <article class="dash-stat dash-stat--navy">
                <div class="dash-stat-icon">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <rect x="1" y="6" width="22" height="12" rx="2"/>
                        <path d="M7 6V4a2 2 0 0 1 2-2h6a2 2 0 0 1 2 2v2"/>
                        <circle cx="7" cy="18" r="2"/><circle cx="17" cy="18" r="2"/>
                    </svg>
                </div>
                <div class="dash-stat-body">
                    <div class="dash-stat-label">Fleet buses</div>
                    <asp:Label ID="lblBuses" runat="server" CssClass="dash-stat-value" Text="0" />
                    <div class="dash-stat-meta"><asp:Literal ID="litBusesMeta" runat="server" Text="-" /></div>
                </div>
            </article>

            <article class="dash-stat dash-stat--success">
                <div class="dash-stat-icon">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <circle cx="12" cy="12" r="10"/>
                        <path d="M12 6v6l4 2"/>
                    </svg>
                </div>
                <div class="dash-stat-body">
                    <div class="dash-stat-label">Active routes</div>
                    <asp:Label ID="lblRoutes" runat="server" CssClass="dash-stat-value" Text="0" />
                    <div class="dash-stat-meta"><asp:Literal ID="litRoutesMeta" runat="server" Text="-" /></div>
                </div>
            </article>

            <article class="dash-stat dash-stat--tickets">
                <div class="dash-stat-icon">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <path d="M2 9a3 3 0 0 1 3-3h14a3 3 0 0 1 3 3v6a3 3 0 0 1-3 3H5a3 3 0 0 1-3-3V9z"/>
                        <path d="M8 12h8"/>
                    </svg>
                </div>
                <div class="dash-stat-body">
                    <div class="dash-stat-label">Tickets sold</div>
                    <asp:Label ID="lblTickets" runat="server" CssClass="dash-stat-value" Text="0" />
                    <div class="dash-stat-meta"><asp:Literal ID="litTicketsMeta" runat="server" Text="-" /></div>
                </div>
            </article>

        </div>

        <%-- Addendum A section A1 - exceptions first. Each line is a count the
             administrator can act on, linking to the screen where it is fixed.
             Only non-zero lines are shown. --%>
        <div class="dash-section">

            <div class="dash-section-head">
                <h2>Needs attention</h2>
                <span class="tag"><asp:Literal ID="litAttentionTag" runat="server" Text="Live" /></span>
            </div>

            <asp:Literal ID="litAttention" runat="server" />

        </div>

        <div class="dash-section dash-section--table">

            <div class="dash-section-head">
                <h2>Recent activity</h2>
                <span class="tag"><asp:Literal ID="litLogTag" runat="server" Text="Audit log" /></span>
            </div>

            <div class="table-card">
                <asp:GridView ID="gvLogs" runat="server"
                    CssClass="admin-table admin-table--notepad"
                    AutoGenerateColumns="False"
                    GridLines="None"
                    ShowHeaderWhenEmpty="true"
                    EmptyDataText="No activity recorded yet.">

                    <Columns>
                        <asp:BoundField DataField="Action" HeaderText="Action" />
                        <asp:BoundField DataField="Date" HeaderText="When" />
                        <asp:BoundField DataField="User" HeaderText="By" />
                    </Columns>

                </asp:GridView>
            </div>

        </div>

    </div>

</asp:Content>
