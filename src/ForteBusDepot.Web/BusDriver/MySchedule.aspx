<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/BusDriver.Master" AutoEventWireup="true" CodeBehind="MySchedule.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.MySchedule" %>
<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    My Schedule
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="TopBarTitle" runat="server">
    My Schedule
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="TopBarBreadcrumb" runat="server">
    Schedule
</asp:Content>

<%-- ============================================================
     The page's own styles were written against a LIGHT palette
     (#FFFFFF panels, #D7DFEA borders, #626E85 text) while the driver
     theme is dark navy, so the trip banner was almost invisible and
     the hint text unreadable. They are rebuilt here on the theme's
     own variables. The class names, the markup and the tracking
     script are unchanged.
     Missing classes .schedule-container, .filter-bar, .input and
     .table are replaced with theme components.
     ============================================================ --%>
<asp:Content ID="Content5" ContentPlaceHolderID="HeadContent" runat="server">

    <%-- Leaflet is served from the solution, not a CDN, so the page still renders
         if the venue has no internet. Only the map tiles need the network. --%>
    <link rel="stylesheet" href="<%= ResolveUrl("~/Scripts/leaflet/leaflet.css") %>" />

    <style>
        /* Addendum A sections A2 and A4 - driver trip controls, phone first. */
        .trip-banner {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            gap: 12px;
            padding: 16px 18px;
            margin-bottom: 18px;
            border-radius: var(--radius-md);
            background: var(--navy-800);
            border: 1px solid rgba(255,255,255,0.07);
            color: var(--grey-200);
            line-height: 1.45;
        }

            .trip-banner.is-live {
                background: rgba(46,184,122,0.10);
                border-color: rgba(46,184,122,0.35);
            }

        .trip-dot {
            width: 12px;
            height: 12px;
            border-radius: 50%;
            background: var(--warning);
            flex: none;
        }

        .trip-banner.is-live .trip-dot {
            background: var(--success);
        }

        @media (prefers-reduced-motion: no-preference) {
            .trip-banner.is-live .trip-dot {
                animation: trip-pulse 1.8s ease-in-out infinite;
            }
        }

        @keyframes trip-pulse {
            0%, 100% {
                opacity: 1;
            }

            50% {
                opacity: .35;
            }
        }

        .trip-banner-text {
            flex: 1 1 240px;
            font-size: .92rem;
        }

            .trip-banner-text strong {
                display: block;
                font-size: 1rem;
                color: var(--white);
                margin-bottom: 2px;
            }

            /* Second text block in the banner is the GPS status line. */
            .trip-banner-text + .trip-banner-text {
                flex: 0 1 auto;
                font-size: .8rem;
                color: var(--grey-400);
                text-align: right;
            }

        .trip-hint {
            display: block;
            font-size: .84rem;
            color: var(--grey-400);
            margin: 0 0 18px;
            line-height: 1.6;
        }

            .trip-hint strong {
                color: var(--teal-200);
            }

        /* Filter row above the table */
        .filter-bar {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            gap: 12px;
            margin-bottom: 16px;
        }

            .filter-bar .form-control {
                width: auto;
                min-width: 200px;
            }

        .filter-bar-label {
            font-size: .7rem;
            letter-spacing: .12em;
            text-transform: uppercase;
            color: var(--grey-400);
            font-weight: 700;
        }

        /* Trip action buttons - 44px tap target per Addendum A section A4 */
        .btn-trip {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            padding: 9px 16px;
            border-radius: var(--radius-sm);
            border: 0;
            font-family: var(--font-body);
            font-weight: 600;
            font-size: .84rem;
            cursor: pointer;
            min-height: 44px;
            text-decoration: none;
            color: var(--navy-950);
            background: var(--accent-gold);
            transition: all .18s ease;
        }

            .btn-trip:hover {
                filter: brightness(1.08);
                transform: translateY(-1px);
            }

            .btn-trip.btn-stop {
                background: transparent;
                border: 1px solid rgba(232,160,32,0.4);
                color: var(--teal-200);
            }

                .btn-trip.btn-stop:hover {
                    background: rgba(232,160,32,0.08);
                }

        .table-wrap {
            overflow-x: auto;
        }

        /* Phone layout - each row becomes its own card */
        @media (max-width: 640px) {
            .schedule-table thead {
                display: none;
            }

            .schedule-table, .schedule-table tbody, .schedule-table tr, .schedule-table td {
                display: block;
                width: 100%;
            }

            .schedule-table tr {
                margin-bottom: 12px;
                border: 1px solid rgba(255,255,255,0.09);
                border-radius: var(--radius-sm);
                padding: 8px 4px;
                background: var(--navy-800);
            }

                .schedule-table td {
                    border: 0;
                    padding: 6px 12px;
                }

                    .schedule-table td::before {
                        content: attr(data-label);
                        display: block;
                        font-size: .68rem;
                        letter-spacing: .1em;
                        text-transform: uppercase;
                        color: var(--grey-400);
                    }
        }
        /* ---------- ROUTE MAP (Addendum A section A2, driver half) ---------- */
        .map-panel { margin-bottom: 18px; }

        .map-panel .card-title {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            gap: 10px;
        }

        #driverMap {
            width: 100%;
            height: 320px;
            border-radius: var(--radius-sm);
            overflow: hidden;
            border: 1px solid rgba(255,255,255,.08);
            background: var(--navy-900);
        }

        #driverMapFallback { padding: 16px; font-size: .86rem; line-height: 1.55; color: var(--grey-400); }

        .map-legend {
            display: flex;
            flex-wrap: wrap;
            gap: 8px 18px;
            margin-top: 12px;
            font-size: .78rem;
            color: var(--grey-400);
        }

            .map-legend span { display: inline-flex; align-items: center; gap: 7px; }

            .map-legend i {
                width: 11px;
                height: 11px;
                border-radius: 50%;
                display: inline-block;
                font-style: normal;
            }

        .legend-start { background: #2eb87a; }
        .legend-end   { background: var(--accent-gold); }
        .legend-stop  { background: #2E5F9E; }
        .legend-bus   { background: var(--accent-gold); border: 2px solid #fff; }

        /* Bus marker, drawn in CSS so Leaflet needs no image files. */
        .bus-pin {
            width: 24px; height: 24px; border-radius: 50%;
            background: var(--accent-gold);
            border: 3px solid #ffffff;
            box-shadow: 0 2px 8px rgba(6,14,26,.6);
        }
        .bus-pin.is-estimated { background: var(--grey-400); }

        @media (max-width: 640px) {
            #driverMap { height: 260px; }
        }
        /* Operations pass: a trip cannot be started before its departure time,
           so until then the Start button is replaced by when it opens. */
        .trip-wait {
            display: inline-flex;
            align-items: center;
            min-height: 44px;
            padding: 0 12px;
            border-radius: var(--radius-sm);
            border: 1px dashed rgba(255,255,255,.18);
            color: var(--grey-300, #94a3b8);
            font-size: .8rem;
            font-weight: 600;
            white-space: nowrap;
        }
    </style>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page-header">
        <div class="page-header-title">My <span>Schedule</span></div>
        <div class="page-header-sub">Start and complete your trips here. Passengers see the bus move while a trip is running.</div>
    </div>


        <!-- ACTIVE TRIP BANNER -->
        <asp:Panel ID="pnlActiveTrip" runat="server" CssClass="trip-banner is-live" Visible="false">
            <span class="trip-dot" aria-hidden="true"></span>
            <span class="trip-banner-text">
                <strong>Trip in progress</strong>
                <asp:Literal ID="litActiveTrip" runat="server"></asp:Literal>
            </span>
            <span class="trip-banner-text" id="gpsState">Starting location sharing&hellip;</span>
        </asp:Panel>

        <asp:Label ID="lblMessage" runat="server" Visible="false" CssClass="trip-hint"></asp:Label>

        <p class="trip-hint">
            Tap <strong>Start trip</strong> when you pull off &mdash; it becomes available at the
            trip's departure time, not before. While a trip is running this page
            shares the bus position so passengers can see where it is. Tap
            <strong>Complete trip</strong> when you arrive - that stops the sharing and closes
            the trip off for reporting.
        </p>

        <%-- ============================================================
             ROUTE MAP - Addendum A section A2, the driver's half.

             Until now the driver PUSHED a position and never saw one: the
             map existed only for the passenger. This draws the trip being
             driven - the route line, its stops, and where the bus is - from
             the same Handlers/TripTracking.ashx the passenger page reads,
             so there is one source of truth for the geometry.

             The line comes from RouteStops, which is what Manage Routes now
             writes. A route mapped by the administrator appears here with no
             further work.
             ============================================================ --%>
        <asp:Panel ID="pnlRouteMap" runat="server" CssClass="card map-panel" Visible="false">

            <div class="card-title">
                Route Map
                <span class="badge badge-teal">
                    <asp:Literal ID="litMapTrip" runat="server" Text="" /></span>
            </div>

            <div id="driverMap">
                <div id="driverMapFallback">Loading the map&hellip;</div>
            </div>

            <div class="map-legend">
                <span><i class="legend-start"></i>Start</span>
                <span><i class="legend-stop"></i>Stop</span>
                <span><i class="legend-end"></i>Destination</span>
                <span><i class="legend-bus"></i><span id="mapBusNote">Your bus</span></span>
            </div>

        </asp:Panel>

        <!-- FILTER BAR -->
        <div class="filter-bar">

            <span class="filter-bar-label">Showing</span>

            <asp:DropDownList ID="ddlFilter" runat="server" AutoPostBack="true"
                OnSelectedIndexChanged="ddlFilter_SelectedIndexChanged"
                CssClass="form-control">

                <asp:ListItem Text="Today's Trips" Value="TODAY"></asp:ListItem>
                <asp:ListItem Text="Upcoming Trips" Value="UPCOMING"></asp:ListItem>
                <asp:ListItem Text="Completed Trips" Value="COMPLETED"></asp:ListItem>
                <asp:ListItem Text="All Trips" Value="ALL"></asp:ListItem>

            </asp:DropDownList>

        </div>

        <!-- SCHEDULE TABLE -->
        <div class="card">
        <div class="table-wrap">
        <asp:GridView ID="gvMySchedule" runat="server"
            AutoGenerateColumns="False"
            UseAccessibleHeader="True"
            GridLines="None"
            CssClass="data-table schedule-table"
            DataKeyNames="ScheduleID"
            OnRowCommand="gvMySchedule_RowCommand"
            EmptyDataText="No trips found for this filter.">

            <Columns>

                <asp:TemplateField HeaderText="Route">
                    <ItemTemplate>
                        <span data-label="Route"><%#: Eval("RouteName") %></span>
                    </ItemTemplate>
                </asp:TemplateField>

                <asp:TemplateField HeaderText="Bus">
                    <ItemTemplate>
                        <span data-label="Bus"><%#: Eval("BusNumber") %></span>
                    </ItemTemplate>
                </asp:TemplateField>

                <asp:TemplateField HeaderText="Date">
                    <ItemTemplate>
                        <span data-label="Date"><%#: Eval("DepartureDate", "{0:ddd dd MMM}") %></span>
                    </ItemTemplate>
                </asp:TemplateField>

                <asp:TemplateField HeaderText="Departs">
                    <ItemTemplate>
                        <span data-label="Departs"><%# FormatTime(Eval("DepartureTime")) %></span>
                    </ItemTemplate>
                </asp:TemplateField>

                <asp:TemplateField HeaderText="Arrives">
                    <ItemTemplate>
                        <span data-label="Arrives"><%# FormatTime(Eval("ArrivalTime")) %></span>
                    </ItemTemplate>
                </asp:TemplateField>

                <asp:TemplateField HeaderText="Status">
                    <ItemTemplate>
                        <span data-label="Status"><span class="badge <%# StatusBadgeClass(Eval("Status")) %>"><%#: Eval("Status") %></span></span>
                    </ItemTemplate>
                </asp:TemplateField>

                <asp:TemplateField HeaderText="Trip">
                    <ItemTemplate>

                        <asp:LinkButton ID="btnStart" runat="server"
                            CssClass="btn-trip"
                            Text="Start trip"
                            CommandName="StartTrip"
                            CommandArgument='<%# Eval("ScheduleID") %>'
                            Visible='<%# Convert.ToString(Eval("Status")) == "Scheduled" && CanStart(Eval("DepartureDate"), Eval("DepartureTime")) %>' />

                        <%-- Before the departure time there is nothing to press: the
                             button would only be refused. The page reloads itself at
                             the departure time so the button then appears. --%>
                        <asp:PlaceHolder ID="phWait" runat="server"
                            Visible='<%# Convert.ToString(Eval("Status")) == "Scheduled" && !CanStart(Eval("DepartureDate"), Eval("DepartureTime")) %>'>
                            <span class="trip-wait" data-opens='<%# OpensAtIso(Eval("DepartureDate"), Eval("DepartureTime")) %>'>
                                <%# OpensAtText(Eval("DepartureDate"), Eval("DepartureTime")) %>
                            </span>
                        </asp:PlaceHolder>

                        <asp:LinkButton ID="btnComplete" runat="server"
                            CssClass="btn-trip btn-stop"
                            Text="Complete trip"
                            CommandName="CompleteTrip"
                            CommandArgument='<%# Eval("ScheduleID") %>'
                            OnClientClick="return confirm('Mark this trip as completed?');"
                            Visible='<%# Convert.ToString(Eval("Status")) == "InProgress" %>' />

                    </ItemTemplate>
                </asp:TemplateField>

            </Columns>

        </asp:GridView>
        </div>
    </div>

    <asp:HiddenField ID="hfActiveScheduleID" runat="server" />

    <%-- The trip the map draws. Set by the code-behind to the running trip if
         there is one, otherwise the next trip today. Separate from
         hfActiveScheduleID on purpose: that one gates GPS SENDING, which must
         happen only while a trip is genuinely in progress, while this one only
         decides what is drawn. --%>
    <asp:HiddenField ID="hfMapScheduleID" runat="server" />

    <script type="text/javascript">
        // Reload when the next waiting trip reaches its departure time, so its
        // Start button appears without the driver having to refresh. Only trips
        // opening within the next 12 hours are considered.
        (function () {
            var waits = document.querySelectorAll('.trip-wait[data-opens]');
            var now = Date.now(), soonest = null;
            for (var i = 0; i < waits.length; i++) {
                var at = Date.parse(waits[i].getAttribute('data-opens'));
                if (!isNaN(at) && at > now && (soonest === null || at < soonest)) soonest = at;
            }
            if (soonest !== null && soonest - now < 12 * 3600 * 1000) {
                setTimeout(function () { window.location.href = window.location.pathname; },
                           soonest - now + 2000);
            }
        })();
    </script>

    <script src="<%= ResolveUrl("~/Scripts/leaflet/leaflet.js") %>"></script>
    <script type="text/javascript">
        // ------------------------------------------------------------------
        // THE DRIVER'S MAP
        //
        // Reads Handlers/TripTracking.ashx (action=status), the same endpoint the
        // passenger's Track Bus page uses, and draws the route line, its stops and
        // the bus. The geometry comes from RouteStops, so whatever the
        // administrator placed on the Manage Routes map is what the driver sees.
        //
        // Degrades in one step: if Leaflet is missing or the tiles cannot be
        // reached, the box collapses and the trip list below is unaffected.
        // ------------------------------------------------------------------
        (function () {
            var field = document.getElementById('<%= hfMapScheduleID.ClientID %>');
            if (!field || !field.value) return;

            var box = document.getElementById('driverMap');
            if (!box) return;

            var scheduleId = field.value;
            var endpoint = '<%= ResolveUrl("~/Handlers/TripTracking.ashx") %>';
            var POLL_MS = 15000;

            if (typeof L === 'undefined' || !L || !L.map) {
                box.style.height = 'auto';
                var note = document.getElementById('driverMapFallback');
                if (note) {
                    note.textContent = 'The map could not load. Your trips are listed below and '
                        + 'starting or completing a trip still works normally.';
                }
                return;
            }

            var fallback = document.getElementById('driverMapFallback');
            if (fallback && fallback.parentNode) { fallback.parentNode.removeChild(fallback); }

            var map = L.map('driverMap', { scrollWheelZoom: false }).setView([-32.9765, 27.888], 12);
            L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
                maxZoom: 18,
                attribution: '&copy; OpenStreetMap contributors'
            }).addTo(map);

            var stopLayer = L.layerGroup().addTo(map);
            var line = null, busMarker = null, fitted = false;

            function draw(data) {
                var stops = data.stops || [];

                if (stops.length > 1) {
                    var points = stops.map(function (s) { return [s.lat, s.lng]; });

                    if (line) { map.removeLayer(line); }
                    line = L.polyline(points, { color: '#e8a020', weight: 5, opacity: .8 }).addTo(map);

                    stopLayer.clearLayers();
                    stops.forEach(function (s, i) {
                        var isStart = (i === 0), isEnd = (i === stops.length - 1);
                        L.circleMarker([s.lat, s.lng], {
                            radius: (isStart || isEnd) ? 7 : 5,
                            color: isStart ? '#2eb87a' : (isEnd ? '#e8b84b' : '#2E5F9E'),
                            weight: 3, fillColor: '#ffffff', fillOpacity: 1
                        }).bindTooltip(String(s.name).replace(/[&<>"']/g, function (c) { return '&#' + c.charCodeAt(0) + ';'; })).addTo(stopLayer);
                    });

                    // Fit once, so the map does not snap back while the driver is
                    // panning to look ahead at the next few stops.
                    if (!fitted) {
                        map.fitBounds(line.getBounds(), { padding: [30, 30] });
                        fitted = true;
                    }
                }

                if (busMarker) { map.removeLayer(busMarker); busMarker = null; }

                var busNote = document.getElementById('mapBusNote');
                if (data.position) {
                    var live = data.source === 'GPS';
                    busMarker = L.marker([data.position.lat, data.position.lng], {
                        icon: L.divIcon({
                            className: '',
                            html: '<div class="bus-pin' + (live ? '' : ' is-estimated') + '"></div>',
                            iconSize: [24, 24],
                            iconAnchor: [12, 12]
                        })
                    }).addTo(map);
                    busMarker.bindTooltip(live ? 'Your bus (live)' : 'Your bus (estimated)');
                    if (busNote) { busNote.textContent = live ? 'Your bus (live)' : 'Your bus (estimated)'; }
                } else if (busNote) {
                    busNote.textContent = 'Your bus (not yet on the road)';
                }
            }

            function poll() {
                var request = new XMLHttpRequest();
                request.open('GET', endpoint + '?action=status&scheduleId='
                             + encodeURIComponent(scheduleId), true);
                request.onload = function () {
                    if (request.status !== 200) return;
                    try { draw(JSON.parse(request.responseText)); } catch (e) { /* leave the last good draw */ }
                };
                request.send();
            }

            poll();
            setInterval(poll, POLL_MS);
        })();
    </script>

    <script type="text/javascript">
        // ------------------------------------------------------------------
        // ADDENDUM A section A2 - the driver half of live tracking.
        //
        // While a trip is InProgress this posts the phone's position to
        // Handlers/TripTracking.ashx every 15 seconds. Nothing is stored on the
        // device and nothing is sent when no trip is running.
        //
        // Geolocation only works on a SECURE ORIGIN. localhost counts, so IIS
        // Express is fine; reaching the laptop from a phone over the LAN by IP
        // address does not, and the browser refuses without asking. That is what
        // the "not available" message below is telling you.
        // ------------------------------------------------------------------
        (function () {
            var scheduleField = document.getElementById('<%= hfActiveScheduleID.ClientID %>');
            var state = document.getElementById('gpsState');
            if (!scheduleField || !scheduleField.value) return;

            var scheduleId = scheduleField.value;
            var endpoint = '<%= ResolveUrl("~/Handlers/TripTracking.ashx") %>';
            var lastSentAt = 0;
            var MIN_GAP_MS = 15000;

            function say(text) { if (state) { state.textContent = text; } }

            if (!navigator.geolocation) {
                say('This browser cannot share a location, so the map will show an estimated position instead.');
                return;
            }

            if (!window.isSecureContext) {
                say('Location sharing needs a secure connection (localhost or https). The map will show an estimated position instead.');
                return;
            }

            function send(position) {
                var now = Date.now();
                if (now - lastSentAt < MIN_GAP_MS) { return; }
                lastSentAt = now;

                var body = 'action=ping'
                         + '&scheduleId=' + encodeURIComponent(scheduleId)
                         + '&lat=' + encodeURIComponent(position.coords.latitude)
                         + '&lng=' + encodeURIComponent(position.coords.longitude);

                var request = new XMLHttpRequest();
                request.open('POST', endpoint, true);
                request.setRequestHeader('Content-Type', 'application/x-www-form-urlencoded');
                request.onload = function () {
                    say(request.status === 200
                        ? 'Sharing position - last sent ' + new Date().toLocaleTimeString()
                        : 'Position could not be sent (' + request.status + '). Still trying.');
                };
                request.onerror = function () { say('Position could not be sent. Still trying.'); };
                request.send(body);
            }

            function refuse(error) {
                say(error && error.code === 1
                    ? 'Location permission was declined, so the map will show an estimated position instead.'
                    : 'Location is unavailable right now. The map will show an estimated position instead.');
            }

            say('Asking for location permission…');
            navigator.geolocation.watchPosition(send, refuse, {
                enableHighAccuracy: true,
                maximumAge: 10000,
                timeout: 20000
            });
        })();
    </script>

</asp:Content>
