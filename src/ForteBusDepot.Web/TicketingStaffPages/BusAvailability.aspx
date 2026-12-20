<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/Admin.Master" AutoEventWireup="true" CodeBehind="BusAvailability.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.BusAvailability" %>

<%--
    Bus Availability - seats booked and still free on every trip.
    Part of the System Administrator's ticketing screens, so it uses
    Admin.Master like Sell Ticket and Sales Report.
--%>

<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Bus Availability
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="MainContent" runat="server">

    <div class="dashboard-container dashboard-home">

        <div class="admin-page-head">
            <div class="admin-page-title-row">
                <div class="admin-page-icon" aria-hidden="true">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <rect x="3" y="4" width="18" height="12" rx="2"/>
                        <line x1="3" y1="10" x2="21" y2="10"/>
                        <circle cx="7.5" cy="19" r="1.5"/>
                        <circle cx="16.5" cy="19" r="1.5"/>
                    </svg>
                </div>
                <div class="admin-page-title-text">
                    <h1>Bus availability</h1>
                </div>
            </div>
            <span class="admin-page-divider" aria-hidden="true"></span>
        </div>

        <!-- FILTER -->
        <asp:Panel ID="pnlFilter" runat="server" CssClass="filter-bar" DefaultButton="btnSearch">
            <div class="filter-field" style="flex:1 1 260px;">
                <label for="<%=txtSearch.ClientID%>">Search</label>
                <asp:TextBox ID="txtSearch" runat="server"
                    CssClass="input"
                    placeholder="Route or bus number"></asp:TextBox>
            </div>

            <asp:Button ID="btnSearch" runat="server"
                Text="Search"
                CssClass="btn btn-primary"
                OnClick="btnSearch_Click" />
        </asp:Panel>

        <!-- AVAILABILITY TABLE -->
        <div class="dash-section dash-section--table">
            <div class="dash-section-head">
                <h2>Seats per trip</h2>
            </div>

            <div class="table-card">
                <asp:GridView ID="gvAvailability" runat="server"
                    AutoGenerateColumns="False"
                    CssClass="admin-table"
                    GridLines="None"
                    ShowHeaderWhenEmpty="true"
                    EmptyDataText="No schedules found.">

                    <Columns>
                        <asp:BoundField DataField="BusNumber" HeaderText="Bus" />
                        <asp:BoundField DataField="RouteName" HeaderText="Route" />
                        <asp:BoundField DataField="DepartureDate" HeaderText="Date" DataFormatString="{0:yyyy-MM-dd}" />
                        <asp:BoundField DataField="DepartureTime" HeaderText="Time" />
                        <asp:BoundField DataField="Capacity" HeaderText="Capacity" />
                        <asp:BoundField DataField="BookedSeats" HeaderText="Booked" />
                        <asp:BoundField DataField="AvailableSeats" HeaderText="Available" />
                        <asp:TemplateField HeaderText="Status">
                            <ItemTemplate>
                                <span class='<%# Convert.ToString(Eval("Status")) == "FULL" ? "badge badge--danger" : "badge badge--ok" %>'>
                                    <%# Convert.ToString(Eval("Status")) == "FULL" ? "Full" : "Available" %>
                                </span>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>

                </asp:GridView>
            </div>
        </div>

    </div>

</asp:Content>
