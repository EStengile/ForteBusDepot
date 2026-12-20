<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/BusDriver.Master" AutoEventWireup="true" CodeBehind="MyProfile.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.MyProfile" %>

<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    My Profile
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="TopBarTitle" runat="server">
    My Profile
</asp:Content>
<asp:Content ID="Content3" ContentPlaceHolderID="TopBarBreadcrumb" runat="server">
    Profile
</asp:Content>

<%-- ============================================================
     Every .profile-* class this page used was missing from
     Styles/DriverTheme.css, so the whole screen rendered as plain
     text. The read-only view is now a definition list on the theme's
     card component; the create form uses form-group / form-control,
     which the page was already half using.

     Also fixed: the read-only panel's Email / Phone / Username labels
     were Label1, Label2 and Label3 and were never populated - the
     code-behind writes to lblEmail / lblPhone / lblUsername, which
     live in the OTHER panel. They are now named lblViewEmail /
     lblViewPhone / lblViewUsername and filled in both branches.
     ============================================================ --%>
<asp:Content ID="Content5" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        /* ---------- IDENTITY HEADER ---------- */
        .profile-header {
            display: flex;
            align-items: center;
            gap: 20px;
            padding: 24px 26px;
            margin-bottom: 22px;
            border-radius: var(--radius-md);
            background: linear-gradient(120deg, var(--navy-800) 0%, var(--navy-700) 100%);
            border: 1px solid rgba(232,160,32,0.16);
            box-shadow: var(--shadow-card);
        }

        .profile-avatar {
            width: 68px;
            height: 68px;
            flex-shrink: 0;
            border-radius: 50%;
            display: flex;
            align-items: center;
            justify-content: center;
            font-family: var(--font-display);
            font-weight: 800;
            font-size: 1.4rem;
            color: var(--teal-100);
            background: linear-gradient(135deg, var(--teal-500), var(--navy-700));
            border: 2px solid rgba(232,160,32,0.3);
        }

        .profile-name {
            font-family: var(--font-display);
            font-weight: 800;
            font-size: 1.5rem;
            color: var(--white);
            line-height: 1.2;
        }

        .profile-role {
            font-size: 0.75rem;
            letter-spacing: 0.12em;
            text-transform: uppercase;
            color: var(--teal-300);
            font-weight: 600;
            margin-top: 3px;
        }

        /* ---------- CARD GRID ---------- */
        .profile-grid {
            display: grid;
            grid-template-columns: repeat(2, 1fr);
            gap: 18px;
            align-items: start;
        }

        .profile-grid .full-width {
            grid-column: 1 / -1;
        }

        /* ---------- READ-ONLY FIELD ROWS ---------- */
        .field-list {
            display: grid;
            gap: 2px;
        }

        .field-row {
            display: flex;
            justify-content: space-between;
            align-items: baseline;
            gap: 18px;
            padding: 11px 0;
            border-bottom: 1px solid rgba(255,255,255,0.05);
        }

            .field-row:last-child {
                border-bottom: none;
            }

        .field-key {
            font-size: 0.7rem;
            letter-spacing: 0.11em;
            text-transform: uppercase;
            color: var(--grey-400);
            font-weight: 700;
            flex-shrink: 0;
        }

        .field-val {
            font-size: 0.9rem;
            color: var(--white);
            font-weight: 600;
            text-align: right;
            word-break: break-word;
        }

        .field-note {
            font-size: 0.76rem;
            color: var(--grey-600);
            margin-top: 12px;
            line-height: 1.5;
        }

        .field-error {
            display: block;
            font-size: 0.76rem;
            color: #f59292;
            margin-top: 6px;
        }

        .profile-message {
            display: block;
            font-size: 0.85rem;
            font-weight: 600;
            margin-bottom: 18px;
        }

        .profile-actions {
            display: flex;
            justify-content: flex-end;
            margin-top: 20px;
        }

        @media (max-width: 900px) {
            .profile-grid {
                grid-template-columns: 1fr;
            }

            .profile-header {
                flex-direction: column;
                text-align: center;
            }
        }
    </style>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="MainContent" runat="server">

    <!-- IDENTITY HEADER -->
    <div class="profile-header">
        <div class="profile-avatar">
            <asp:Label ID="lblInitials" runat="server" Text="--"></asp:Label>
        </div>
        <div>
            <div class="profile-name">
                <asp:Label ID="lblFullName" runat="server" Text="Full Name"></asp:Label>
            </div>
            <div class="profile-role">Bus Driver</div>
        </div>
    </div>

    <asp:Label ID="lblMessage" runat="server" CssClass="profile-message alert alert-success" Visible="false" />

    <%-- ============================================================
         READ-ONLY VIEW - shown when a Drivers row already exists.
         ============================================================ --%>
    <asp:Panel ID="pnlProfile" runat="server" Visible="false">

        <div class="profile-grid">

            <div class="card">
                <div class="card-title">Account Details</div>
                <div class="card-subtitle">Held on your user account, not your driver record.</div>

                <div class="field-list">
                    <div class="field-row">
                        <span class="field-key">Email</span>
                        <span class="field-val">
                            <asp:Label ID="lblViewEmail" runat="server" Text="&mdash;" /></span>
                    </div>
                    <div class="field-row">
                        <span class="field-key">Phone</span>
                        <span class="field-val">
                            <asp:Label ID="lblViewPhone" runat="server" Text="&mdash;" /></span>
                    </div>
                    <div class="field-row">
                        <span class="field-key">Username</span>
                        <span class="field-val">
                            <asp:Label ID="lblViewUsername" runat="server" Text="&mdash;" /></span>
                    </div>
                </div>

                <p class="field-note">To change these, ask the System Administrator &mdash; account details are managed in Manage Users.</p>
            </div>

            <div class="card">
                <div class="card-title">Driver Details</div>
                <div class="card-subtitle">Your licence and depot record.</div>

                <div class="field-list">
                    <div class="field-row">
                        <span class="field-key">Licence Number</span>
                        <span class="field-val">
                            <asp:Label ID="lblLicense" runat="server" Text="&mdash;" /></span>
                    </div>
                    <div class="field-row">
                        <span class="field-key">Expiry Date</span>
                        <span class="field-val">
                            <asp:Label ID="lblExpiry" runat="server" Text="&mdash;" /></span>
                    </div>
                    <div class="field-row">
                        <span class="field-key">Hire Date</span>
                        <span class="field-val">
                            <asp:Label ID="lblHireDate" runat="server" Text="&mdash;" /></span>
                    </div>
                    <div class="field-row">
                        <span class="field-key">Status</span>
                        <span class="field-val">
                            <asp:Label ID="lblStatus" runat="server" CssClass="badge badge-teal" Text="&mdash;" /></span>
                    </div>
                </div>
            </div>

            <div class="card full-width">
                <div class="card-title">Address</div>
                <div class="card-subtitle">Where the depot reaches you.</div>
                <div class="field-val" style="text-align: left;">
                    <asp:Label ID="lblAddress" runat="server" Text="&mdash;" />
                </div>
            </div>

        </div>

    </asp:Panel>

    <%-- ============================================================
         CREATE FORM - shown when the signed-in user has no Drivers row.
         ============================================================ --%>
    <asp:Panel ID="pnlForm" runat="server">

        <div class="alert alert-info">
            You do not have a driver record yet. Complete the details below to create one &mdash;
            your schedule and trip history only start once it exists.
        </div>

        <div class="profile-grid">

            <div class="card">
                <div class="card-title">Account Details</div>
                <div class="card-subtitle">Read-only.</div>

                <div class="field-list">
                    <div class="field-row">
                        <span class="field-key">Email</span>
                        <span class="field-val">
                            <asp:Label ID="lblEmail" runat="server" Text="&mdash;" /></span>
                    </div>
                    <div class="field-row">
                        <span class="field-key">Phone</span>
                        <span class="field-val">
                            <asp:Label ID="lblPhone" runat="server" Text="&mdash;" /></span>
                    </div>
                    <div class="field-row">
                        <span class="field-key">Username</span>
                        <span class="field-val">
                            <asp:Label ID="lblUsername" runat="server" Text="&mdash;" /></span>
                    </div>
                </div>

                <p class="field-note">Account details cannot be changed here.</p>
            </div>

            <div class="card">
                <div class="card-title">Driver Details</div>
                <div class="card-subtitle">All three fields are required.</div>

                <div class="form-group">
                    <label class="form-label" for="<%=txtLicense.ClientID%>">Licence Number</label>
                    <asp:TextBox ID="txtLicense" runat="server" CssClass="form-control" MaxLength="50" />
                    <asp:RequiredFieldValidator ID="rfvLicense" runat="server"
                        ControlToValidate="txtLicense" ErrorMessage="License number is required."
                        CssClass="field-error" Display="Dynamic" ValidationGroup="ProfileCreate" />
                </div>

                <div class="form-group">
                    <label class="form-label" for="<%=txtExpiry.ClientID%>">Expiry Date</label>
                    <asp:TextBox ID="txtExpiry" runat="server" CssClass="form-control" TextMode="Date" />
                    <asp:RequiredFieldValidator ID="rfvExpiry" runat="server"
                        ControlToValidate="txtExpiry" ErrorMessage="Expiry date is required."
                        CssClass="field-error" Display="Dynamic" ValidationGroup="ProfileCreate" />
                </div>

                <%--
                    SPEC 4.3 - "never type what the system knows".
                    The Hire Date field and its RequiredFieldValidator are removed.
                    Drivers.HireDate already defaults to GETDATE() in the schema, so
                    asking the driver to type the date they were hired invited a
                    wrong answer for a value the system sets correctly on its own.
                    The existing read-only lblHireDate still DISPLAYS the stored date.
                --%>

                <div class="form-group">
                    <label class="form-label" for="<%=ddlStatus.ClientID%>">Status</label>
                    <asp:DropDownList ID="ddlStatus" runat="server" CssClass="form-control">
                        <asp:ListItem Text="Active" Value="Active" />
                        <asp:ListItem Text="Inactive" Value="Inactive" />
                        <asp:ListItem Text="On Leave" Value="On Leave" />
                        <asp:ListItem Text="Suspended" Value="Suspended" />
                    </asp:DropDownList>
                </div>
            </div>

            <div class="card full-width">
                <div class="card-title">Address</div>
                <div class="card-subtitle">Street, suburb and town.</div>

                <div class="form-group" style="margin-bottom: 0;">
                    <label class="form-label" for="<%=txtAddress.ClientID%>">Address</label>
                    <asp:TextBox ID="txtAddress" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="3" MaxLength="255" />
                    <asp:RequiredFieldValidator ID="rfvAddress" runat="server"
                        ControlToValidate="txtAddress" ErrorMessage="Address is required."
                        CssClass="field-error" Display="Dynamic" ValidationGroup="ProfileCreate" />
                </div>
            </div>

        </div>

        <div class="profile-actions">
            <asp:Button ID="btnSave" runat="server" Text="Create Profile" CssClass="btn btn-primary" ValidationGroup="ProfileCreate" OnClick="btnSave_Click1" />
        </div>

    </asp:Panel>

</asp:Content>
