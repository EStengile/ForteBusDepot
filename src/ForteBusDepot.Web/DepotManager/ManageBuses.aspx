<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/DepotManager.Master" AutoEventWireup="true" CodeBehind="ManageBuses.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.ManageBuses" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page-header">
        <div>
            <div class="page-title">Manage Buses</div>
            <div class="page-subtitle">Add, update, and manage fleet buses</div>
        </div>

        <asp:Button ID="btnShowAdd" runat="server" Text="+ Add Bus"
            CssClass="btn btn-primary" OnClick="btnShowAdd_Click" />
    </div>

    <!-- MESSAGE -->
    <asp:Label ID="lblMsg" runat="server" />

    <div class="grid-2">

        <!-- FORM PANEL -->
        <div class="card">
            <div class="card-title">
                <i class="ti ti-bus"></i> Bus Details
            </div>

            <asp:HiddenField ID="hfBusID" runat="server" />

            <div class="form-group">
                <label class="form-label">Bus Number</label>
                <asp:TextBox ID="txtBusNumber" runat="server" CssClass="form-control" />
            </div>

            <div class="form-group">
                <label class="form-label">Registration Number</label>
                <asp:TextBox ID="txtRegNumber" runat="server" CssClass="form-control" />
            </div>

            <div class="form-group">
                <label class="form-label">Capacity</label>
                <asp:TextBox ID="txtCapacity" runat="server" CssClass="form-control" TextMode="Number" />
            </div>

            <div class="form-group">
                <label class="form-label">Model</label>
                <asp:TextBox ID="txtModel" runat="server" CssClass="form-control" />
            </div>

            <div class="form-group">
                <label class="form-label">Year Manufactured</label>
                <asp:TextBox ID="txtYear" runat="server" CssClass="form-control" TextMode="Number" />
            </div>

            <div class="form-group">
                <label class="form-label">Fuel Type</label>
                <asp:DropDownList ID="ddlFuel" runat="server" CssClass="form-control">
                    <asp:ListItem>Diesel</asp:ListItem>
                    <asp:ListItem>Petrol</asp:ListItem>
                    <asp:ListItem>Electric</asp:ListItem>
                </asp:DropDownList>
            </div>

            <div class="form-group">
                <label class="form-label">Status</label>
                <asp:DropDownList ID="ddlStatus" runat="server" CssClass="form-control">
                    <asp:ListItem>Active</asp:ListItem>
                    <asp:ListItem>Inactive</asp:ListItem>
                    <asp:ListItem>Maintenance</asp:ListItem>
                    <%-- Spec 1.7: soft-delete target. A retired bus keeps its history but
                         disappears from the schedule dropdowns. --%>
                    <asp:ListItem>Retired</asp:ListItem>
                </asp:DropDownList>
            </div>

            <asp:Button ID="btnSave" runat="server" Text="Save Bus"
                CssClass="btn btn-primary" OnClick="btnSave_Click" />

            <asp:Button ID="btnClear" runat="server" Text="Clear"
                CssClass="btn btn-clear" OnClick="btnClear_Click" />
        </div>

        <!-- TABLE -->
        <div class="card">
            <div class="card-title">
                <i class="ti ti-list"></i> Bus Fleet
            </div>

            <asp:GridView ID="gvBuses" runat="server"
                AutoGenerateColumns="False"
                CssClass="tbl"
                OnRowCommand="gvBuses_RowCommand">

                <Columns>

                    <asp:BoundField DataField="BusNumber" HeaderText="Bus #" />
                    <asp:BoundField DataField="RegistrationNumber" HeaderText="Reg #" />
                    <asp:BoundField DataField="Capacity" HeaderText="Capacity" />
                    <asp:BoundField DataField="Model" HeaderText="Model" />
                    <asp:BoundField DataField="FuelType" HeaderText="Fuel" />
                    <asp:BoundField DataField="Status" HeaderText="Status" />

                    <asp:TemplateField HeaderText="Actions">
                        <ItemTemplate>

                            <asp:LinkButton ID="btnEdit" runat="server"
                                Text="Edit"
                                CommandName="EditBus"
                                CommandArgument='<%# Eval("BusID") %>'
                                CssClass="btn btn-act btn-edit" />

                            <asp:LinkButton ID="btnDelete" runat="server"
                                Text="Delete"
                                CommandName="DeleteBus"
                                CommandArgument='<%# Eval("BusID") %>'
                                CssClass="btn btn-act btn-danger"
                                OnClientClick="return confirm('Delete this bus?');" />

                        </ItemTemplate>
                    </asp:TemplateField>

                </Columns>
            </asp:GridView>

        </div>

    </div>

</asp:Content>
