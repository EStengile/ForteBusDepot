<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/Passengers.Master" AutoEventWireup="true" CodeBehind="ViewSchedules.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.ViewSchedules" %>
<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    View Schedules
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <div class="passenger-home book-page schedules-page">

        <div class="passenger-home-inner">

            <header class="admin-page-head book-page-head">
                <div class="admin-page-title-row">
                    <div class="admin-page-icon" aria-hidden="true">
                        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                            <rect x="3" y="4" width="18" height="18" rx="2"/>
                            <line x1="16" y1="2" x2="16" y2="6"/>
                            <line x1="8" y1="2" x2="8" y2="6"/>
                            <line x1="3" y1="10" x2="21" y2="10"/>
                        </svg>
                    </div>
                    <div class="admin-page-title-text">
                        <h1>View schedules</h1>
                    </div>
                </div>
                <span class="admin-page-divider" role="presentation"></span>
            </header>

            <div class="shell-body shell-body--stack">

                <div class="book-form-card table-card schedules-search-card">

                    <div class="book-form-section schedules-search-section">
                        <h3><span class="step-num">1</span> Search trips</h3>
                        <div class="book-field-grid">
                            <div class="field field-full">
                                <label for="<%= txtSearch.ClientID %>">Route or bus number</label>
                                <asp:TextBox ID="txtSearch" runat="server"
                                    CssClass="input"
                                    placeholder="e.g. FB-101, Vincent or UFH" />
                                <span class="field-hint">Filter by route name or bus number</span>
                            </div>
                        </div>
                        <div class="book-form-actions">
                            <asp:Button ID="btnSearch" runat="server"
                                Text="Search"
                                CssClass="btn-forte btn-forte--primary"
                                OnClick="btnSearch_Click" />
                        </div>
                    </div>

                </div>

                <div class="dash-section dash-section--table">
                    <div class="dash-section-head">
                        <h2>Upcoming departures</h2>
                        <span class="tag"><asp:Literal ID="litTripCount" runat="server" /></span>
                    </div>
                    <div class="table-card">
                        <asp:GridView ID="gvSchedules" runat="server"
                            AutoGenerateColumns="False"
                            CssClass="admin-table"
                            GridLines="None"
                            ShowHeaderWhenEmpty="true"
                            EmptyDataText="No schedules match your search.">
                            <Columns>
                                <asp:BoundField DataField="RouteName" HeaderText="Route" />
                                <asp:BoundField DataField="BusNumber" HeaderText="Bus" />
                                <asp:BoundField DataField="DepartureDate" HeaderText="Date" DataFormatString="{0:yyyy-MM-dd}" />
                                <asp:BoundField DataField="DepartureTime" HeaderText="Departure" />
                                <asp:BoundField DataField="ArrivalTime" HeaderText="Arrival" />
                                <asp:TemplateField HeaderText="Status">
                                    <ItemTemplate>
                                        <span class='<%# ScheduleStatusClass(Eval("Status").ToString()) %>'><%#: Eval("Status") %></span>
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>

            </div>

        </div>

    </div>

</asp:Content>
