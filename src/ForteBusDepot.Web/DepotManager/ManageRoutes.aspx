<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/DepotManager.Master" AutoEventWireup="true" CodeBehind="ManageRoutes.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.ManageRoutes" %>

<%-- ============================================================
     UC4 - Manage Routes.

     Addendum A section A2 gave the system a RouteStops table -
     "ordered stops with coordinates, so a route can be drawn on a
     map and a destination picked" - but nothing ever wrote to it
     except a seed script. This page writes it: the stops placed
     here ARE the route line the driver and the passenger see, so a
     route created here appears on both maps with no further work
     and no schema change.

     ONE WAY TO DO EACH THING
     ------------------------
     The first version of this screen had four ways to place a
     stop: type in the location box, search in a second box above
     the map, choose from a dropdown, or click the map. Four
     controls for one job, and the box the administrator naturally
     types in was the one that did nothing.

     Now the LOCATION BOXES are the input - each one searches as
     you type - and the map is output only. Nothing is clicked on
     the map and there is no second search box.
     ============================================================ --%>

<asp:Content ID="ContentHead" ContentPlaceHolderID="HeadContent" runat="server">

    <%-- Leaflet is served from the solution, not a CDN, so the page still works
         if the venue has no internet. Only the map TILES need the network. --%>
    <link rel="stylesheet" href="<%= ResolveUrl("~/Scripts/leaflet/leaflet.css") %>" />

    <style>
        .map-card { display: flex; flex-direction: column; }

        #routeMap {
            width: 100%;
            flex: 1 1 auto;
            min-height: 460px;
            border-radius: 8px;
            overflow: hidden;
            border: 1px solid rgba(255,255,255,.12);
            background: #1A3358;
        }

        #routeMapFallback { padding: 16px; font-size: .88rem; line-height: 1.55; }

        .map-hint { font-size: .8rem; line-height: 1.55; opacity: .75; margin: 12px 0 0; }

        /* ---- a location box with its suggestion list ---- */
        .field-search { position: relative; }

        .suggest {
            position: absolute;
            z-index: 900;
            left: 0;
            right: 0;
            top: 100%;
            margin: 4px 0 0;
            padding: 0;
            list-style: none;
            max-height: 230px;
            overflow-y: auto;
            background: linear-gradient(145deg, #112240 0%, #1A3358 100%);
            border: 1px solid rgba(255,255,255,.14);
            border-radius: 6px;
            box-shadow: 0 10px 26px rgba(0,0,0,.5);
        }

            .suggest:empty { display: none; }

            .suggest li {
                padding: 9px 12px;
                font-size: .82rem;
                line-height: 1.35;
                cursor: pointer;
                border-bottom: 1px solid rgba(255,255,255,.06);
            }

                .suggest li:last-child { border-bottom: none; }

                .suggest li:hover,
                .suggest li.is-active { background: rgba(255,255,255,.08); }

                .suggest li strong { display: block; font-size: .88rem; }

                .suggest li small { opacity: .65; }

            /* "Searching…", "nothing found", "offline" - not selectable */
            .suggest li.is-note { cursor: default; opacity: .7; }

                .suggest li.is-note:hover { background: transparent; }

            /* A curated place, matched offline - marked so it is obviously
               the more reliable of the two kinds of result. */
            .suggest li .tag {
                float: right;
                font-size: .6rem;
                letter-spacing: .1em;
                text-transform: uppercase;
                opacity: .6;
            }

        /* ---- what a box has actually pinned ---- */
        .pin-state {
            font-size: .76rem;
            margin-top: 6px;
            line-height: 1.5;
            display: flex;
            align-items: center;
            gap: 7px;
        }

            .pin-state.is-set { color: #7ee094; }

            .pin-state.is-unset { opacity: .7; }

        /* ---- stops along the way ---- */
        .via-list { display: flex; flex-wrap: wrap; gap: 8px; margin-top: 10px; }

            .via-list:empty { display: none; }

        .via-chip {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            padding: 5px 6px 5px 12px;
            border-radius: 20px;
            font-size: .8rem;
            background: rgba(255,255,255,.07);
            border: 1px solid rgba(255,255,255,.10);
        }

            .via-chip button {
                border: 0;
                background: transparent;
                color: #f08b93;
                font-size: 1rem;
                line-height: 1;
                cursor: pointer;
                padding: 0 4px;
            }

        .map-pin {
            width: 22px; height: 22px; border-radius: 50%;
            border: 3px solid #ffffff;
            box-shadow: 0 2px 6px rgba(0,0,0,.5);
            background: #2E5F9E;
            display: flex; align-items: center; justify-content: center;
            font-size: .6rem; font-weight: 700; color: #fff;
        }

        .map-pin.is-start { background: #2eb87a; }
        .map-pin.is-end { background: #e8b84b; color: #14233c; }

        @media (max-width: 1100px) {
            #routeMap { min-height: 320px; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <!-- PAGE HEADER -->
    <div class="page-header">
        <div>
            <div class="page-title">Manage Routes</div>
            <div class="page-subtitle">
                Create and manage transport routes for the East London service area
            </div>
        </div>

        <asp:Button ID="btnNew" runat="server"
            Text="+ New Route"
            CssClass="btn btn-primary"
            OnClick="btnNew_Click" />
    </div>

    <!-- MESSAGE -->
    <asp:Label ID="lblMessage" runat="server"></asp:Label>

    <!-- STATS -->
    <div class="grid-3" style="margin-bottom: 20px;">

        <div class="stat-card amber">
            <div class="stat-label">Total Routes</div>
            <div class="stat-val">
                <asp:Label ID="lblTotalRoutes" runat="server" Text="0"></asp:Label>
            </div>
            <div class="stat-icon"><i class="ti ti-route"></i></div>
        </div>

        <div class="stat-card green">
            <div class="stat-label">Active Routes</div>
            <div class="stat-val">
                <asp:Label ID="lblActiveRoutes" runat="server" Text="0"></asp:Label>
            </div>
            <div class="stat-icon"><i class="ti ti-check"></i></div>
        </div>

        <div class="stat-card red">
            <div class="stat-label">Inactive Routes</div>
            <div class="stat-val">
                <asp:Label ID="lblInactiveRoutes" runat="server" Text="0"></asp:Label>
            </div>
            <div class="stat-icon"><i class="ti ti-x"></i></div>
        </div>

    </div>

    <!-- MAIN GRID -->
    <div class="grid-2">

        <!-- ROUTE FORM -->
        <div class="card">

            <div class="card-title">
                <i class="ti ti-map-2"></i>
                Route Information
            </div>

            <asp:HiddenField ID="hfRouteID" runat="server" />

            <%-- The whole stop list travels in here as JSON, in map order:
                 start, any stops along the way, destination. --%>
            <asp:HiddenField ID="hfStops" runat="server" />

            <div class="form-group">
                <label class="form-label">Route Name</label>
                <asp:TextBox ID="txtRouteName" runat="server" CssClass="form-control"
                    placeholder="e.g. Vincent to UFH" />
            </div>

            <div class="form-group field-search">
                <label class="form-label">Start Location</label>
                <asp:TextBox ID="txtStartLocation" runat="server" CssClass="form-control"
                    placeholder="Type a suburb or address, then pick a result"
                    autocomplete="off" />
                <ul class="suggest" id="suggestStart"></ul>
                <div class="pin-state is-unset" id="stateStart">Not placed on the map yet.</div>
            </div>

            <div class="form-group field-search">
                <label class="form-label">End Location</label>
                <asp:TextBox ID="txtEndLocation" runat="server" CssClass="form-control"
                    placeholder="Type a suburb or address, then pick a result"
                    autocomplete="off" />
                <ul class="suggest" id="suggestEnd"></ul>
                <div class="pin-state is-unset" id="stateEnd">Not placed on the map yet.</div>
            </div>

            <div class="form-group field-search">
                <label class="form-label">Stops Along the Way <span style="opacity:.6;font-weight:400;">- optional</span></label>
                <input type="text" id="txtVia" class="form-control"
                    placeholder="Add a stop between the two ends" autocomplete="off" />
                <ul class="suggest" id="suggestVia"></ul>
                <p class="map-hint" style="margin-top:6px;">
                    Two points draw a straight line. Adding the suburbs the bus passes through
                    bends the route along the road instead of cutting across town.
                </p>
                <div class="via-list" id="viaList"></div>
            </div>

            <div class="grid-2">

                <div class="form-group">
                    <label class="form-label">Estimated Duration</label>
                    <asp:TextBox ID="txtDuration" runat="server" CssClass="form-control"
                        placeholder="e.g. 45 min" />
                    <p class="map-hint" style="margin-top:6px;">
                        Distance at 45 km/h, the town average the scheduler uses.
                    </p>
                </div>

                <div class="form-group">
                    <label class="form-label">Distance (KM)</label>
                    <asp:TextBox ID="txtDistance" runat="server" CssClass="form-control" />
                    <p class="map-hint" style="margin-top:6px;">
                        Measured along the placed stops, plus 25% for road distance.
                        Overwrite it if you know the real figure.
                    </p>
                </div>

            </div>

            <div class="form-group">
                <label class="form-label">Route Status</label>

                <asp:DropDownList ID="ddlStatus" runat="server" CssClass="form-control">
                    <asp:ListItem Text="Active" Value="1"></asp:ListItem>
                    <asp:ListItem Text="Inactive" Value="0"></asp:ListItem>
                </asp:DropDownList>
            </div>

            <div style="display: flex; gap: 10px;">

                <asp:Button ID="btnSave" runat="server"
                    Text="Save Route"
                    CssClass="btn btn-primary"
                    OnClick="btnSave_Click" />

                <asp:Button ID="btnClear" runat="server"
                    Text="Clear"
                    CssClass="btn btn-clear"
                    OnClick="btnClear_Click" />

            </div>

        </div>

        <!-- ROUTE MAP - output only -->
        <div class="card map-card">

            <div class="card-title">
                <i class="ti ti-map-pin"></i>
                Route Map
            </div>

            <div id="routeMap">
                <div id="routeMapFallback">Loading the map&hellip;</div>
            </div>

            <p class="map-hint" id="mapSummary">
                Fill in the start and end locations and the route will draw itself here.
            </p>

        </div>

    </div>

    <!-- ROUTES TABLE -->
    <div class="card" style="margin-top: 20px;">

        <div class="card-title">
            <i class="ti ti-list"></i>
            Existing Routes
        </div>

        <%-- ============================================================
             A route that trips have been assigned to cannot be deleted
             (spec 1.7 - the trip history must still resolve to a route
             name), so it is deactivated instead. Clearing takes the next
             step: an already-inactive route comes off this list without
             leaving the database. Show cleared brings it back.
             ============================================================ --%>
        <div class="list-toolbar">

            <asp:Label ID="lblClearedNote" runat="server" CssClass="list-note"></asp:Label>

            <div class="list-toolbar-actions">
                <asp:Button ID="btnClearAllRoutes" runat="server"
                    Text="Clear all inactive"
                    CssClass="btn"
                    CausesValidation="false"
                    OnClick="btnClearAllRoutes_Click"
                    OnClientClick="return confirm('Clear every inactive route from this list? Nothing is deleted - Show cleared brings them back.');" />

                <asp:Button ID="btnToggleCleared" runat="server"
                    Text="Show cleared"
                    CssClass="btn btn-primary"
                    CausesValidation="false"
                    OnClick="btnToggleCleared_Click" />
            </div>

        </div>

        <asp:GridView ID="gvRoutes" runat="server"
            AutoGenerateColumns="False"
            CssClass="tbl"
            EmptyDataText="No routes to show. If you have cleared rows, choose Show cleared."
            OnRowDataBound="gvRoutes_RowDataBound"
            OnRowCommand="gvRoutes_RowCommand">

            <Columns>

                <asp:BoundField DataField="RouteName" HeaderText="Route" />
                <asp:BoundField DataField="StartLocation" HeaderText="From" />
                <asp:BoundField DataField="EndLocation" HeaderText="To" />
                <asp:BoundField DataField="EstimatedDuration" HeaderText="Duration" />
                <asp:BoundField DataField="DistanceKM" HeaderText="KM" />

                <%-- Whether a route has been mapped is the thing an administrator now
                     most needs to see: an unmapped route cannot be drawn for the
                     driver or the passenger. --%>
                <asp:TemplateField HeaderText="Map">
                    <ItemTemplate>
                        <span class='badge <%# Convert.ToInt32(Eval("StopCount")) > 1 ? "badge-green" : "badge-red" %>'>
                            <%# Convert.ToInt32(Eval("StopCount")) > 1
                                ? Convert.ToInt32(Eval("StopCount")) + " stops"
                                : "Not mapped" %>
                        </span>
                    </ItemTemplate>
                </asp:TemplateField>

                <asp:TemplateField HeaderText="Status">
                    <ItemTemplate>
                        <span class='badge <%# Convert.ToBoolean(Eval("IsActive")) ? "badge-green" : "badge-red" %>'>
                            <%# Convert.ToBoolean(Eval("IsActive")) ? "Active" : "Inactive" %>
                        </span>
                    </ItemTemplate>
                </asp:TemplateField>

                <%-- Only ever populated while Show cleared is on. --%>

                <asp:TemplateField HeaderText="Actions">
                    <ItemTemplate>

                        <asp:LinkButton ID="btnEdit" runat="server"
                            Text="Edit"
                            CssClass="btn btn-act btn-edit"
                            CommandName="EditRoute"
                            CommandArgument='<%# Eval("RouteID") %>' />

                        <asp:LinkButton ID="btnDelete" runat="server"
                            Text="Delete"
                            CssClass="btn btn-act btn-danger"
                            CommandName="DeleteRoute"
                            CommandArgument='<%# Eval("RouteID") %>'
                            Visible='<%# Eval("HiddenAt") == DBNull.Value %>'
                            OnClientClick="return confirm('Delete this route?');" />

                        <%-- Clear is offered only for an inactive route: an active one
                             is still being assigned trips and must stay visible. --%>
                        <asp:LinkButton ID="btnClearRow" runat="server"
                            Text="Clear"
                            CssClass="btn btn-act btn-clear"
                            CommandName="ClearRoute"
                            CommandArgument='<%# Eval("RouteID") %>'
                            ToolTip="Hide this inactive route from the list. Nothing is deleted."
                            Visible='<%# Eval("HiddenAt") == DBNull.Value
                                      && Eval("IsActive") != DBNull.Value
                                      && !Convert.ToBoolean(Eval("IsActive")) %>' />

                        <asp:LinkButton ID="btnRestoreRow" runat="server"
                            Text="Restore"
                            CssClass="btn btn-act btn-restore"
                            CommandName="RestoreRoute"
                            CommandArgument='<%# Eval("RouteID") %>'
                            ToolTip="Put this route back on the list."
                            Visible='<%# Eval("HiddenAt") != DBNull.Value %>' />

                    </ItemTemplate>
                </asp:TemplateField>

            </Columns>

        </asp:GridView>

    </div>

    <script src="<%= ResolveUrl("~/Scripts/leaflet/leaflet.js") %>"></script>
    <script type="text/javascript">
        // ==================================================================
        // ROUTE BUILDER
        //
        // The three location boxes are the only input. Each one searches as you
        // type and, when a result is picked, records that place's coordinates.
        // The map is a picture of the result - it is never clicked.
        //
        // Two sources answer every search:
        //   1. KNOWN PLACES - the depot's own list, matched in the browser.
        //      Instant, works offline, and the coordinates are curated. Shown first.
        //   2. NOMINATIM - OpenStreetMap's geocoder, for anything else. Needs the
        //      internet, bounded to the East London viewbox, and rate-limited to
        //      one request a second by its usage policy.
        //
        // What is SAVED is always a stored coordinate. The geocoder is consulted
        // once, while the route is being authored, and never at run time - which
        // keeps the decision recorded in 02_Sprint2_Schema.sql intact for every
        // screen a passenger or driver loads.
        // ==================================================================
        (function () {

            // East London service area, mirrored by the server-side check in
            // ManageRoutes.aspx.cs. Routes are local to the depot's own town.
            var BOUNDS = { south: -33.15, west: 27.55, north: -32.80, east: 28.20 };
            var CENTRE = [-32.9765, 27.888];

            // Curated places. Same list as Scripts/02b_Sprint2_SeedRouteStops.sql,
            // widened with the suburbs a local route is most likely to touch.
            var PLACES = [
                ['Forte Bus Depot', -32.976500, 27.888000],
                ['Gompo Town', -32.976000, 27.893000],
                ['East London CBD', -33.015300, 27.911600],
                ['UFH East London Campus', -33.013600, 27.904100],
                ['Southernwood', -33.006000, 27.901000],
                ['Duncan Village', -32.984600, 27.871200],
                ['Amalinda', -32.982200, 27.857000],
                ['Mdantsane', -32.940700, 27.762000],
                ['Vincent', -32.987800, 27.906800],
                ['Nahoon', -32.988000, 27.941000],
                ['Beacon Bay', -32.960000, 27.960000],
                ['Gonubie', -32.937000, 28.030000],
                ['Quigney', -33.021000, 27.917000],
                ['Braelyn', -32.994000, 27.884000],
                ['Cambridge', -32.983000, 27.884000],
                ['Buffalo Flats', -33.001000, 27.858000],
                ['Sunnyridge', -32.995000, 27.870000],
                ['Nahoon Valley', -32.981000, 27.930000],
                ['Bonnie Doon', -32.995000, 27.930000],
                ['Abbotsford', -32.972000, 27.905000],
                ['Baysville', -33.001000, 27.918000],
                ['Berea', -33.005000, 27.908000],
                ['Dorchester Heights', -32.968000, 27.898000],
                ['Haven Hills', -32.970000, 27.880000],
                ['Scenery Park', -32.955000, 27.815000],
                ['Potsdam', -32.925000, 27.800000],
                ['East London Airport', -33.035600, 27.826000]
            ];

            // Control ids come from the server: a control's rendered id depends on the
            // master page and the content placeholder, so guessing it is what silently
            // broke the distance box in the first version of this screen.
            var ID = {
                stops: '<%= hfStops.ClientID %>',
                start: '<%= txtStartLocation.ClientID %>',
                end: '<%= txtEndLocation.ClientID %>',
                distance: '<%= txtDistance.ClientID %>',
                duration: '<%= txtDuration.ClientID %>'
            };

            // The 45 km/h town default the schema puts on Routes.AverageSpeedKph and
            // the scheduler uses for arrival times, so the two agree.
            var TOWN_SPEED_KPH = 45;
            var ROAD_FACTOR = 1.25;

            var field = document.getElementById(ID.stops);
            var startBox = document.getElementById(ID.start);
            var endBox = document.getElementById(ID.end);
            var viaBox = document.getElementById('txtVia');
            if (!field || !startBox || !endBox) { return; }

            // ---------- state ----------
            // start and end are single places; via is everything between them.
            var start = null, end = null, via = [];

            function allStops() {
                var list = [];
                if (start) { list.push(start); }
                list = list.concat(via);
                if (end) { list.push(end); }
                return list;
            }

            // ---------- map (output only) ----------
            var map = null, line = null, markers = null;
            var haveMap = (typeof L !== 'undefined' && L && L.map);

            if (haveMap) {
                var fb = document.getElementById('routeMapFallback');
                if (fb && fb.parentNode) { fb.parentNode.removeChild(fb); }

                map = L.map('routeMap', {
                    maxBounds: [[BOUNDS.south, BOUNDS.west], [BOUNDS.north, BOUNDS.east]],
                    maxBoundsViscosity: 1.0,
                    minZoom: 10
                }).setView(CENTRE, 12);

                L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
                    maxZoom: 18,
                    attribution: '&copy; OpenStreetMap contributors'
                }).addTo(map);

                markers = L.layerGroup().addTo(map);
            } else {
                var boxEl = document.getElementById('routeMap');
                if (boxEl) { boxEl.style.minHeight = '0'; boxEl.style.height = 'auto'; }
                var note = document.getElementById('routeMapFallback');
                if (note) {
                    note.textContent = 'The map could not load, so the route is not drawn. '
                        + 'The locations you pick are still saved and will draw on the '
                        + 'driver and passenger maps.';
                }
            }

            // ---------- geometry ----------
            function distanceKm() {
                var stops = allStops(), total = 0;
                for (var i = 1; i < stops.length; i++) {
                    var a = stops[i - 1], b = stops[i];
                    var R = 6371,
                        dLat = (b.lat - a.lat) * Math.PI / 180,
                        dLng = (b.lng - a.lng) * Math.PI / 180,
                        la1 = a.lat * Math.PI / 180,
                        la2 = b.lat * Math.PI / 180;
                    var h = Math.sin(dLat / 2) * Math.sin(dLat / 2)
                          + Math.cos(la1) * Math.cos(la2) * Math.sin(dLng / 2) * Math.sin(dLng / 2);
                    total += R * 2 * Math.asin(Math.sqrt(h));
                }
                return total * ROAD_FACTOR;
            }

            function durationText(km) {
                var minutes = Math.round((km / TOWN_SPEED_KPH) * 60 / 5) * 5;   // nearest 5
                if (minutes < 5) { minutes = 5; }
                if (minutes < 60) { return minutes + ' min'; }

                var hours = Math.floor(minutes / 60), rest = minutes % 60;
                return rest === 0 ? hours + ' h' : hours + ' h ' + rest + ' min';
            }

            function setValue(id, value) {
                var el = document.getElementById(id);
                if (el) { el.value = value; }
            }

            function inServiceArea(lat, lng) {
                return lat >= BOUNDS.south && lat <= BOUNDS.north
                    && lng >= BOUNDS.west && lng <= BOUNDS.east;
            }

            // ---------- render ----------
            function pinState(el, place, what) {
                if (!el) { return; }
                if (place) {
                    el.className = 'pin-state is-set';
                    el.textContent = '✓ Placed at ' + place.lat.toFixed(4) + ', ' + place.lng.toFixed(4);
                } else {
                    el.className = 'pin-state is-unset';
                    el.textContent = 'Not placed on the map yet. Pick a result so the '
                                   + what + ' has a position.';
                }
            }

            function drawVia() {
                var list = document.getElementById('viaList');
                if (!list) { return; }
                list.innerHTML = '';

                via.forEach(function (v, i) {
                    var chip = document.createElement('span');
                    chip.className = 'via-chip';
                    chip.appendChild(document.createTextNode(v.name));

                    var x = document.createElement('button');
                    x.type = 'button';
                    x.innerHTML = '&times;';
                    x.setAttribute('aria-label', 'Remove ' + v.name);
                    x.addEventListener('click', function () { via.splice(i, 1); sync(); });
                    chip.appendChild(x);

                    list.appendChild(chip);
                });
            }

            function drawMap() {
                if (!haveMap) { return; }

                markers.clearLayers();
                if (line) { map.removeLayer(line); line = null; }

                var stops = allStops();
                if (stops.length === 0) { return; }

                var points = stops.map(function (s) { return [s.lat, s.lng]; });

                if (points.length > 1) {
                    line = L.polyline(points, { color: '#2E5F9E', weight: 5, opacity: .8 }).addTo(map);
                }

                stops.forEach(function (s, i) {
                    var isStart = (s === start), isEnd = (s === end && stops.length > 1);
                    L.marker([s.lat, s.lng], {
                        icon: L.divIcon({
                            className: '',
                            html: '<div class="map-pin' + (isStart ? ' is-start' : (isEnd ? ' is-end' : ''))
                                + '">' + (isStart ? 'A' : (isEnd ? 'B' : String(i))) + '</div>',
                            iconSize: [22, 22],
                            iconAnchor: [11, 11]
                        })
                    }).bindTooltip(String(s.name).replace(/[&<>"']/g, function (c) { return '&#' + c.charCodeAt(0) + ';'; })).addTo(markers);
                });

                if (points.length > 1) {
                    map.fitBounds(L.latLngBounds(points), { padding: [34, 34] });
                } else {
                    map.setView(points[0], 14);
                }
            }

            function summary() {
                var el = document.getElementById('mapSummary');
                if (!el) { return; }

                var stops = allStops();
                if (stops.length < 2) {
                    el.textContent = 'Fill in the start and end locations and the route will draw itself here.';
                    return;
                }

                el.textContent = stops.map(function (s) { return s.name; }).join('  →  ')
                               + '   ·   ' + distanceKm().toFixed(1) + ' km';
            }

            function sync() {
                field.value = JSON.stringify(allStops());

                pinState(document.getElementById('stateStart'), start, 'start');
                pinState(document.getElementById('stateEnd'), end, 'destination');

                drawVia();
                drawMap();
                summary();

                if (start && end) {
                    var km = distanceKm();
                    setValue(ID.distance, km.toFixed(1));
                    setValue(ID.duration, durationText(km));
                }
            }

            // ==============================================================
            // SEARCH
            // ==============================================================
            var lastRequestAt = 0;

            function knownMatches(q) {
                var needle = q.toLowerCase();
                return PLACES.filter(function (p) { return p[0].toLowerCase().indexOf(needle) !== -1; })
                             .slice(0, 6)
                             .map(function (p) {
                                 return { name: p[0], lat: p[1], lng: p[2], known: true, detail: 'East London' };
                             });
            }

            function geocode(q, done, fail) {
                // Nominatim allows one request a second. The debounce below means a
                // request only leaves after the typing pauses; this is the hard floor
                // underneath it.
                var wait = Math.max(0, 1100 - (Date.now() - lastRequestAt));

                setTimeout(function () {
                    lastRequestAt = Date.now();

                    // bounded=1 with the service-area viewbox means a search for
                    // "Main Street" cannot come back with one in Cape Town.
                    var url = 'https://nominatim.openstreetmap.org/search'
                            + '?format=jsonv2&limit=6&countrycodes=za&bounded=1'
                            + '&viewbox=' + BOUNDS.west + ',' + BOUNDS.north
                                          + ',' + BOUNDS.east + ',' + BOUNDS.south
                            + '&q=' + encodeURIComponent(q);

                    var request = new XMLHttpRequest();
                    request.open('GET', url, true);
                    request.onload = function () {
                        if (request.status !== 200) { fail('The address service answered ' + request.status + '.'); return; }
                        var found;
                        try { found = JSON.parse(request.responseText); }
                        catch (e) { fail('The address service returned something unreadable.'); return; }

                        done((found || []).map(function (r) {
                            return {
                                name: r.name || String(r.display_name || '').split(',')[0],
                                detail: r.display_name || '',
                                lat: parseFloat(r.lat),
                                lng: parseFloat(r.lon),
                                known: false
                            };
                        }).filter(function (r) { return inServiceArea(r.lat, r.lng); }));
                    };
                    request.onerror = function () {
                        fail('Could not reach the address service - you are probably offline. '
                           + 'The places in the depot list still work.');
                    };
                    request.send();
                }, wait);
            }

            /// Wires one text box to a suggestion list. onPick receives the chosen place.
            function attachSearch(box, listId, onPick) {
                var list = document.getElementById(listId);
                if (!box || !list) { return; }

                var timer = null;

                function clear() { list.innerHTML = ''; }

                function note(text) {
                    var li = document.createElement('li');
                    li.className = 'is-note';
                    li.textContent = text;
                    list.appendChild(li);
                }

                function render(places, appending) {
                    if (!appending) { clear(); }

                    places.forEach(function (p) {
                        var li = document.createElement('li');

                        var head = document.createElement('strong');
                        head.textContent = p.name;
                        if (p.known) {
                            var tag = document.createElement('span');
                            tag.className = 'tag';
                            tag.textContent = 'depot list';
                            head.appendChild(tag);
                        }
                        li.appendChild(head);

                        var detail = document.createElement('small');
                        detail.textContent = p.detail || '';
                        li.appendChild(detail);

                        li.addEventListener('mousedown', function (e) {
                            // mousedown, not click: blur fires first and would hide the
                            // list before a click could land on it.
                            e.preventDefault();
                            box.value = p.name;
                            clear();
                            onPick({ name: p.name, lat: p.lat, lng: p.lng });
                        });

                        list.appendChild(li);
                    });
                }

                box.addEventListener('input', function () {
                    var q = box.value.trim();
                    if (timer) { clearTimeout(timer); }

                    if (q.length < 3) { clear(); return; }

                    // The depot's own places answer immediately and offline.
                    var known = knownMatches(q);
                    render(known, false);
                    if (known.length === 0) { note('Searching…'); }

                    // Then the geocoder fills in anything the list does not cover.
                    timer = setTimeout(function () {
                        geocode(q,
                            function (found) {
                                var names = known.map(function (k) { return k.name.toLowerCase(); });
                                var extra = found.filter(function (f) {
                                    return names.indexOf(f.name.toLowerCase()) === -1;
                                });

                                clear();
                                render(known, true);
                                render(extra, true);

                                if (!list.children.length) {
                                    note('Nothing found in the East London area for "' + q + '".');
                                }
                            },
                            function (message) {
                                if (known.length === 0) { clear(); note(message); }
                            });
                    }, 800);
                });

                box.addEventListener('blur', function () {
                    // Long enough for a mousedown on a suggestion to be processed.
                    setTimeout(clear, 150);
                });
            }

            attachSearch(startBox, 'suggestStart', function (place) { start = place; sync(); });
            attachSearch(endBox, 'suggestEnd', function (place) { end = place; sync(); });
            attachSearch(viaBox, 'suggestVia', function (place) {
                via.push(place);
                if (viaBox) { viaBox.value = ''; }
                sync();
            });

            // ---------- initial state ----------
            // On Edit the server puts the route's saved stops in the hidden field, so
            // the map opens on the existing route. First is the start, last the
            // destination, everything between is a stop along the way.
            try {
                var initial = field.value ? JSON.parse(field.value) : [];
                if (initial && initial.length) {
                    start = initial[0];
                    end = initial.length > 1 ? initial[initial.length - 1] : null;
                    via = initial.slice(1, Math.max(1, initial.length - 1));
                }
            } catch (e) { start = end = null; via = []; }

            sync();
        })();
    </script>

</asp:Content>
