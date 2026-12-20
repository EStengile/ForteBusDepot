<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/Admin.Master" AutoEventWireup="true" CodeBehind="ManageStudents.aspx.cs" Inherits="ForteBusDepot.Web.AdminPages.ManageStudents" %>
<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Students
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <%-- Sprint 3 - Manage Students.
         Maintains dbo.StudentRegistry, the student database that passenger
         registration checks. A student is added here before they create an
         account; only listed, active students can register. --%>

    <div class="dashboard-container dashboard-home">

        <div class="admin-page-head">
            <div class="admin-page-title-row">
                <div class="admin-page-icon" aria-hidden="true">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <path d="M22 10L12 5 2 10l10 5 10-5z"/>
                        <path d="M6 12v5c3 2 9 2 12 0v-5"/>
                    </svg>
                </div>
                <div class="admin-page-title-text">
                    <h1>Manage students</h1>
                </div>
            </div>
            <span class="admin-page-divider" aria-hidden="true"></span>
        </div>

        <div class="card-row card-row--compact">

            <article class="dash-stat dash-stat--accent">
                <div class="dash-stat-icon">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <path d="M22 10L12 5 2 10l10 5 10-5z"/>
                        <path d="M6 12v5c3 2 9 2 12 0v-5"/>
                    </svg>
                </div>
                <div class="dash-stat-body">
                    <div class="dash-stat-label">Students</div>
                    <asp:Label ID="lblTotalStudents" runat="server" CssClass="dash-stat-value" Text="0" />
                    <div class="dash-stat-meta">In the student database</div>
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
                    <div class="dash-stat-label">Registered</div>
                    <asp:Label ID="lblRegistered" runat="server" CssClass="dash-stat-value" Text="0" />
                    <div class="dash-stat-meta">Have a passenger account</div>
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
                    <asp:Label ID="lblInactive" runat="server" CssClass="dash-stat-value" Text="0" />
                    <div class="dash-stat-meta">Cannot register</div>
                </div>
            </article>

        </div>

        <div class="layout-split">

            <div class="admin-form-wrap">
                <div class="dash-section-head">
                    <h2><asp:Literal ID="litFormTitle" runat="server" Text="New student" /></h2>
                </div>

                <div class="admin-panel">
                    <asp:HiddenField ID="hfEditStudentNumber" runat="server" />

                    <div class="admin-form-grid">
                        <div class="field-pair">
                            <div>
                                <label for="<%= txtStudentNumber.ClientID %>">Student number</label>
                                <asp:TextBox ID="txtStudentNumber" runat="server" CssClass="admin-input"
                                    MaxLength="20" placeholder="e.g. 202300001" />
                            </div>
                            <div>
                                <label for="<%= txtStudentEmail.ClientID %>">Student email</label>
                                <asp:TextBox ID="txtStudentEmail" runat="server" CssClass="admin-input"
                                    TextMode="Email" MaxLength="100" placeholder="Leave blank for studentnumber@ufh.ac.za" />
                            </div>
                        </div>
                        <div class="field-pair">
                            <div>
                                <label for="<%= txtFirstName.ClientID %>">First name</label>
                                <asp:TextBox ID="txtFirstName" runat="server" CssClass="admin-input"
                                    MaxLength="50" placeholder="e.g. Sipho" />
                            </div>
                            <div>
                                <label for="<%= txtLastName.ClientID %>">Surname</label>
                                <asp:TextBox ID="txtLastName" runat="server" CssClass="admin-input"
                                    MaxLength="50" placeholder="e.g. Dlamini" />
                            </div>
                        </div>
                    </div>

                    <p class="field-hint">
                        Only students listed here can register as passengers. If the email is left
                        blank, the system uses the student number followed by @ufh.ac.za.
                    </p>

                    <p class="admin-form-actions">
                        <asp:Button ID="btnSave" runat="server"
                            Text="Add student"
                            CssClass="btn btn-create-user"
                            OnClick="btnSave_Click" />
                        <asp:Button ID="btnCancelEdit" runat="server"
                            Text="Cancel"
                            CssClass="btn-table"
                            Visible="false"
                            CausesValidation="false"
                            OnClick="btnCancelEdit_Click" />
                    </p>

                    <asp:Label ID="lblMsg" runat="server" Visible="false" />
                </div>
            </div><!-- /admin-form-wrap -->

            <div class="dash-section dash-section--table">

                <div class="dash-section-head">
                    <h2>Student database</h2>
                    <span class="tag"><asp:Literal ID="litCountTag" runat="server" Text="0 students" /></span>
                </div>

                <asp:Panel ID="pnlSearch" runat="server" CssClass="student-search" DefaultButton="btnSearch">
                    <asp:TextBox ID="txtSearch" runat="server" CssClass="admin-input"
                        placeholder="Search by number, name or email" />
                    <asp:Button ID="btnSearch" runat="server" Text="Search" CssClass="btn-table"
                        CausesValidation="false" OnClick="btnSearch_Click" />
                </asp:Panel>

                <div class="table-card">
                    <asp:GridView ID="gvStudents" runat="server"
                        CssClass="admin-table"
                        AutoGenerateColumns="False"
                        DataKeyNames="StudentNumber"
                        GridLines="None"
                        ShowHeaderWhenEmpty="true"
                        EmptyDataText="No students found."
                        OnRowCommand="gvStudents_RowCommand">

                        <Columns>
                            <asp:BoundField DataField="StudentNumber" HeaderText="Student no." />
                            <asp:BoundField DataField="FullName" HeaderText="Name" />
                            <asp:BoundField DataField="StudentEmail" HeaderText="Email" />
                            <asp:TemplateField HeaderText="Account">
                                <ItemTemplate>
                                    <span class='<%# (bool)Eval("HasAccount") ? "badge badge--ok" : "badge badge--off" %>'>
                                        <%# (bool)Eval("HasAccount") ? "Registered" : "Not yet" %>
                                    </span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Status">
                                <ItemTemplate>
                                    <span class='<%# (bool)Eval("IsActive") ? "badge badge--ok" : "badge badge--off" %>'>
                                        <%# (bool)Eval("IsActive") ? "Active" : "Inactive" %>
                                    </span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="">
                                <ItemTemplate>
                                    <span class="student-actions">
                                        <asp:Button runat="server" Text="Edit"
                                            CommandName="EditStudent"
                                            CommandArgument='<%# Eval("StudentNumber") %>'
                                            CssClass="btn-table btn-table--edit" CausesValidation="false" />
                                        <asp:Button runat="server"
                                            Text='<%# (bool)Eval("IsActive") ? "Deactivate" : "Reactivate" %>'
                                            CommandName="ToggleStatus"
                                            CommandArgument='<%# Eval("StudentNumber") %>'
                                            CssClass='<%# (bool)Eval("IsActive") ? "btn-table btn-table--warn" : "btn-table btn-table--ok" %>' CausesValidation="false" />
                                        <asp:Button runat="server" Text="Remove"
                                            CommandName="RemoveStudent"
                                            CommandArgument='<%# Eval("StudentNumber") %>'
                                            Visible='<%# !(bool)Eval("HasAccount") %>'
                                            OnClientClick="return confirm('Remove this student from the student database?');"
                                            CssClass="btn-table btn-table--danger" CausesValidation="false" />
                                    </span>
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
        .student-search {
            display: flex;
            gap: 8px;
            margin-bottom: 12px;
        }
        .student-search .admin-input { flex: 1; min-width: 0; }
        .student-actions {
            display: inline-flex;
            flex-wrap: wrap;
            gap: 6px;
        }
        .badge--off { opacity: .85; }
    </style>

</asp:Content>
