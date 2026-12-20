<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/MaintenanceStaff.Master" AutoEventWireup="true" CodeBehind="RepairLogs.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.RepairLogs" %>

<%-- MaintenanceView lives in the ForteBusDepot.Web namespace, but a data-binding
     expression in markup is compiled into ASP.NET's own generated namespace, not
     into this page's, so an unqualified name does not resolve. That is the CS0103
     "The name 'MaintenanceView' does not exist in the current context" error. The
     calls below use the full name, and this import makes the short name work too. --%>
<%@ Import Namespace="ForteBusDepot.Web" %>

<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Repair Logs
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ToolbarActions" runat="server">
    <a class="btn btn-secondary" href="BusMaintenance.aspx">Log a Job</a>
    <a class="btn btn-secondary" href="Dashboard.aspx">Dashboard</a>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="MainContent" runat="server">

    <div class="logs-container">

        <!-- FILTER BAR -->
        <div class="filter-bar">

            <label>Bus</label>
            <asp:TextBox ID="txtSearchBus" runat="server"
                CssClass="input"
                placeholder="Search bus number"></asp:TextBox>

            <label>Status</label>
            <asp:DropDownList ID="ddlStatus" runat="server" CssClass="input">
                <asp:ListItem Text="All Status" Value="ALL"></asp:ListItem>
                <asp:ListItem Text="Pending" Value="Pending"></asp:ListItem>
                <asp:ListItem Text="In Progress" Value="In Progress"></asp:ListItem>
                <asp:ListItem Text="Completed" Value="Completed"></asp:ListItem>
            </asp:DropDownList>

            <asp:Button ID="btnFilter" runat="server"
                Text="Filter"
                CssClass="btn"
                OnClick="btnFilter_Click" />

            <asp:Button ID="btnReset" runat="server"
                Text="Reset"
                CssClass="btn btn-secondary"
                CausesValidation="false"
                OnClick="btnReset_Click" />

        </div>

        <!-- REPAIR LOG TABLE -->
        <div class="dash-section">

            <h2>Repair History
                <span class="count">
                    <asp:Literal ID="litResultCount" runat="server" Text="" /></span>
            </h2>

            <asp:GridView ID="gvRepairLogs" runat="server"
                AutoGenerateColumns="False"
                GridLines="None"
                CssClass="table"
                EmptyDataText="No repairs match this filter.">

                <Columns>
                    <asp:BoundField DataField="BusNumber" HeaderText="Bus" />
                    <asp:BoundField DataField="MaintenanceType" HeaderText="Repair Type" />

                    <asp:TemplateField HeaderText="Description">
                        <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.Excerpt(Eval("Description"), 70) %></ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Repair Date">
                        <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.DateCell(Eval("MaintenanceDate")) %></ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Next Service">
                        <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.DateCell(Eval("NextServiceDate")) %></ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Cost">
                        <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.Money(Eval("Cost")) %></ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Status">
                        <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.StatusPill(Eval("Status")) %></ItemTemplate>
                    </asp:TemplateField>
                </Columns>

            </asp:GridView>

        </div>

    </div>

</asp:Content>
