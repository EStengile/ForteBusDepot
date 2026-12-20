<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/BusDriver.Master" AutoEventWireup="true" CodeBehind="DriverDashboard.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.DriverDashboard" %>

<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Dashboard
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="TopBarTitle" runat="server">
    Driver Dashboard
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="TopBarBreadcrumb" runat="server">
    Dashboard
</asp:Content>

<%-- ============================================================
     PAGE-SCOPED STYLES
     Everything here builds on the shared driver theme
     (Styles/DriverTheme.css). Only the pieces unique to the
     dashboard - the hero banner, the trip panel and the action
     tiles - are defined locally, so the theme file stays the one
     source of truth for colours, cards, tables and buttons.
     ============================================================ --%>
<asp:Content ID="Content5" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        /* ---------- HERO BANNER ---------- */
        .driver-hero {
            position: relative;
            border-radius: var(--radius-lg);
            overflow: hidden;
            min-height: 230px;
            display: flex;
            align-items: flex-end;
            background-size: cover;
            background-position: center 84%;
            border: 1px solid rgba(255,255,255,0.08);
            box-shadow: var(--shadow-card);
            margin-bottom: 26px;
        }

            /* Navy wash: keeps the photograph readable underneath white text
               at any window width, instead of relying on the sky area. */
            .driver-hero::before {
                content: '';
                position: absolute;
                inset: 0;
                background: linear-gradient(100deg, rgba(6,14,26,0.94) 0%, rgba(11,22,40,0.86) 38%, rgba(11,22,40,0.35) 68%, rgba(11,22,40,0.10) 100%);
            }

            /* Gold hairline pulled from the depot livery in the photograph. */
            .driver-hero::after {
                content: '';
                position: absolute;
                left: 0;
                bottom: 0;
                height: 3px;
                width: 100%;
                background: linear-gradient(90deg, var(--accent-gold) 0%, var(--teal-300) 55%, transparent 100%);
            }

        .driver-hero-body {
            position: relative;
            z-index: 2;
            padding: 30px 34px 32px;
            max-width: 640px;
        }

        .hero-eyebrow {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            font-size: 0.68rem;
            font-weight: 700;
            letter-spacing: 0.16em;
            text-transform: uppercase;
            color: var(--accent-gold);
            margin-bottom: 12px;
        }

            .hero-eyebrow::before {
                content: '';
                width: 22px;
                height: 2px;
                background: var(--accent-gold);
            }

        .hero-title {
            font-family: var(--font-display);
            font-weight: 800;
            font-size: 2rem;
            line-height: 1.15;
            color: var(--white);
            letter-spacing: -0.01em;
        }

            .hero-title span {
                color: var(--teal-300);
            }

        .hero-sub {
            color: var(--grey-200);
            font-size: 0.9rem;
            margin-top: 8px;
            max-width: 46ch;
        }

        .hero-actions {
            display: flex;
            flex-wrap: wrap;
            gap: 10px;
            margin-top: 20px;
        }

        /* On-duty plate, top right of the banner */
        .hero-plate {
            position: absolute;
            z-index: 2;
            top: 24px;
            right: 26px;
            text-align: right;
            background: rgba(6,14,26,0.55);
            backdrop-filter: blur(8px);
            border: 1px solid rgba(232,160,32,0.22);
            border-radius: var(--radius-md);
            padding: 12px 16px;
        }

        .hero-plate-label {
            font-size: 0.62rem;
            letter-spacing: 0.14em;
            text-transform: uppercase;
            color: var(--grey-400);
            font-weight: 600;
        }

        .hero-plate-value {
            font-family: var(--font-display);
            font-weight: 700;
            font-size: 0.95rem;
            color: var(--white);
            margin-top: 2px;
        }

        /* ---------- SECTION HEADINGS ---------- */
        .section-head {
            display: flex;
            align-items: baseline;
            justify-content: space-between;
            gap: 16px;
            margin: 28px 0 14px;
        }

        .section-title {
            font-family: var(--font-display);
            font-weight: 700;
            font-size: 1.02rem;
            color: var(--white);
            display: flex;
            align-items: center;
            gap: 10px;
        }

            .section-title::before {
                content: '';
                width: 3px;
                height: 16px;
                border-radius: 2px;
                background: var(--teal-300);
            }

        .section-link {
            font-size: 0.78rem;
            color: var(--teal-300);
            text-decoration: none;
            font-weight: 600;
        }

            .section-link:hover {
                color: var(--teal-200);
                text-decoration: underline;
            }

        /* ---------- STAT ICONS ---------- */
        .stat-card .stat-icon {
            stroke: currentColor;
            fill: none;
            stroke-width: 2;
        }

        .stat-card.teal .stat-icon {
            color: var(--teal-300);
        }

        .stat-card.success .stat-icon {
            color: var(--success);
        }

        .stat-card.danger .stat-icon {
            color: var(--danger);
        }

        /* ---------- NEXT TRIP PANEL ---------- */
        .split {
            display: grid;
            grid-template-columns: 1.35fr 1fr;
            gap: 18px;
            align-items: start;
        }

        .trip-card {
            background: linear-gradient(150deg, var(--navy-800) 0%, var(--navy-700) 100%);
            border: 1px solid rgba(232,160,32,0.18);
            border-radius: var(--radius-md);
            padding: 24px;
            box-shadow: var(--shadow-card);
            position: relative;
            overflow: hidden;
        }

            .trip-card::after {
                content: '';
                position: absolute;
                top: -60px;
                right: -60px;
                width: 180px;
                height: 180px;
                border-radius: 50%;
                background: var(--teal-300);
                opacity: 0.06;
            }

        .trip-route {
            font-family: var(--font-display);
            font-weight: 800;
            font-size: 1.3rem;
            color: var(--white);
            line-height: 1.25;
            position: relative;
            z-index: 1;
        }

        .trip-meta {
            display: grid;
            grid-template-columns: repeat(3, minmax(0, 1fr));
            gap: 14px;
            margin-top: 20px;
            position: relative;
            z-index: 1;
        }

        .trip-meta-item {
            background: rgba(6,14,26,0.35);
            border: 1px solid rgba(255,255,255,0.06);
            border-radius: var(--radius-sm);
            padding: 12px 14px;
        }

        .trip-meta-label {
            font-size: 0.62rem;
            letter-spacing: 0.13em;
            text-transform: uppercase;
            color: var(--grey-400);
            font-weight: 700;
            margin-bottom: 5px;
        }

        .trip-meta-value {
            font-size: 0.9rem;
            color: var(--white);
            font-weight: 600;
        }

        /* ---------- QUICK ACTION TILES ---------- */
        .action-stack {
            display: grid;
            gap: 12px;
        }

        .action-tile {
            display: flex;
            align-items: center;
            gap: 14px;
            padding: 16px 18px;
            background: var(--navy-800);
            border: 1px solid rgba(255,255,255,0.06);
            border-radius: var(--radius-md);
            text-decoration: none;
            transition: all 0.18s ease;
        }

            .action-tile:hover {
                border-color: rgba(232,160,32,0.3);
                background: var(--navy-700);
                transform: translateX(3px);
            }

        .action-tile-icon {
            width: 40px;
            height: 40px;
            flex-shrink: 0;
            border-radius: var(--radius-sm);
            display: flex;
            align-items: center;
            justify-content: center;
            background: rgba(232,160,32,0.12);
            color: var(--teal-300);
        }

            .action-tile-icon svg {
                width: 19px;
                height: 19px;
                fill: none;
                stroke: currentColor;
                stroke-width: 2;
                stroke-linecap: round;
                stroke-linejoin: round;
            }

        .action-tile.is-danger .action-tile-icon {
            background: rgba(224,85,85,0.12);
            color: var(--danger);
        }

        .action-tile-text {
            min-width: 0;
        }

        .action-tile-title {
            font-weight: 600;
            font-size: 0.88rem;
            color: var(--white);
        }

        .action-tile-sub {
            font-size: 0.74rem;
            color: var(--grey-400);
            margin-top: 1px;
        }

        .action-tile-arrow {
            margin-left: auto;
            color: var(--grey-600);
            flex-shrink: 0;
        }

        .action-tile:hover .action-tile-arrow {
            color: var(--teal-300);
        }

        /* ---------- TABLE WRAPPER ---------- */
        .table-wrap {
            overflow-x: auto;
        }

        .empty-note {
            padding: 26px 4px;
            text-align: center;
            color: var(--grey-400);
            font-size: 0.86rem;
        }

        @media (max-width: 1000px) {
            .split {
                grid-template-columns: 1fr;
            }
        }

        @media (max-width: 640px) {
            .hero-plate {
                display: none;
            }

            .hero-title {
                font-size: 1.5rem;
            }

            .driver-hero-body {
                padding: 24px 20px 26px;
            }

            .trip-meta {
                grid-template-columns: 1fr;
            }
        }
    </style>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="MainContent" runat="server">

    <%-- ============================================================
         HERO BANNER
         Depot photograph, darkened so the greeting stays legible.
         The greeting is bound to the signed-in driver's name.
         ============================================================ --%>
    <section class="driver-hero" style="background-image: url('<%= ResolveUrl("~/Images/Hero/driver-hero.jpg") %>');">

        <div class="hero-plate">
            <div class="hero-plate-label">Shift Status</div>
            <div class="hero-plate-value">
                <asp:Label ID="lblDutyStatus" runat="server" Text="On Duty"></asp:Label></div>
        </div>

        <div class="driver-hero-body">
            <span class="hero-eyebrow">Forte Bus Depot &middot; Driver Portal</span>

            <h1 class="hero-title">
                <asp:Label ID="lblGreeting" runat="server" Text="Welcome back,"></asp:Label>
                <span>
                    <asp:Label ID="lblDriverName" runat="server" Text="Driver"></asp:Label></span>
            </h1>

            <p class="hero-sub">
                Your trips, assignments and open reports for
                <asp:Label ID="lblToday" runat="server" Text="today"></asp:Label>
                &mdash; all in one place.
            </p>

            <div class="hero-actions">
                <asp:HyperLink ID="btnViewSchedule" runat="server"
                    NavigateUrl="~/BusDriver/MySchedule.aspx"
                    CssClass="btn btn-primary">
                    View Full Schedule
                </asp:HyperLink>

                <asp:HyperLink ID="btnValidate" runat="server"
                    NavigateUrl="~/BusDriver/ValidateTicket.aspx"
                    CssClass="btn btn-outline">
                    Check a Pass
                </asp:HyperLink>
            </div>
        </div>
    </section>

    <%-- ============================================================
         QUICK STATS - unchanged data, restyled onto the theme's
         stat-card component so the driver portal matches the rest
         of the system.
         ============================================================ --%>
    <div class="grid-3">

        <div class="stat-card teal">
            <svg class="stat-icon" viewBox="0 0 24 24">
                <rect x="3" y="4" width="18" height="18" rx="2" />
                <line x1="16" y1="2" x2="16" y2="6" />
                <line x1="8" y1="2" x2="8" y2="6" />
                <line x1="3" y1="10" x2="21" y2="10" />
            </svg>
            <div class="stat-label">Today's Trips</div>
            <div class="stat-value teal">
                <asp:Label ID="lblTodayTrips" runat="server" Text="0"></asp:Label></div>
            <div class="stat-trend">Assigned to you for today</div>
        </div>

        <div class="stat-card success">
            <svg class="stat-icon" viewBox="0 0 24 24">
                <path d="M22 11.08V12a10 10 0 11-5.93-9.14" />
                <polyline points="22 4 12 14.01 9 11.01" />
            </svg>
            <div class="stat-label">Completed Trips</div>
            <div class="stat-value success">
                <asp:Label ID="lblCompletedTrips" runat="server" Text="0"></asp:Label></div>
            <div class="stat-trend">Lifetime, all routes</div>
        </div>

        <div class="stat-card danger">
            <svg class="stat-icon" viewBox="0 0 24 24">
                <path d="M10.29 3.86L1.82 18a2 2 0 001.71 3h16.94a2 2 0 001.71-3L13.71 3.86a2 2 0 00-3.42 0z" />
                <line x1="12" y1="9" x2="12" y2="13" />
                <line x1="12" y1="17" x2="12.01" y2="17" />
            </svg>
            <div class="stat-label">Pending Issues</div>
            <div class="stat-value danger">
                <asp:Label ID="lblIssues" runat="server" Text="0"></asp:Label></div>
            <div class="stat-trend"><a href="ReportIssue.aspx" style="color:inherit;">Reports still open &mdash; view history</a></div>
        </div>

    </div>

    <%-- ============================================================
         NEXT TRIP + QUICK ACTIONS
         ============================================================ --%>
    <div class="section-head">
        <div class="section-title">Next Assigned Trip</div>
        <asp:HyperLink ID="lnkAllTrips" runat="server"
            NavigateUrl="~/BusDriver/MySchedule.aspx" CssClass="section-link">
            See all trips &rsaquo;
        </asp:HyperLink>
    </div>

    <div class="split">

        <asp:Panel ID="pnlNextTrip" runat="server" CssClass="trip-card">

            <div class="trip-route">
                <asp:Label ID="lblRoute" runat="server" Text="&mdash;"></asp:Label>
            </div>

            <asp:Panel ID="pnlTripMeta" runat="server" CssClass="trip-meta">

                <div class="trip-meta-item">
                    <div class="trip-meta-label">Bus</div>
                    <div class="trip-meta-value">
                        <asp:Label ID="lblBus" runat="server" Text="&mdash;"></asp:Label></div>
                </div>

                <div class="trip-meta-item">
                    <div class="trip-meta-label">Departure</div>
                    <div class="trip-meta-value">
                        <asp:Label ID="lblDeparture" runat="server" Text="&mdash;"></asp:Label></div>
                </div>

                <div class="trip-meta-item">
                    <div class="trip-meta-label">Status</div>
                    <div class="trip-meta-value">
                        <asp:Label ID="lblStatus" runat="server" CssClass="badge badge-teal" Text="&mdash;"></asp:Label></div>
                </div>

            </asp:Panel>

        </asp:Panel>

        <div class="action-stack">

            <asp:HyperLink ID="btnSchedule2" runat="server"
                NavigateUrl="~/BusDriver/MySchedule.aspx" CssClass="action-tile">
                <span class="action-tile-icon">
                    <svg viewBox="0 0 24 24">
                        <rect x="3" y="4" width="18" height="18" rx="2" />
                        <line x1="16" y1="2" x2="16" y2="6" />
                        <line x1="8" y1="2" x2="8" y2="6" />
                        <line x1="3" y1="10" x2="21" y2="10" /></svg>
                </span>
                <span class="action-tile-text">
                    <span class="action-tile-title">My Schedule</span>
                    <span class="action-tile-sub">Every trip assigned to you</span>
                </span>
                <span class="action-tile-arrow">&rsaquo;</span>
            </asp:HyperLink>

            <asp:HyperLink ID="btnCheckPass" runat="server"
                NavigateUrl="~/BusDriver/ValidateTicket.aspx" CssClass="action-tile">
                <span class="action-tile-icon">
                    <svg viewBox="0 0 24 24">
                        <rect x="3" y="3" width="7" height="7" />
                        <rect x="14" y="3" width="7" height="7" />
                        <rect x="3" y="14" width="7" height="7" />
                        <line x1="17" y1="17" x2="21" y2="17" />
                        <line x1="21" y1="14" x2="21" y2="21" /></svg>
                </span>
                <span class="action-tile-text">
                    <span class="action-tile-title">Check a Pass</span>
                    <span class="action-tile-sub">Validate a boarding pass</span>
                </span>
                <span class="action-tile-arrow">&rsaquo;</span>
            </asp:HyperLink>

            <asp:HyperLink ID="btnReport" runat="server"
                NavigateUrl="~/BusDriver/ReportIssue.aspx" CssClass="action-tile is-danger">
                <span class="action-tile-icon">
                    <svg viewBox="0 0 24 24">
                        <path d="M10.29 3.86L1.82 18a2 2 0 001.71 3h16.94a2 2 0 001.71-3L13.71 3.86a2 2 0 00-3.42 0z" />
                        <line x1="12" y1="9" x2="12" y2="13" />
                        <line x1="12" y1="17" x2="12.01" y2="17" /></svg>
                </span>
                <span class="action-tile-text">
                    <span class="action-tile-title">Report an Issue</span>
                    <span class="action-tile-sub">Breakdown, delay or incident</span>
                </span>
                <span class="action-tile-arrow">&rsaquo;</span>
            </asp:HyperLink>

            <asp:HyperLink ID="btnProfile" runat="server"
                NavigateUrl="~/BusDriver/MyProfile.aspx" CssClass="action-tile">
                <span class="action-tile-icon">
                    <svg viewBox="0 0 24 24">
                        <path d="M20 21v-2a4 4 0 00-4-4H8a4 4 0 00-4 4v2" />
                        <circle cx="12" cy="7" r="4" /></svg>
                </span>
                <span class="action-tile-text">
                    <span class="action-tile-title">My Profile</span>
                    <span class="action-tile-sub">Licence and contact details</span>
                </span>
                <span class="action-tile-arrow">&rsaquo;</span>
            </asp:HyperLink>

        </div>
    </div>

    <%-- ============================================================
         TODAY'S SCHEDULE
         ============================================================ --%>
    <div class="section-head">
        <div class="section-title">Today's Schedule</div>
        <asp:Label ID="lblScheduleCount" runat="server" CssClass="section-link" Text=""></asp:Label>
    </div>

    <div class="card">
        <div class="table-wrap">
            <asp:GridView ID="gvSchedule" runat="server"
                AutoGenerateColumns="False"
                UseAccessibleHeader="True"
                GridLines="None"
                CssClass="data-table"
                EmptyDataText="No trips are scheduled for you today."
                EmptyDataRowStyle-CssClass="empty-note">

                <Columns>
                    <asp:BoundField DataField="RouteName" HeaderText="Route" />
                    <asp:BoundField DataField="BusNumber" HeaderText="Bus" />

                    <asp:TemplateField HeaderText="Departure">
                        <ItemTemplate><%# FormatTime(Eval("DepartureTime")) %></ItemTemplate>
                    </asp:TemplateField>

                    <asp:TemplateField HeaderText="Status">
                        <ItemTemplate>
                            <span class="badge <%# StatusBadgeClass(Eval("Status")) %>">
                                <%#: Eval("Status") %></span>
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>

            </asp:GridView>
        </div>
    </div>

</asp:Content>
