<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/MaintenanceStaff.Master" AutoEventWireup="true" CodeBehind="BusMaintenance.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.BusMaintenance" %>

<%-- MaintenanceView lives in the ForteBusDepot.Web namespace, but a data-binding
     expression in markup is compiled into ASP.NET's own generated namespace, not
     into this page's, so an unqualified name does not resolve. That is the CS0103
     "The name 'MaintenanceView' does not exist in the current context" error. The
     calls below use the full name, and this import makes the short name work too. --%>
<%@ Import Namespace="ForteBusDepot.Web" %>

<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Bus Maintenance
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .form-container > .checklist-block {
            grid-column: 1 / -1;
            border: 1px solid var(--border);
            border-radius: 6px;
            padding: 12px 14px;
            background: var(--surface);
        }
        .checklist-head {
            font-size: .72rem;
            letter-spacing: .12em;
            text-transform: uppercase;
            color: var(--accent);
            margin-bottom: 10px;
        }
        /* CheckBoxList with RepeatLayout="UnorderedList" renders <ul><li><input><label></li></ul>. */
        .service-checklist {
            list-style: none;
            margin: 0;
            padding: 0;
            display: grid;
            grid-template-columns: repeat(auto-fill, minmax(230px, 1fr));
            gap: 8px 16px;
            font-size: .86rem;
            color: var(--text);
        }
        .service-checklist li { display: flex; align-items: center; gap: 8px; }
        .service-checklist input { accent-color: var(--accent); cursor: pointer; }
        .checklist-actions { margin-top: 10px; display: flex; gap: 16px; font-size: .8rem; }
        .checklist-actions a { color: var(--accent); }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ToolbarActions" runat="server">
    <a class="btn btn-secondary" href="RepairLogs.aspx">Repair Logs</a>
    <a class="btn btn-secondary" href="Dashboard.aspx">Dashboard</a>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="MainContent" runat="server">

    <%-- Sits OUTSIDE .form-container on purpose: that panel is a two-column grid
         keyed on its direct children, and a hidden input inside it would take a
         grid cell and push a label out of line. --%>
    <asp:HiddenField ID="hfMaintenanceID" runat="server" />

    <div class="maintenance-container">

        <%-- ============================================================
             CREATE / UPDATE FORM
             ============================================================ --%>
        <div class="form-container">

            <h2>
                <asp:Literal ID="litFormTitle" runat="server" Text="Log a Maintenance Job" /></h2>

            <p class="section-note">
                <asp:Literal ID="litFormNote" runat="server"
                    Text="Fill this in when a bus goes into the workshop. Choose a job from the list on the right to update it instead." />
            </p>

            <label>Select Bus</label>
            <asp:DropDownList ID="ddlBus" runat="server" CssClass="input"></asp:DropDownList>

            <%-- A fixed list rather than a free-text box: the reports group jobs by
                 type, and "Brake service", "brakes" and "Brake Repair" typed by three
                 people are three different types to a GROUP BY. Choosing
                 "Routine service" opens the service checklist below. --%>
            <label>Maintenance Type</label>
            <asp:DropDownList ID="ddlType" runat="server" CssClass="input"
                AutoPostBack="true"
                OnSelectedIndexChanged="ddlType_SelectedIndexChanged"></asp:DropDownList>

            <%-- ROUTINE SERVICE CHECKLIST - tick what was done. The description and
                 the next service date are derived from it when left empty. --%>
            <asp:Panel ID="pnlServiceChecklist" runat="server" CssClass="checklist-block" Visible="false">
                <div class="checklist-head">Service checklist &mdash; tick each task that was done</div>
                <asp:CheckBoxList ID="cblService" runat="server"
                    RepeatLayout="UnorderedList"
                    CssClass="service-checklist">
                </asp:CheckBoxList>
                <div class="checklist-actions">
                    <a href="#" onclick="return tickAllService(true);">Tick all</a>
                    <a href="#" onclick="return tickAllService(false);">Clear</a>
                </div>
            </asp:Panel>

            <label>Description</label>
            <asp:TextBox ID="txtDescription" runat="server"
                TextMode="MultiLine" Rows="4" CssClass="input"
                placeholder="What is being done, and anything the next technician should know. Optional for a routine service."></asp:TextBox>

            <label>Cost (R)</label>
            <asp:TextBox ID="txtCost" runat="server" CssClass="input" placeholder="0.00"></asp:TextBox>

            <label>Maintenance Date</label>
            <asp:TextBox ID="txtDate" runat="server" TextMode="Date" CssClass="input"></asp:TextBox>

            <label>Next Service Date</label>
            <asp:TextBox ID="txtNextService" runat="server" TextMode="Date" CssClass="input"></asp:TextBox>

            <label>Status</label>
            <asp:DropDownList ID="ddlStatus" runat="server" CssClass="input">
                <asp:ListItem Text="Pending" Value="Pending"></asp:ListItem>
                <asp:ListItem Text="In Progress" Value="In Progress"></asp:ListItem>
                <asp:ListItem Text="Completed" Value="Completed"></asp:ListItem>
            </asp:DropDownList>

            <div class="form-actions">
                <asp:Button ID="btnSave" runat="server"
                    Text="Save Maintenance"
                    CssClass="btn"
                    OnClick="btnSave_Click" />

                <asp:Button ID="btnClear" runat="server"
                    Text="Start a New Job"
                    CssClass="btn btn-secondary"
                    CausesValidation="false"
                    OnClick="btnClear_Click" />
            </div>

            <asp:Label ID="lblMessage" runat="server"></asp:Label>

        </div>

        <%-- ============================================================
             EXISTING JOBS
             ============================================================ --%>
        <div class="dash-section">

            <h2>Maintenance Jobs
                <span class="count">
                    <asp:Literal ID="litJobCount" runat="server" Text="" /></span>
            </h2>

            <asp:GridView ID="gvMaintenance" runat="server"
                AutoGenerateColumns="False"
                GridLines="None"
                CssClass="table"
                DataKeyNames="MaintenanceID"
                EmptyDataText="No maintenance has been logged yet."
                OnSelectedIndexChanged="gvMaintenance_SelectedIndexChanged">

                <Columns>
                    <asp:BoundField DataField="BusNumber" HeaderText="Bus" />
                    <asp:BoundField DataField="MaintenanceType" HeaderText="Type" />

                    <asp:TemplateField HeaderText="Date In">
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

                    <asp:CommandField ShowSelectButton="True" SelectText="Edit" HeaderText="" />
                </Columns>

            </asp:GridView>

        </div>

    </div>

    <script type="text/javascript">
        function tickAllService(on) {
            var boxes = document.querySelectorAll('.service-checklist input[type=checkbox]');
            for (var i = 0; i < boxes.length; i++) boxes[i].checked = on;
            return false;
        }
    </script>

</asp:Content>
