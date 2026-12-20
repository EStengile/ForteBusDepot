<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/DepotManager.Master" AutoEventWireup="true" CodeBehind="AssignSchedules.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.AssignSchedules" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <style>
        /* Addendum A section A1 - inline guidance for the derived fields. Scoped
           here so the page does not depend on a class existing in the shared sheet. */
        .form-hint {
            display: block;
            margin-top: 6px;
            font-size: .82rem;
            line-height: 1.45;
            color: #8A9BB5;
        }
        .form-hint:empty { display: none; }

        /* The schedule list carries eight columns inside a half-width card.
           The short columns - bus number, date and the two times - are held on
           one line; only the driver and route names are allowed to wrap, which
           is what keeps the list inside the card instead of over its edge. */
        .table-scroll .tbl th:nth-child(1),
        .table-scroll .tbl td:nth-child(1),
        .table-scroll .tbl th:nth-child(4),
        .table-scroll .tbl td:nth-child(4),
        .table-scroll .tbl th:nth-child(5),
        .table-scroll .tbl td:nth-child(5),
        .table-scroll .tbl th:nth-child(6),
        .table-scroll .tbl td:nth-child(6) {
            white-space: nowrap;
        }
        .form-hint.hint-live { color: #7FE3B0; }
    </style>

    <!-- PAGE HEADER -->
    <div class="page-header">

        <div>
            <div class="page-title">Assign Schedules</div>
            <div class="page-subtitle">
                Assign buses, drivers and routes
            </div>
        </div>

        <asp:Button ID="btnNew"
            runat="server"
            Text="+ New Schedule"
            CssClass="btn btn-primary"
            OnClick="btnNew_Click" />

    </div>

    <!-- MESSAGE -->
    <asp:Label ID="lblMessage" runat="server"></asp:Label>

    <!-- STATS -->
    <div class="grid-4" style="margin-bottom:20px;">

        <div class="stat-card amber">
            <div class="stat-label">Total Schedules</div>
            <div class="stat-val">
                <asp:Label ID="lblTotal" runat="server" Text="0"></asp:Label>
            </div>
            <div class="stat-icon">
                <i class="ti ti-calendar-event"></i>
            </div>
        </div>

        <div class="stat-card green">
            <div class="stat-label">Scheduled</div>
            <div class="stat-val">
                <asp:Label ID="lblScheduled" runat="server" Text="0"></asp:Label>
            </div>
            <div class="stat-icon">
                <i class="ti ti-check"></i>
            </div>
        </div>

        <div class="stat-card blue">
            <div class="stat-label">Completed</div>
            <div class="stat-val">
                <asp:Label ID="lblCompleted" runat="server" Text="0"></asp:Label>
            </div>
            <div class="stat-icon">
                <i class="ti ti-road"></i>
            </div>
        </div>

        <div class="stat-card red">
            <div class="stat-label">Cancelled</div>
            <div class="stat-val">
                <asp:Label ID="lblCancelled" runat="server" Text="0"></asp:Label>
            </div>
            <div class="stat-icon">
                <i class="ti ti-x"></i>
            </div>
        </div>

    </div>

    <!-- MAIN GRID -->
    <div class="grid-2 grid-2--form-list">

        <!-- FORM -->
        <div class="card">

            <div class="card-title">
                <i class="ti ti-bus"></i>
                Schedule Assignment
            </div>

            <asp:HiddenField ID="hfScheduleID" runat="server" />
            <%-- "1" while the arrival time on screen is one this page estimated.
                 Cleared the moment the user edits that field themselves. --%>
            <asp:HiddenField ID="hfArrivalAuto" runat="server" />

            <!--
                ADDENDUM A section A1 - "prevent, don't validate".
                The field order is deliberate: route, then when, THEN which bus and
                driver. Once the window is known the two lists below can be filtered
                to what is actually free, so a clash is impossible to select rather
                than merely rejected on save.
            -->

            <!-- ROUTE -->
            <div class="form-group">
                <asp:Label runat="server" CssClass="form-label" AssociatedControlID="ddlRoute" Text="Route"></asp:Label>

                <asp:DropDownList ID="ddlRoute"
                    runat="server"
                    CssClass="form-control"
                    AutoPostBack="true"
                    OnSelectedIndexChanged="ddlRoute_SelectedIndexChanged">
                </asp:DropDownList>
            </div>

            <!-- WHEN -->
            <div class="grid-2">

                <div class="form-group">
                    <asp:Label runat="server" CssClass="form-label" AssociatedControlID="txtDepartureDate" Text="Departure date"></asp:Label>

                    <asp:TextBox ID="txtDepartureDate"
                        runat="server"
                        CssClass="form-control"
                        TextMode="Date"
                        AutoPostBack="true"
                        OnTextChanged="Slot_Changed">
                    </asp:TextBox>
                </div>

                <div class="form-group">
                    <asp:Label runat="server" CssClass="form-label" AssociatedControlID="txtDepartureTime" Text="Departure time"></asp:Label>

                    <asp:TextBox ID="txtDepartureTime"
                        runat="server"
                        CssClass="form-control"
                        TextMode="Time"
                        AutoPostBack="true"
                        OnTextChanged="Slot_Changed">
                    </asp:TextBox>
                </div>

            </div>

            <!-- ARRIVAL -->
            <div class="form-group">
                <asp:Label runat="server" CssClass="form-label" AssociatedControlID="txtArrivalTime" Text="Arrival time"></asp:Label>

                <asp:TextBox ID="txtArrivalTime"
                    runat="server"
                    CssClass="form-control"
                    TextMode="Time"
                    AutoPostBack="true"
                    OnTextChanged="Slot_Changed">
                </asp:TextBox>

                <asp:Label ID="lblArrivalHint" runat="server" CssClass="form-hint"></asp:Label>
            </div>

            <!-- AVAILABILITY NOTICE -->
            <asp:Label ID="lblSlotHint" runat="server" CssClass="form-hint"></asp:Label>

            <!-- BUS -->
            <div class="form-group">
                <asp:Label runat="server" CssClass="form-label" AssociatedControlID="ddlBus" Text="Bus"></asp:Label>

                <asp:DropDownList ID="ddlBus"
                    runat="server"
                    CssClass="form-control">
                </asp:DropDownList>
            </div>

            <!-- DRIVER -->
            <div class="form-group">
                <asp:Label runat="server" CssClass="form-label" AssociatedControlID="ddlDriver" Text="Driver"></asp:Label>

                <asp:DropDownList ID="ddlDriver"
                    runat="server"
                    CssClass="form-control">
                </asp:DropDownList>
            </div>

            <!--
                REPEAT (operations pass) - a trip that runs every weekday is assigned
                once, not twenty times. Only offered while CREATING: an existing trip
                is one row and is edited as one row. Dates on which the chosen bus or
                driver is already booked are skipped and listed, never double-booked.
            -->
            <asp:Panel ID="pnlRepeat" runat="server">
                <div class="grid-2">

                    <div class="form-group">
                        <asp:Label runat="server" CssClass="form-label" AssociatedControlID="ddlRepeat" Text="Repeat"></asp:Label>

                        <asp:DropDownList ID="ddlRepeat"
                            runat="server"
                            CssClass="form-control"
                            AutoPostBack="true"
                            OnSelectedIndexChanged="Repeat_Changed">
                            <asp:ListItem Text="Once (this date only)" Value="ONCE" Selected="True"></asp:ListItem>
                            <asp:ListItem Text="Every day" Value="DAILY"></asp:ListItem>
                            <asp:ListItem Text="Weekdays (Monday to Friday)" Value="WEEKDAYS"></asp:ListItem>
                            <asp:ListItem Text="Weekly (same day each week)" Value="WEEKLY"></asp:ListItem>
                        </asp:DropDownList>
                    </div>

                    <asp:Panel ID="pnlRepeatUntil" runat="server" CssClass="form-group" Visible="false">
                        <asp:Label runat="server" CssClass="form-label" AssociatedControlID="txtRepeatUntil" Text="Repeat until"></asp:Label>

                        <asp:TextBox ID="txtRepeatUntil"
                            runat="server"
                            CssClass="form-control"
                            TextMode="Date"
                            AutoPostBack="true"
                            OnTextChanged="Repeat_Changed">
                        </asp:TextBox>
                    </asp:Panel>

                </div>

                <asp:Label ID="lblRepeatHint" runat="server" CssClass="form-hint"></asp:Label>
            </asp:Panel>

            <!--
                STATUS - spec 4.4 / Addendum A section A1: a new trip is always
                'Scheduled', so the dropdown only appears while editing one that
                already exists. Nothing to choose on create means nothing to get wrong.
            -->
            <asp:Panel ID="pnlStatus" runat="server" Visible="false">
                <div class="form-group">
                    <asp:Label runat="server" CssClass="form-label" AssociatedControlID="ddlStatus" Text="Schedule status"></asp:Label>

                    <asp:DropDownList ID="ddlStatus"
                        runat="server"
                        CssClass="form-control">

                        <asp:ListItem>Scheduled</asp:ListItem>
                        <%-- InProgress is written by the driver's Start trip button
                             (Addendum A section A2). It is listed here so that editing a
                             running trip cannot silently reset it to Scheduled. --%>
                        <asp:ListItem>InProgress</asp:ListItem>
                        <asp:ListItem>Completed</asp:ListItem>
                        <asp:ListItem>Cancelled</asp:ListItem>

                    </asp:DropDownList>
                </div>
            </asp:Panel>

            <!-- BUTTONS -->
            <div style="display:flex; gap:10px;">

                <asp:Button ID="btnSave"
                    runat="server"
                    Text="Save Schedule"
                    CssClass="btn btn-primary"
                    OnClick="btnSave_Click" />

                <asp:Button ID="btnClear"
                    runat="server"
                    Text="Clear"
                    CssClass="btn btn-clear"
                    OnClick="btnClear_Click" />

            </div>

        </div>

        <!-- TABLE -->
        <div class="card">

            <div class="card-title">
                <i class="ti ti-list"></i>
                Assigned Schedules
            </div>

            <%-- ============================================================
                 CLEARING A ROW

                 A completed trip cannot be deleted - Tickets and the reports
                 depend on it, and spec 1.7 preserves history - but a list that
                 only ever grows stops being usable. Clearing hides the row and
                 records WHEN it was hidden (Schedules.HiddenAt). Nothing is
                 destroyed, and Show cleared brings it all back.

                 Only a Completed or Cancelled trip can be cleared. A live trip
                 disappearing from the schedule list is exactly the kind of thing
                 that loses a bus, so the button is not offered for one.
                 ============================================================ --%>
            <div class="list-toolbar">

                <asp:Label ID="lblClearedNote" runat="server" CssClass="list-note"></asp:Label>

                <div class="list-toolbar-actions">
                    <asp:Button ID="btnClearAllSchedules" runat="server"
                        Text="Clear all finished"
                        CssClass="btn"
                        CausesValidation="false"
                        OnClick="btnClearAllSchedules_Click"
                        OnClientClick="return confirm('Clear every completed and cancelled trip from this list? Nothing is deleted - Show cleared brings them back.');" />

                    <asp:Button ID="btnToggleCleared" runat="server"
                        Text="Show cleared"
                        CssClass="btn btn-primary"
                        CausesValidation="false"
                        OnClick="btnToggleCleared_Click" />
                </div>

            </div>

            <div class="table-scroll">

                <asp:GridView ID="gvSchedules"
                    runat="server"
                    AutoGenerateColumns="False"
                    CssClass="tbl"
                    OnRowCommand="gvSchedules_RowCommand"
                    OnRowDataBound="gvSchedules_RowDataBound"
                    EmptyDataText="No schedules to show. If you have cleared rows, choose Show cleared.">

                    <Columns>

                        <asp:BoundField DataField="BusNumber" HeaderText="Bus" />
                        <asp:BoundField DataField="DriverName" HeaderText="Driver" />
                        <asp:BoundField DataField="RouteName" HeaderText="Route" />
                        <asp:BoundField DataField="DepartureDate" HeaderText="Date"
                            DataFormatString="{0:dd MMM yyyy}" />
                        <asp:BoundField DataField="DepartureTime" HeaderText="Departure" />
                        <asp:BoundField DataField="ArrivalTime" HeaderText="Arrival" />

                        <asp:TemplateField HeaderText="Status">
                            <ItemTemplate>

                                <span class='badge
                                <%# Eval("Status").ToString() == "Scheduled" ? "badge-blue"
                                : Eval("Status").ToString() == "Completed" ? "badge-green"
                                : "badge-red" %>'>

                                    <%#: Eval("Status") %>

                                </span>

                            </ItemTemplate>
                        </asp:TemplateField>

                        <%-- Only ever populated while Show cleared is on. --%>

                        <asp:TemplateField HeaderText="Actions">
                            <ItemTemplate>

                                <asp:LinkButton ID="btnEdit"
                                    runat="server"
                                    Text="Edit"
                                    CssClass="btn btn-act btn-edit"
                                    CommandName="EditSchedule"
                                    CommandArgument='<%# Eval("ScheduleID") %>' />

                                <asp:LinkButton ID="btnDelete"
                                    runat="server"
                                    Text="Cancel Trip"
                                    CssClass="btn btn-act btn-danger"
                                    CommandName="DeleteSchedule"
                                    CommandArgument='<%# Eval("ScheduleID") %>'
                                    Visible='<%# Convert.ToString(Eval("Status")) != "Completed"
                                              && Convert.ToString(Eval("Status")) != "Cancelled" %>'
                                    OnClientClick="return confirm('Cancel this trip? The bus and driver become free for that slot.');" />

                                <%-- Clear on a finished trip that is still listed --%>
                                <asp:LinkButton ID="btnClearRow"
                                    runat="server"
                                    Text="Clear"
                                    CssClass="btn btn-act btn-clear"
                                    CommandName="ClearSchedule"
                                    CommandArgument='<%# Eval("ScheduleID") %>'
                                    ToolTip="Hide this finished trip from the list. Nothing is deleted."
                                    Visible='<%# Eval("HiddenAt") == DBNull.Value
                                              && (Convert.ToString(Eval("Status")) == "Completed"
                                               || Convert.ToString(Eval("Status")) == "Cancelled") %>' />

                                <%-- Restore, shown only while cleared rows are on screen --%>
                                <asp:LinkButton ID="btnRestoreRow"
                                    runat="server"
                                    Text="Restore"
                                    CssClass="btn btn-act btn-restore"
                                    CommandName="RestoreSchedule"
                                    CommandArgument='<%# Eval("ScheduleID") %>'
                                    ToolTip="Put this trip back on the list."
                                    Visible='<%# Eval("HiddenAt") != DBNull.Value %>' />

                            </ItemTemplate>
                        </asp:TemplateField>

                    </Columns>

                </asp:GridView>

            </div>

        </div>

    </div>

</asp:Content>
