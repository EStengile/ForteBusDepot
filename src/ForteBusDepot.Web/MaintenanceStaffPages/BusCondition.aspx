<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/MaintenanceStaff.Master" AutoEventWireup="true" CodeBehind="BusCondition.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.BusCondition" %>

<%-- MaintenanceView and MaintenanceChecklist live in the ForteBusDepot.Web namespace,
     but a data-binding expression in markup is compiled into ASP.NET's own generated
     namespace, not into this page's, so an unqualified name does not resolve (CS0103).
     The calls below use the full name, and this import makes the short name work too. --%>
<%@ Import Namespace="ForteBusDepot.Web" %>

<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Bus Condition
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        /* The checklist spans both columns of the form grid. */
        .form-container > .checklist-block { grid-column: 1 / -1; }

        .checklist-table { width: 100%; border-collapse: collapse; }
        .checklist-table th {
            text-align: left;
            font-size: .7rem;
            letter-spacing: .12em;
            text-transform: uppercase;
            color: var(--muted);
            padding: 8px 10px;
            border-bottom: 1px solid var(--border);
        }
        .checklist-table td {
            padding: 8px 10px;
            border-bottom: 1px solid var(--border);
            vertical-align: middle;
        }
        .checklist-table tr:last-child td { border-bottom: none; }
        .checklist-table tr.is-failed td { background: color-mix(in srgb, var(--danger) 9%, transparent); }

        .item-name { font-weight: 600; color: var(--text); }
        .item-critical {
            display: inline-block;
            margin-left: 6px;
            font-size: .62rem;
            letter-spacing: .1em;
            text-transform: uppercase;
            color: #f08b93;
        }

        /* RadioButtonList with RepeatLayout="Flow" renders inputs and labels in a span. */
        .check-choice { display: inline-flex; gap: 14px; white-space: nowrap; }
        .check-choice label { margin-left: 4px; cursor: pointer; }
        .check-choice input { cursor: pointer; accent-color: var(--accent); }

        .item-note { width: 100%; min-width: 160px; }

        .rating-preview {
            display: flex;
            align-items: center;
            gap: 10px;
            margin-top: 12px;
            font-size: .85rem;
            color: var(--muted);
        }

        .form-container > .check-option {
            grid-column: 1 / -1;
            font-size: .85rem;
            color: var(--text);
        }
        .form-container > .check-option input { margin-right: 8px; accent-color: var(--accent); }

        @media (max-width: 720px) {
            .checklist-table thead { display: none; }
            .checklist-table tr { display: block; padding: 8px 0; border-bottom: 1px solid var(--border); }
            .checklist-table td { display: block; border: none; padding: 4px 6px; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ToolbarActions" runat="server">
    <a class="btn btn-secondary" href="BusMaintenance.aspx">Log a Job</a>
    <a class="btn btn-secondary" href="Dashboard.aspx">Dashboard</a>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="MainContent" runat="server">

    <div class="maintenance-container">

        <%-- ============================================================
             INSPECTION CHECKLIST
             Every item starts at Pass, so a clean bus is a few seconds of
             work: change only what failed. The condition rating is worked
             out from the results - it is never typed or chosen.
             ============================================================ --%>
        <div class="form-container">

            <h2>Walk-around Inspection</h2>

            <p class="section-note checklist-block">
                Mark anything that is not right as <strong>Fail</strong> and say what is wrong.
                Items marked <span class="item-critical">critical</span> make the bus
                <strong>Unroadworthy</strong> on their own.
            </p>

            <label>Select Bus</label>
            <asp:DropDownList ID="ddlBus" runat="server" CssClass="input"></asp:DropDownList>

            <label>Inspection Date</label>
            <asp:TextBox ID="txtDate" runat="server" TextMode="Date" CssClass="input"></asp:TextBox>

            <div class="checklist-block">
                <table class="checklist-table" id="inspectionChecklist">
                    <thead>
                        <tr>
                            <th>Check</th>
                            <th>Result</th>
                            <th>What is wrong</th>
                        </tr>
                    </thead>
                    <tbody>
                        <asp:Repeater ID="rptChecklist" runat="server">
                            <ItemTemplate>
                                <tr data-critical='<%# ((ForteBusDepot.Core.Maintenance.ChecklistItem)Container.DataItem).Critical ? "1" : "0" %>'>
                                    <td>
                                        <asp:HiddenField ID="hfItemName" runat="server"
                                            Value='<%# ((ForteBusDepot.Core.Maintenance.ChecklistItem)Container.DataItem).Name %>' />
                                        <span class="item-name"><%# Server.HtmlEncode(((ForteBusDepot.Core.Maintenance.ChecklistItem)Container.DataItem).Name) %></span>
                                        <%# ((ForteBusDepot.Core.Maintenance.ChecklistItem)Container.DataItem).Critical ? "<span class=\"item-critical\">critical</span>" : "" %>
                                    </td>
                                    <td>
                                        <asp:RadioButtonList ID="rblResult" runat="server"
                                            RepeatDirection="Horizontal"
                                            RepeatLayout="Flow"
                                            CssClass="check-choice">
                                            <asp:ListItem Text="Pass" Value="Pass" Selected="True"></asp:ListItem>
                                            <asp:ListItem Text="Fail" Value="Fail"></asp:ListItem>
                                            <asp:ListItem Text="N/A" Value="N/A"></asp:ListItem>
                                        </asp:RadioButtonList>
                                    </td>
                                    <td>
                                        <asp:TextBox ID="txtItemNote" runat="server" CssClass="input item-note"
                                            MaxLength="255" placeholder="Only needed if it failed"></asp:TextBox>
                                    </td>
                                </tr>
                            </ItemTemplate>
                        </asp:Repeater>
                    </tbody>
                </table>

                <div class="rating-preview">
                    Condition from these results:
                    <span id="ratingPreview" class="pill pill-ok">Good</span>
                </div>
            </div>

            <label>General Notes</label>
            <asp:TextBox ID="txtNotes" runat="server"
                TextMode="MultiLine" Rows="3" CssClass="input"
                MaxLength="255"
                placeholder="Optional - anything the checklist does not cover."></asp:TextBox>

            <asp:CheckBox ID="chkCreateJob" runat="server" CssClass="check-option" Checked="true"
                Text="Open a repair job for the failed items" />

            <asp:Button ID="btnSave" runat="server"
                Text="Save Inspection"
                CssClass="btn"
                OnClick="btnSave_Click" />

            <asp:Label ID="lblMessage" runat="server"></asp:Label>

        </div>

        <%-- ============================================================
             INSPECTION HISTORY
             ============================================================ --%>
        <div class="dash-section">

            <h2>Inspection History
                <span class="count">
                    <asp:Literal ID="litInspectionCount" runat="server" Text="" /></span>
            </h2>

            <asp:GridView ID="gvInspections" runat="server"
                AutoGenerateColumns="False"
                GridLines="None"
                CssClass="table"
                EmptyDataText="No inspections have been recorded yet.">

                <Columns>
                    <asp:BoundField DataField="BusNumber" HeaderText="Bus" />

                    <asp:TemplateField HeaderText="Condition">
                        <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.ConditionPill(Eval("ConditionRating")) %></ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Failed Items">
                        <ItemTemplate><%# ForteBusDepot.Web.MaintenanceChecklist.FailedCell(Eval("FailedItems"), Eval("ChecklistCount")) %></ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Notes">
                        <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.Excerpt(Eval("Description"), 60) %></ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Inspected">
                        <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.DateCell(Eval("MaintenanceDate")) %></ItemTemplate>
                    </asp:TemplateField>
                </Columns>

            </asp:GridView>

        </div>

    </div>

    <script type="text/javascript">
        // Mirrors MaintenanceChecklist.DeriveRating so the technician sees the
        // rating before saving. The server works it out again on save; this is
        // only a preview.
        (function () {
            var table = document.getElementById('inspectionChecklist');
            var preview = document.getElementById('ratingPreview');
            if (!table || !preview) return;

            var POOR_THRESHOLD = 3;   // = MaintenanceChecklist.PoorThreshold

            function refresh() {
                var rows = table.querySelectorAll('tbody tr');
                var critical = 0, other = 0;

                for (var i = 0; i < rows.length; i++) {
                    var failed = rows[i].querySelector('input[type=radio][value="Fail"]:checked');
                    rows[i].classList.toggle('is-failed', !!failed);
                    if (!failed) continue;
                    if (rows[i].getAttribute('data-critical') === '1') critical++; else other++;
                }

                var text = 'Good', css = 'pill-ok';
                if (critical > 0) { text = 'Unroadworthy'; css = 'pill-crit'; }
                else if (other >= POOR_THRESHOLD) { text = 'Poor'; css = 'pill-crit'; }
                else if (other > 0) { text = 'Fair'; css = 'pill-warn'; }

                preview.textContent = text;
                preview.className = 'pill ' + css;
            }

            table.addEventListener('change', refresh);
            refresh();
        })();
    </script>

</asp:Content>
