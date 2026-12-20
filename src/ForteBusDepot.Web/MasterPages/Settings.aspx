<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/Admin.Master" AutoEventWireup="true" CodeBehind="Settings.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.Settings" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <div class="dashboard-container">

        <h2> System Settings</h2>

        <div class="form-container">

            <p style="margin:0 0 14px; font-size:.85rem; opacity:.85;">
                The system name, support email and contact number are shown to passengers
                as the depot details on Contact Depot. The default ticket price is the fare
                for every new ticket, online and at the counter.
            </p>

            <!-- SYSTEM NAME -->
            <label>System Name</label>
            <asp:TextBox ID="txtSystemName" runat="server" CssClass="input" />

            <!-- SUPPORT EMAIL -->
            <label>Support Email</label>
            <asp:TextBox ID="txtEmail" runat="server" CssClass="input" />

            <!-- CONTACT NUMBER -->
            <label>Contact Number</label>
            <asp:TextBox ID="txtPhone" runat="server" CssClass="input" />

            <!-- DEFAULT TICKET PRICE -->
            <label>Default Ticket Price (R)</label>
            <asp:TextBox ID="txtPrice" runat="server" CssClass="input" />

            <!-- SYSTEM STATUS -->
            <label>System Status</label>
            <asp:DropDownList ID="ddlStatus" runat="server" CssClass="input">
                <asp:ListItem Text="Active" Value="Active" />
                <asp:ListItem Text="Maintenance Mode" Value="Maintenance" />
                <asp:ListItem Text="Offline" Value="Offline" />
            </asp:DropDownList>
            <p style="margin:6px 0 14px; font-size:.8rem; opacity:.8;">
                Active: everyone can use the system.
                Maintenance Mode: passengers cannot sign in or register; staff carry on working.
                Offline: only System Administrators can sign in.
                Users who are no longer allowed are signed out on their next page.
            </p>

            <!-- SAVE -->
            <asp:Button ID="btnSave" runat="server"
                Text="Save Settings"
                CssClass="btn"
                OnClick="btnSave_Click" />

            <br /><br />
            <asp:Label ID="lblMsg" runat="server" />

        </div>

    </div>

</asp:Content>
