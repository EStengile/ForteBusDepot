<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/BusDriver.Master" AutoEventWireup="true" CodeBehind="ReportIssue.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.ReportIssue" %>

<%-- The helper classes are called from data-binding expressions, which compile
     into ASP.NET's own namespace rather than this page's. --%>
<%@ Import Namespace="ForteBusDepot.Web" %>

<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Report Issue
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="TopBarTitle" runat="server">
    Report Issue
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="TopBarBreadcrumb" runat="server">
    Issues
</asp:Content>

<%-- ============================================================
     The page previously used .form-container and .input, neither of
     which exists in Styles/DriverTheme.css, so the whole form rendered
     unstyled. It now uses the theme's form-group / form-control / btn
     components; only the two-column page layout is defined locally.
     No control ID, handler or list item was changed.
     ============================================================ --%>
<asp:Content ID="Content5" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .report-layout {
            display: grid;
            grid-template-columns: 1.5fr 1fr;
            gap: 18px;
            align-items: start;
        }

        .form-actions {
            display: flex;
            align-items: center;
            gap: 16px;
            flex-wrap: wrap;
            margin-top: 22px;
            padding-top: 20px;
            border-top: 1px solid rgba(255,255,255,0.06);
        }

        /* lblMessage keeps its inline ForeColor from the code-behind, so this
           only has to give the text weight and spacing. */
        .form-message {
            font-size: 0.85rem;
            font-weight: 600;
        }

        /* MaintenanceView renders a status as .pill; DriverTheme.css has no such
           class, so the four variants are defined here. */
        .pill {
            display: inline-block;
            padding: 3px 10px;
            border-radius: 999px;
            font-size: .72rem;
            font-weight: 700;
            white-space: nowrap;
        }

        .pill-ok { background: rgba(46,184,122,.16); color: #6ee7a0; border: 1px solid rgba(110,231,160,.35); }
        .pill-warn { background: rgba(232,184,75,.14); color: #e8b84b; border: 1px solid rgba(232,184,75,.35); }
        .pill-crit { background: rgba(248,113,113,.14); color: #f87171; border: 1px solid rgba(248,113,113,.35); }
        .pill-muted { background: rgba(148,163,184,.12); color: var(--grey-300, #94a3b8); border: 1px solid rgba(148,163,184,.3); }

        .muted-cell { color: var(--grey-300, #94a3b8); }

        .history-card { margin-top: 18px; }

        .guide-list {
            list-style: none;
            margin: 0;
            padding: 0;
        }

            .guide-list li {
                display: flex;
                gap: 11px;
                padding: 11px 0;
                border-bottom: 1px solid rgba(255,255,255,0.05);
                font-size: 0.83rem;
                color: var(--grey-200);
                line-height: 1.5;
            }

            .guide-list li:last-child {
                border-bottom: none;
            }

        .guide-num {
            flex-shrink: 0;
            width: 22px;
            height: 22px;
            border-radius: 50%;
            background: rgba(232,160,32,0.14);
            color: var(--teal-300);
            font-size: 0.7rem;
            font-weight: 700;
            display: flex;
            align-items: center;
            justify-content: center;
        }

        @media (max-width: 1000px) {
            .report-layout {
                grid-template-columns: 1fr;
            }
        }
    </style>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page-header">
        <div class="page-header-title">Report a <span>Problem</span></div>
        <div class="page-header-sub">
            Breakdowns, delays, accidents and fuel problems. The depot sees the report as soon as you send it.
        </div>
    </div>

    <div class="report-layout">

        <div class="card">
            <div class="card-title">Issue Details</div>
            <div class="card-subtitle">Fields marked required must be completed before the report can be sent.</div>

            <div class="form-group">
                <label class="form-label" for="<%=ddlSchedule.ClientID%>">Trip (optional)</label>
                <asp:DropDownList ID="ddlSchedule" runat="server" CssClass="form-control">
                </asp:DropDownList>
            </div>

            <div class="form-group">
                <label class="form-label" for="<%=ddlIssueType.ClientID%>">Issue Type &mdash; required</label>
                <asp:DropDownList ID="ddlIssueType" runat="server" CssClass="form-control">
                    <asp:ListItem Text="Select Issue Type" Value=""></asp:ListItem>
                    <asp:ListItem Text="Breakdown" Value="Breakdown"></asp:ListItem>
                    <asp:ListItem Text="Delay" Value="Delay"></asp:ListItem>
                    <asp:ListItem Text="Accident" Value="Accident"></asp:ListItem>
                    <asp:ListItem Text="Fuel Problem" Value="Fuel Problem"></asp:ListItem>
                    <asp:ListItem Text="Other" Value="Other"></asp:ListItem>
                </asp:DropDownList>
            </div>

            <div class="form-group">
                <label class="form-label" for="<%=txtDescription.ClientID%>">Description &mdash; required</label>
                <asp:TextBox ID="txtDescription" runat="server"
                    TextMode="MultiLine"
                    Rows="5"
                    CssClass="form-control"
                    placeholder="What happened, where, and is the bus still driveable?">
                </asp:TextBox>
            </div>

            <div class="form-actions">
                <asp:Button ID="btnSubmit" runat="server"
                    Text="Submit Report"
                    CssClass="btn btn-danger"
                    OnClick="btnSubmit_Click" />

                <asp:Label ID="lblMessage" runat="server" CssClass="form-message" ForeColor="Green"></asp:Label>
            </div>
        </div>

        <div class="card">
            <div class="card-title">What happens next</div>
            <div class="card-subtitle">So you know whether to wait or keep driving.</div>

            <ul class="guide-list">
                <li><span class="guide-num">1</span><span>The report is logged against you and, if you picked one, against that trip.</span></li>
                <li><span class="guide-num">2</span><span>It opens with status <strong>Open</strong>. Breakdowns and fuel problems go to the workshop's queue. Every report, including delays, accidents and anything else, is visible to the depot administrator.</span></li>
                <li><span class="guide-num">3</span><span>When someone picks it up it turns <strong>In Progress</strong>, and when it is dealt with it turns <strong>Resolved</strong> with a note saying what was done. Both show in your history below.</span></li>
                <li><span class="guide-num">4</span><span>For an accident or a breakdown that stops the bus, phone the depot as well &mdash; a report is a record, not an alarm.</span></li>
            </ul>

            <hr class="divider" />

            <div class="alert alert-warning" style="margin-bottom: 0;">
                Do not report while driving. Stop the bus first.
            </div>
        </div>

    </div>

    <%-- ============================================================
         MY REPORTED ISSUES
         The driver could file a report and then never see it again:
         the dashboard showed a count with nothing behind it and this
         page was submit-only. This is where the answer to "what
         happened to the fault I reported" now lives.
         ============================================================ --%>
    <div class="card history-card">
        <div class="card-title">My Reported Issues</div>
        <div class="card-subtitle">
            Everything you have reported, newest first &mdash;
            <asp:Literal ID="litMyReportCount" runat="server" Text="" />
        </div>

        <asp:GridView ID="gvMyReports" runat="server"
            AutoGenerateColumns="False"
            GridLines="None"
            CssClass="data-table"
            ShowHeaderWhenEmpty="true"
            EmptyDataText="You have not reported any issues yet.">

            <Columns>

                <asp:TemplateField HeaderText="Reported">
                    <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.DateTimeCell(Eval("ReportDate")) %></ItemTemplate>
                </asp:TemplateField>

                <asp:BoundField DataField="ReportType" HeaderText="Type" />

                <asp:TemplateField HeaderText="Trip">
                    <ItemTemplate><%# ForteBusDepot.Web.DriverReportService.TripCell(Eval("RouteName"), Eval("DepartureDate")) %></ItemTemplate>
                </asp:TemplateField>

                <asp:TemplateField HeaderText="What you reported">
                    <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.Excerpt(Eval("Description"), 70) %></ItemTemplate>
                </asp:TemplateField>

                <asp:TemplateField HeaderText="Status">
                    <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.StatusPill(Eval("Status")) %></ItemTemplate>
                </asp:TemplateField>

                <asp:TemplateField HeaderText="What the depot did">
                    <ItemTemplate><%# ForteBusDepot.Web.DriverReportService.ResolutionCell(Eval("ResolutionNotes"), Eval("ResolvedByName"), Eval("ResolvedAt")) %></ItemTemplate>
                </asp:TemplateField>

            </Columns>

        </asp:GridView>
    </div>

</asp:Content>
