<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/MaintenanceStaff.Master" AutoEventWireup="true" CodeBehind="ServicesSchedule.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.ServicesSchedule" %>

<%-- MaintenanceView lives in the ForteBusDepot.Web namespace, but a data-binding
     expression in markup is compiled into ASP.NET's own generated namespace, not
     into this page's, so an unqualified name does not resolve. That is the CS0103
     "The name 'MaintenanceView' does not exist in the current context" error. The
     calls below use the full name, and this import makes the short name work too. --%>
<%@ Import Namespace="ForteBusDepot.Web" %>

<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Service Schedule
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ToolbarActions" runat="server">
    <a class="btn btn-secondary" href="BusMaintenance.aspx">Log a Job</a>
    <a class="btn btn-secondary" href="Dashboard.aspx">Dashboard</a>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="MainContent" runat="server">

    <div class="schedule-container">

        <!-- FILTER -->
        <div class="filter-bar">

            <label>Showing</label>
            <asp:DropDownList ID="ddlFilter" runat="server" AutoPostBack="true"
                OnSelectedIndexChanged="ddlFilter_SelectedIndexChanged"
                CssClass="input">

                <asp:ListItem Text="All Services" Value="ALL"></asp:ListItem>
                <asp:ListItem Text="Upcoming" Value="UPCOMING"></asp:ListItem>
                <asp:ListItem Text="Overdue" Value="OVERDUE"></asp:ListItem>
                <asp:ListItem Text="Completed" Value="COMPLETED"></asp:ListItem>

            </asp:DropDownList>

        </div>

        <!-- SERVICE TABLE -->
        <div class="dash-section">

            <h2>Service Schedule
                <span class="count">
                    <asp:Literal ID="litResultCount" runat="server" Text="" /></span>
            </h2>

            <asp:GridView ID="gvServices" runat="server"
                AutoGenerateColumns="False"
                GridLines="None"
                CssClass="table"
                EmptyDataText="No service records match this filter.">

                <Columns>
                    <asp:BoundField DataField="BusNumber" HeaderText="Bus" />
                    <asp:BoundField DataField="MaintenanceType" HeaderText="Service Type" />

                    <asp:TemplateField HeaderText="Last Service">
                        <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.DateCell(Eval("MaintenanceDate")) %></ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Next Service">
                        <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.DateCell(Eval("NextServiceDate")) %></ItemTemplate>
                    </asp:TemplateField>

                    <%-- Change Specification v1.0 Part 5, "Maintenance overdue list":
                         the days-overdue column. Computed at render from the two
                         columns already read, so no schema change and no second query. --%>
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
