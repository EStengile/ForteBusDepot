<%@ Page Title="Audit logs" Language="C#" MasterPageFile="~/MasterPages/Admin.Master" AutoEventWireup="true" CodeBehind="AuditLogs.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.AuditLogs" %>
<asp:Content ID="TitleContent" ContentPlaceHolderID="PageTitle" runat="server">Audit logs</asp:Content>
<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="dashboard-container dashboard-home">
        <div class="admin-page-head">
            <div class="admin-page-title-row">
                <div class="admin-page-title-text"><h1>Audit log</h1></div>
            </div>
            <span class="admin-page-divider" aria-hidden="true"></span>
        </div>
        <div class="dash-section dash-section--table">
            <div class="dash-section-head">
                <h2>Recorded system activity</h2>
                <span class="tag">Latest 200 events</span>
            </div>
            <div class="table-card">
                <asp:GridView ID="gvAuditLogs" runat="server" CssClass="admin-table admin-table--notepad"
                    AutoGenerateColumns="False" GridLines="None" ShowHeaderWhenEmpty="true"
                    EmptyDataText="No audit activity has been recorded yet.">
                    <Columns>
                        <asp:BoundField DataField="Action" HeaderText="Action" />
                        <asp:BoundField DataField="User" HeaderText="By" />
                        <asp:BoundField DataField="Date" HeaderText="When" />
                    </Columns>
                </asp:GridView>
            </div>
        </div>
    </div>
</asp:Content>
