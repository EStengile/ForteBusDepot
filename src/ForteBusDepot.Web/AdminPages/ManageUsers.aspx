<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/Admin.Master" AutoEventWireup="true" CodeBehind="ManageUsers.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.ManageUsers" %>
<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Users
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <div class="dashboard-container dashboard-home">

        <div class="admin-page-head">
            <div class="admin-page-title-row">
                <div class="admin-page-icon" aria-hidden="true">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/>
                        <circle cx="9" cy="7" r="4"/>
                        <path d="M23 21v-2a4 4 0 0 0-3-3.87"/>
                        <path d="M16 3.13a4 4 0 0 1 0 7.75"/>
                    </svg>
                </div>
                <div class="admin-page-title-text">
                    <h1>Manage users</h1>
                </div>
            </div>
            <span class="admin-page-divider" aria-hidden="true"></span>
        </div>

        <div class="card-row card-row--compact">

            <article class="dash-stat dash-stat--accent">
                <div class="dash-stat-icon">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/>
                        <circle cx="9" cy="7" r="4"/>
                        <path d="M23 21v-2a4 4 0 0 0-3-3.87"/>
                        <path d="M16 3.13a4 4 0 0 1 0 7.75"/>
                    </svg>
                </div>
                <div class="dash-stat-body">
                    <div class="dash-stat-label">Total users</div>
                    <asp:Label ID="lblTotalUsers" runat="server" CssClass="dash-stat-value" Text="0" />
                    <div class="dash-stat-meta">All depot accounts</div>
                </div>
            </article>

            <article class="dash-stat dash-stat--success">
                <div class="dash-stat-icon">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <path d="M22 11.08V12a10 10 0 1 1-5.93-9.14"/>
                        <polyline points="22 4 12 14.01 9 11.01"/>
                    </svg>
                </div>
                <div class="dash-stat-body">
                    <div class="dash-stat-label">Active</div>
                    <asp:Label ID="lblActiveUsers" runat="server" CssClass="dash-stat-value" Text="0" />
                    <div class="dash-stat-meta">Can sign in</div>
                </div>
            </article>

            <article class="dash-stat dash-stat--navy">
                <div class="dash-stat-icon">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <circle cx="12" cy="12" r="10"/>
                        <line x1="12" y1="8" x2="12" y2="12"/>
                        <line x1="12" y1="16" x2="12.01" y2="16"/>
                    </svg>
                </div>
                <div class="dash-stat-body">
                    <div class="dash-stat-label">Inactive</div>
                    <asp:Label ID="lblInactiveUsers" runat="server" CssClass="dash-stat-value" Text="0" />
                    <div class="dash-stat-meta">Deactivated</div>
                </div>
            </article>

        </div>

        <div class="layout-split">

            <div class="admin-form-wrap">
                <div class="dash-section-head">
                    <h2>New user</h2>
                </div>

            <div class="admin-panel">
                <div class="admin-form-grid">
                    <div class="field-pair">
                        <div>
                            <label>Full name</label>
                            <asp:TextBox ID="txtName" runat="server" CssClass="admin-input" placeholder="e.g. Thabo Mokoena" />
                        </div>
                        <div>
                            <label>Role</label>
                            <asp:DropDownList ID="ddlRole" runat="server" CssClass="admin-input" />
                            <%-- SPEC 1.3: driver accounts are provisioned under Manage Drivers so the
                                 licence details are captured in the same transaction as the account.
                                 BusDriver is therefore filtered out of this list in LoadRoles(). --%>
                            <p class="field-hint">Driver accounts are created under
                                <a href="<%= ResolveUrl("~/DepotManager/ManageDrivers.aspx") %>">Manage Drivers</a>,
                                where the licence details are captured with the account.</p>
                        </div>
                    </div>
                    <div class="field-pair">
                        <div>
                            <label>Email</label>
                            <asp:TextBox ID="txtEmail" runat="server" CssClass="admin-input" TextMode="Email" placeholder="name@fortedepot.co.za" />
                        </div>
                        <div>
                            <label>Phone</label>
                            <asp:TextBox ID="txtPhone" runat="server" CssClass="admin-input" placeholder="+27 ..." />
                        </div>
                    </div>
                    <div class="field-pair">
                        <div>
                            <label>Username</label>
                            <asp:TextBox ID="txtUsername" runat="server" CssClass="admin-input" placeholder="username" />
                        </div>
                        <div>
                            <label>Password</label>
                            <div class="password-input-wrap">
                                <asp:TextBox ID="txtPassword" runat="server" CssClass="admin-input"
                                    TextMode="Password" ClientIDMode="Static" placeholder="********" />
                                <button type="button" class="password-toggle" data-for="txtPassword"
                                    aria-label="Show password" aria-pressed="false">
                                    <svg class="pw-icon pw-icon--show" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true">
                                        <path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z"/>
                                        <circle cx="12" cy="12" r="3"/>
                                    </svg>
                                    <svg class="pw-icon pw-icon--hide" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true" hidden>
                                        <path d="M17.94 17.94A10.07 10.07 0 0 1 12 20c-7 0-11-8-11-8a18.45 18.45 0 0 1 5.06-5.94"/>
                                        <path d="M9.9 4.24A9.12 9.12 0 0 1 12 4c7 0 11 8 11 8a18.5 18.5 0 0 1-2.16 3.19"/>
                                        <line x1="1" y1="1" x2="23" y2="23"/>
                                    </svg>
                                </button>
                            </div>
                        </div>
                    </div>
                </div>

                <p class="admin-form-actions">
                    <asp:Button ID="btnCreate" runat="server"
                        Text="Create user"
                        CssClass="btn btn-create-user"
                        OnClick="btnCreate_Click" />
                </p>

                <asp:Label ID="lblMsg" runat="server" Visible="false" />
            </div>

            </div><!-- /admin-form-wrap -->

            <div class="dash-section dash-section--table">

                <div class="dash-section-head">
                    <h2>All users</h2>
                    <span class="tag"><asp:Literal ID="litUserCountTag" runat="server" Text="0 accounts" /></span>
                </div>

                <%-- PASSWORD RESET (November 2026) - shown after Reset password is
                     selected on a row. --%>
                <asp:Panel ID="pnlReset" runat="server" Visible="false" CssClass="admin-panel" style="margin-bottom:16px;">
                    <asp:HiddenField ID="hfResetUserId" runat="server" />
                    <h3 style="margin:0 0 4px; font-size:.95rem;">Reset password</h3>
                    <p style="margin:0 0 12px; font-size:.8rem; opacity:.85;">
                        For <asp:Literal ID="litResetWho" runat="server" />. Tell the user their new password once it is saved.
                    </p>
                    <div class="field-pair">
                        <div>
                            <label>New password</label>
                            <asp:TextBox ID="txtNewPassword" runat="server" CssClass="admin-input"
                                TextMode="Password" placeholder="At least 8 characters" />
                        </div>
                        <div>
                            <label>Confirm new password</label>
                            <asp:TextBox ID="txtConfirmNewPassword" runat="server" CssClass="admin-input"
                                TextMode="Password" placeholder="Repeat the password" />
                        </div>
                    </div>
                    <p class="admin-form-actions">
                        <asp:Button ID="btnConfirmReset" runat="server" Text="Save new password"
                            CssClass="btn btn-create-user" OnClick="btnConfirmReset_Click" />
                        <asp:Button ID="btnCancelReset" runat="server" Text="Cancel"
                            CssClass="btn-table btn-table--warn" CausesValidation="false"
                            OnClick="btnCancelReset_Click" />
                    </p>
                </asp:Panel>

                <div class="table-card">
                    <asp:GridView ID="gvUsers" runat="server"
                        CssClass="admin-table"
                        AutoGenerateColumns="False"
                        DataKeyNames="UserID"
                        GridLines="None"
                        ShowHeaderWhenEmpty="true"
                        EmptyDataText="No users found."
                        OnRowCommand="gvUsers_RowCommand">

                        <Columns>
                            <asp:BoundField DataField="FullName" HeaderText="Name" />
                            <asp:BoundField DataField="Email" HeaderText="Email" />
                            <asp:BoundField DataField="RoleName" HeaderText="Role" />
                            <asp:TemplateField HeaderText="Status">
                                <ItemTemplate>
                                    <span class='<%# (bool)Eval("IsActive") ? "badge badge--ok" : "badge badge--off" %>'>
                                        <%# (bool)Eval("IsActive") ? "Active" : "Inactive" %>
                                    </span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="">
                                <ItemTemplate>
                                    <asp:Button runat="server"
                                        Text='<%# (bool)Eval("IsActive") ? "Deactivate" : "Reactivate" %>'
                                        CommandName="ToggleStatus"
                                        CommandArgument='<%# Eval("UserID") %>'
                                        CssClass='<%# (bool)Eval("IsActive") ? "btn-table btn-table--warn" : "btn-table btn-table--ok" %>'
                                        />
                                    <asp:Button runat="server"
                                        Text="Reset password"
                                        CommandName="StartReset"
                                        CommandArgument='<%# Eval("UserID") %>'
                                        CssClass="btn-table btn-table--ok"
                                        CausesValidation="false" />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>

                    </asp:GridView>
                </div>

            </div>

        </div><!-- /layout-split -->

    </div>

    <style>
        .field-hint {
            margin: 6px 0 0;
            font-size: .76rem;
            line-height: 1.4;
            color: var(--muted);
        }
        .field-hint a { color: var(--accent, #f0b429); text-decoration: underline; }
    </style>

    <script>
        document.addEventListener('DOMContentLoaded', function () {
            document.querySelectorAll('.password-toggle').forEach(function (btn) {
                var id = btn.getAttribute('data-for');
                var input = document.getElementById(id);
                if (!input) return;
                var iconShow = btn.querySelector('.pw-icon--show');
                var iconHide = btn.querySelector('.pw-icon--hide');
                function setRevealed(revealed) {
                    input.type = revealed ? 'text' : 'password';
                    if (iconShow) iconShow.hidden = revealed;
                    if (iconHide) iconHide.hidden = !revealed;
                    btn.setAttribute('aria-label', revealed ? 'Hide password' : 'Show password');
                    btn.setAttribute('aria-pressed', revealed ? 'true' : 'false');
                }
                btn.addEventListener('click', function () {
                    setRevealed(input.type === 'password');
                });
            });
        });
    </script>

</asp:Content>
