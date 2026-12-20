<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/Passengers.Master" AutoEventWireup="true" CodeBehind="Home.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.Home" %>
<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Home
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <div class="passenger-home book-page">

        <div class="passenger-home-inner">

            <header class="admin-page-head book-page-head">
                <div class="admin-page-title-row">
                    <div class="admin-page-icon" aria-hidden="true">
                        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                            <path d="M3 9l9-7 9 7v11a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>
                            <polyline points="9 22 9 12 15 12 15 22"/>
                        </svg>
                    </div>
                    <div class="admin-page-title-text">
                        <h1>Passenger</h1>
                    </div>
                </div>
                <span class="admin-page-divider" role="presentation"></span>
            </header>

            <div class="shell-body">

            <div class="card-row card-row--compact">

                <article class="dash-stat dash-stat--accent">
                    <div class="dash-stat-icon">
                        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                            <circle cx="12" cy="12" r="10"/>
                            <path d="M12 6v6l4 2"/>
                        </svg>
                    </div>
                    <div class="dash-stat-body">
                        <div class="dash-stat-label">Active routes</div>
                        <div class="dash-stat-value"><asp:Literal ID="litRouteCount" runat="server" Text="0" /></div>
                        <div class="dash-stat-meta">Depot, residential areas and UFH</div>
                    </div>
                </article>

                <article class="dash-stat dash-stat--success">
                    <div class="dash-stat-icon">
                        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                            <path d="M22 11.08V12a10 10 0 1 1-5.93-9.14"/>
                            <polyline points="22 4 12 14.01 9 11.01"/>
                        </svg>
                    </div>
                    <div class="dash-stat-body">
                        <div class="dash-stat-label">Trips today</div>
                        <div class="dash-stat-value"><asp:Literal ID="litTripsToday" runat="server" Text="0" /></div>
                        <div class="dash-stat-meta"><asp:Literal ID="litTripsTodayMeta" runat="server" Text="None scheduled" /></div>
                    </div>
                </article>

                <article class="dash-stat dash-stat--navy">
                    <div class="dash-stat-icon">
                        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                            <path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"/>
                            <line x1="12" y1="9" x2="12" y2="13"/>
                            <line x1="12" y1="17" x2="12.01" y2="17"/>
                        </svg>
                    </div>
                    <div class="dash-stat-body">
                        <div class="dash-stat-label">Active alerts</div>
                        <div class="dash-stat-value"><asp:Literal ID="litAlertCount" runat="server" Text="0" /></div>
                        <div class="dash-stat-meta">Reported by drivers</div>
                    </div>
                </article>

            </div>

            <div class="home-tables-row">

                <div class="dash-section dash-section--table">
                    <div class="dash-section-head">
                        <h2>Active delays &amp; alerts</h2>
                        <span class="tag">From driver reports</span>
                    </div>
                    <div class="table-card">
                        <asp:GridView ID="gvDelays" runat="server"
                            AutoGenerateColumns="False"
                            CssClass="admin-table"
                            GridLines="None"
                            ShowHeaderWhenEmpty="true"
                            EmptyDataText="No delays reported at the moment.">
                            <Columns>
                                <asp:BoundField DataField="RouteName" HeaderText="Route" />
                                <asp:BoundField DataField="ReportType" HeaderText="Issue type" />
                                <asp:BoundField DataField="Description" HeaderText="Details" />
                                <asp:BoundField DataField="Status" HeaderText="Status" />
                                <asp:BoundField DataField="ReportDate" HeaderText="Reported" DataFormatString="{0:HH:mm}" />
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>

                <div class="dash-section dash-section--table">
                    <div class="dash-section-head">
                        <h2>Route information</h2>
                        <span class="tag"><asp:Literal ID="litRouteTag" runat="server" /></span>
                    </div>
                    <div class="table-card">
                        <asp:GridView ID="gvRoutes" runat="server"
                            AutoGenerateColumns="False"
                            CssClass="admin-table"
                            GridLines="None"
                            ShowHeaderWhenEmpty="true"
                            EmptyDataText="No routes available.">
                            <Columns>
                                <asp:BoundField DataField="RouteName" HeaderText="Route" />
                                <asp:BoundField DataField="StartLocation" HeaderText="From" />
                                <asp:BoundField DataField="EndLocation" HeaderText="To" />
                                <asp:BoundField DataField="EstimatedDuration" HeaderText="Duration" />
                                <asp:BoundField DataField="DistanceKM" HeaderText="Distance (km)" />
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>

            </div>

            </div>

        </div>

    </div>

</asp:Content>
