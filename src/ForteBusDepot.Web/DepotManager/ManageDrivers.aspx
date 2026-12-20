<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/DepotManager.Master" AutoEventWireup="true" CodeBehind="ManageDrivers.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.ManageDrivers" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <!-- PAGE HEADER -->
    <div class="page-header">

        <div>
            <div class="page-title">
                MANAGE DRIVERS
            </div>

            <div class="page-subtitle">
                REGISTER, UPDATE, AND MONITOR DRIVER INFORMATION
            </div>
        </div>

    </div>

    <!-- SUCCESS MESSAGE -->
    <asp:Panel ID="pnlSuccess" runat="server" Visible="false" CssClass="msg-success">
        <i class="ti ti-circle-check"></i>
        <asp:Label ID="lblSuccess" runat="server"></asp:Label>
    </asp:Panel>

    <!-- ERROR MESSAGE -->
    <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="msg-error">
        <i class="ti ti-alert-circle"></i>
        <asp:Label ID="lblError" runat="server"></asp:Label>
    </asp:Panel>

    <!-- ADD DRIVER FORM -->
    <div class="card" style="margin-bottom:24px;">

        <div class="card-title">
            <i class="ti ti-user-plus"></i>
            <asp:Literal ID="litFormTitle" runat="server" Text="REGISTER NEW DRIVER" />
        </div>

        <%-- Set when an existing account is being completed rather than a new driver
             registered. Empty means "register new driver". --%>
        <asp:HiddenField ID="hfCompleteUserId" runat="server" />

        <asp:Panel ID="pnlCompleting" runat="server" Visible="false" CssClass="msg-warn">
            <i class="ti ti-info-circle"></i>
            <asp:Label ID="lblCompleting" runat="server"></asp:Label>
            <asp:LinkButton ID="btnCancelComplete" runat="server"
                Text="CANCEL"
                CssClass="btn"
                style="margin-left:12px;"
                CausesValidation="false"
                OnClick="btnCancelComplete_Click"></asp:LinkButton>
        </asp:Panel>

        <div class="grid-2">

            <!-- FULL NAME -->
            <div class="form-group">
                <label class="form-label">FULL NAME</label>

                <asp:TextBox
                    ID="txtFullName"
                    runat="server"
                    CssClass="form-control">
                </asp:TextBox>
            </div>

            <!-- PHONE -->
            <div class="form-group">
                <label class="form-label">PHONE NUMBER</label>

                <asp:TextBox
                    ID="txtPhone"
                    runat="server"
                    CssClass="form-control">
                </asp:TextBox>
            </div>

            <!-- EMAIL -->
            <div class="form-group">
                <label class="form-label">EMAIL ADDRESS</label>

                <asp:TextBox
                    ID="txtEmail"
                    runat="server"
                    CssClass="form-control"
                    TextMode="Email">
                </asp:TextBox>
            </div>

            <!-- USERNAME -->
            <div class="form-group">
                <label class="form-label">USERNAME</label>

                <asp:TextBox
                    ID="txtUsername"
                    runat="server"
                    CssClass="form-control">
                </asp:TextBox>
            </div>

            <!-- PASSWORD -->
            <div class="form-group">
                <label class="form-label">PASSWORD</label>

                <asp:TextBox
                    ID="txtPassword"
                    runat="server"
                    CssClass="form-control"
                    TextMode="Password">
                </asp:TextBox>
            </div>

            <!-- LICENSE NUMBER -->
            <div class="form-group">
                <label class="form-label">LICENSE NUMBER</label>

                <asp:TextBox
                    ID="txtLicense"
                    runat="server"
                    CssClass="form-control">
                </asp:TextBox>
            </div>

            <!-- LICENSE EXPIRY -->
            <div class="form-group">
                <label class="form-label">LICENSE EXPIRY DATE</label>

                <asp:TextBox
                    ID="txtLicenseExpiry"
                    runat="server"
                    CssClass="form-control"
                    TextMode="Date">
                </asp:TextBox>
            </div>

            <!-- STATUS -->
            <div class="form-group">
                <label class="form-label">STATUS</label>

                <asp:DropDownList
                    ID="ddlStatus"
                    runat="server"
                    CssClass="form-control">

                    <asp:ListItem Text="Available" Value="Available"></asp:ListItem>
                    <asp:ListItem Text="Assigned" Value="Assigned"></asp:ListItem>
                    <asp:ListItem Text="On Leave" Value="On Leave"></asp:ListItem>

                </asp:DropDownList>
            </div>

        </div>

        <!-- ADDRESS -->
        <div class="form-group">

            <label class="form-label">
                ADDRESS
            </label>

            <asp:TextBox
                ID="txtAddress"
                runat="server"
                CssClass="form-control"
                TextMode="MultiLine"
                Rows="3">
            </asp:TextBox>

        </div>

        <!-- BUTTON -->
        <div style="margin-top:10px;">

            <asp:Button
                ID="btnSaveDriver"
                runat="server"
                Text="REGISTER DRIVER"
                CssClass="btn btn-primary"
                OnClick="btnSaveDriver_Click" />

        </div>

    </div>

    <%--
        ACCOUNTS AWAITING A DRIVER PROFILE
        A driver is two rows - dbo.Users and dbo.Drivers. Manage Users writes only the
        first, so before spec 1.3 was enforced there it was possible to create a
        BusDriver account with no Drivers row. Such an account is invisible in the grid
        below (INNER JOIN) and cannot be assigned a trip. This panel surfaces those
        accounts instead of leaving them stranded, and disappears when there are none.
    --%>
    <asp:Panel ID="pnlOrphans" runat="server" Visible="false" CssClass="card" style="margin-bottom:24px;">

        <div class="card-title">
            <i class="ti ti-alert-triangle"></i>
            ACCOUNTS AWAITING A DRIVER PROFILE
        </div>

        <p style="margin:0 0 14px; font-size:.82rem; line-height:1.5;">
            These accounts hold the BusDriver role but have no driver record, so they cannot be
            assigned to a trip and do not appear in the registered list below. Complete the
            profile to capture the licence details, or deactivate the account under Manage Users.
        </p>

        <asp:GridView
            ID="gvOrphans"
            runat="server"
            AutoGenerateColumns="False"
            CssClass="tbl"
            GridLines="None"
            DataKeyNames="UserID"
            OnRowCommand="gvOrphans_RowCommand">

            <Columns>

                <asp:BoundField DataField="FullName" HeaderText="FULL NAME" />
                <asp:BoundField DataField="Email" HeaderText="EMAIL" />
                <asp:BoundField DataField="PhoneNumber" HeaderText="PHONE" />

                <asp:BoundField
                    DataField="DateCreated"
                    HeaderText="ACCOUNT CREATED"
                    DataFormatString="{0:dd MMM yyyy}" />

                <asp:TemplateField HeaderText="ACTIONS">
                    <ItemTemplate>
                        <asp:LinkButton
                            ID="btnComplete"
                            runat="server"
                            CssClass="btn btn-act btn-edit"
                            Text="COMPLETE PROFILE"
                            CommandName="CompleteProfile"
                            CommandArgument='<%# Eval("UserID") %>'
                            CausesValidation="false">
                        </asp:LinkButton>
                    </ItemTemplate>
                </asp:TemplateField>

            </Columns>

        </asp:GridView>

    </asp:Panel>

    <%-- EDIT LICENCE DETAILS (November 2026) - opened by EDIT on a driver row.
         Only the driver record changes; the account is left as it is. --%>
    <asp:Panel ID="pnlEditDriver" runat="server" Visible="false" CssClass="card" style="margin-bottom:24px;">

        <div class="card-title">
            <i class="ti ti-pencil"></i>
            EDIT LICENCE DETAILS &mdash; <asp:Literal ID="litEditDriverName" runat="server" />
        </div>

        <asp:HiddenField ID="hfEditDriverId" runat="server" />

        <div class="grid-2">
            <div class="form-group">
                <label class="form-label">LICENSE NUMBER</label>
                <asp:TextBox ID="txtEditLicense" runat="server" CssClass="form-control" MaxLength="50"></asp:TextBox>
            </div>
            <div class="form-group">
                <label class="form-label">LICENSE EXPIRY DATE</label>
                <asp:TextBox ID="txtEditExpiry" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox>
            </div>
            <div class="form-group">
                <label class="form-label">STATUS</label>
                <asp:DropDownList ID="ddlEditStatus" runat="server" CssClass="form-control"></asp:DropDownList>
            </div>
        </div>

        <div class="form-group">
            <label class="form-label">ADDRESS</label>
            <asp:TextBox ID="txtEditAddress" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="3"></asp:TextBox>
        </div>

        <div style="margin-top:10px;">
            <asp:Button ID="btnSaveEdit" runat="server" Text="SAVE CHANGES" CssClass="btn btn-primary"
                OnClick="btnSaveEdit_Click" />
            <asp:Button ID="btnCancelEdit" runat="server" Text="CANCEL" CssClass="btn"
                CausesValidation="false" OnClick="btnCancelEdit_Click" />
        </div>

    </asp:Panel>

    <!-- DRIVERS TABLE -->
    <div class="card">

        <div class="card-title">
            <i class="ti ti-users"></i>
            REGISTERED DRIVERS
        </div>

        <asp:GridView
            ID="gvDrivers"
            runat="server"
            AutoGenerateColumns="False"
            CssClass="tbl"
            GridLines="None"
            ShowHeaderWhenEmpty="true"
            EmptyDataText="No drivers registered yet."
            DataKeyNames="DriverID">

            <Columns>

                <asp:BoundField
                    DataField="FullName"
                    HeaderText="FULL NAME" />

                <asp:BoundField
                    DataField="PhoneNumber"
                    HeaderText="PHONE" />

                <asp:BoundField
                    DataField="Email"
                    HeaderText="EMAIL" />

                <asp:BoundField
                    DataField="LicenseNumber"
                    HeaderText="LICENSE" />

                <asp:BoundField
                    DataField="Status"
                    HeaderText="STATUS" />

                <asp:BoundField
                    DataField="LicenseExpiryDate"
                    HeaderText="EXPIRY DATE"
                    DataFormatString="{0:dd MMM yyyy}" />

                <asp:TemplateField HeaderText="ACTIONS">

                    <ItemTemplate>

                        <asp:LinkButton
                            ID="btnDelete"
                            runat="server"
                            CssClass="btn btn-act btn-danger"
                            Text="DELETE"
                            CommandArgument='<%# Eval("DriverID") %>'
                            OnClientClick="return confirm('Remove this driver? Drivers with trip history are retired, not deleted.');"
                            OnClick="btnDelete_Click">
                        </asp:LinkButton>

                        <asp:LinkButton
                            ID="btnEditDriver"
                            runat="server"
                            CssClass="btn btn-act btn-edit"
                            Text="EDIT"
                            CommandArgument='<%# Eval("DriverID") %>'
                            CausesValidation="false"
                            OnClick="btnEditDriver_Click">
                        </asp:LinkButton>

                    </ItemTemplate>

                </asp:TemplateField>

            </Columns>

        </asp:GridView>

    </div>

</asp:Content>
