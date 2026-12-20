<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/Passengers.Master" AutoEventWireup="true" CodeBehind="TrackBus.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.TrackBus" %>
<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Track Bus
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <%-- Leaflet is served from the solution, not a CDN, so the controls still render
         if the venue has no internet. Only the map tiles need the network. --%>
    <link rel="stylesheet" href="<%= ResolveUrl("~/Scripts/leaflet/leaflet.css") %>" />

    <style>
        /* Addendum A sections A2 and A4 - the map screen, phone first. */
        .track-wrap { max-width: 980px; margin: 0 auto; padding: 0 16px 48px; }

        .track-head { margin: 20px 0 14px; }
        .track-head h1 { font-size: 1.5rem; margin: 0 0 4px; }
        .track-head p  { margin: 0; color: #626E85; font-size: .9rem; line-height: 1.5; }

        .track-picker { margin: 16px 0; }
        .track-picker label {
            display: block; font-size: .72rem; letter-spacing: .1em; text-transform: uppercase;
            color: #626E85; margin-bottom: 6px;
        }
        .track-picker select {
            width: 100%; min-height: 46px; padding: 10px 12px; font-size: .95rem;
            border: 1px solid #D7DFEA; border-radius: 8px; background: #FFFFFF; color: #0B1628;
        }

        #busMap {
            width: 100%; height: 380px; border-radius: 12px; overflow: hidden;
            border: 1px solid #D7DFEA; background: #EAEFF6;
        }
        #mapFallback {
            padding: 16px; font-size: .9rem; color: #34405A; line-height: 1.55;
        }

        .track-status {
            display: flex; flex-wrap: wrap; gap: 10px 20px; align-items: center;
            margin: 14px 0; padding: 14px 16px;
            background: #0B1628; color: #E8EDF5; border-radius: 10px;
        }
        .track-status .badge {
            display: inline-flex; align-items: center; gap: 7px;
            font-size: .72rem; letter-spacing: .08em; text-transform: uppercase;
            padding: 4px 10px; border-radius: 999px; background: #33280F; color: #E8A020;
        }
        .track-status .badge.is-live { background: #12331F; color: #63C08D; }
        .track-status .badge .dot { width: 8px; height: 8px; border-radius: 50%; background: currentColor; }
        @media (prefers-reduced-motion: no-preference) {
            .track-status .badge.is-live .dot { animation: track-pulse 1.8s ease-in-out infinite; }
        }
        @keyframes track-pulse { 0%,100% { opacity: 1; } 50% { opacity: .3; } }
        .track-status .note { flex: 1 1 220px; font-size: .88rem; line-height: 1.45; }
        .track-status .eta { font-size: 1.15rem; font-weight: 700; white-space: nowrap; }
        .track-status .eta span { font-size: .72rem; font-weight: 400; color: #AEBBCE; display: block; }

        .track-facts {
            display: grid; grid-template-columns: repeat(auto-fit, minmax(140px, 1fr)); gap: 12px;
            margin: 14px 0;
        }
        .track-facts div {
            background: #FFFFFF; border: 1px solid #D7DFEA; border-radius: 10px; padding: 12px 14px;
        }
        .track-facts dt {
            font-size: .68rem; letter-spacing: .1em; text-transform: uppercase;
            color: #626E85; margin: 0 0 4px;
        }
        .track-facts dd { margin: 0; font-weight: 600; font-size: .95rem; color: #0B1628; }

        .stop-list { list-style: none; margin: 8px 0 0; padding: 0; }
        .stop-list li {
            position: relative; padding: 0 0 16px 26px; font-size: .92rem; color: #34405A;
        }
        .stop-list li::before {
            content: ""; position: absolute; left: 4px; top: 5px;
            width: 11px; height: 11px; border-radius: 50%;
            background: #FFFFFF; border: 3px solid #2E5F9E; box-sizing: border-box;
        }
        .stop-list li:not(:last-child)::after {
            content: ""; position: absolute; left: 9px; top: 18px; bottom: 0;
            width: 2px; background: #D7DFEA;
        }
        .stop-list li:first-child::before,
        .stop-list li:last-child::before { border-color: #E8A020; }

        /* Bus marker - drawn in CSS so no image files are needed from Leaflet. */
        .bus-pin {
            width: 26px; height: 26px; border-radius: 50%;
            background: #E8A020; border: 3px solid #FFFFFF;
            box-shadow: 0 2px 8px rgba(11,22,40,.5);
        }
        .bus-pin.is-estimated { background: #8794AB; }

        .track-empty {
            padding: 22px; border: 1px dashed #D7DFEA; border-radius: 12px;
            color: #626E85; font-size: .93rem; line-height: 1.55; text-align: center;
        }

        @media (max-width: 640px) {
            #busMap { height: 300px; }
            .track-status .eta { font-size: 1rem; }
        }
    </style>

    <div class="track-wrap">

        <div class="track-head">
            <h1>Where is my bus?</h1>
            <p>This opens on your next trip. The map refreshes on its own every ten seconds.</p>
        </div>

        <asp:Panel ID="pnlNoTrips" runat="server" Visible="false">
            <div class="track-empty">
                <asp:Literal ID="litNoTrips" runat="server"></asp:Literal>
            </div>
        </asp:Panel>

        <asp:Panel ID="pnlTracking" runat="server">

            <div class="track-picker">
                <label for="<%= ddlTrip.ClientID %>">Trip</label>
                <asp:DropDownList ID="ddlTrip" runat="server" ClientIDMode="Static"></asp:DropDownList>
            </div>

            <div id="busMap">
                <div id="mapFallback">Loading the map&hellip;</div>
            </div>

            <div class="track-status">
                <span class="badge" id="liveBadge"><span class="dot"></span><span id="liveLabel">Waiting</span></span>
                <span class="note" id="positionNote">Fetching this trip&rsquo;s position&hellip;</span>
                <span class="eta" id="etaValue">&mdash;<span>time to destination</span></span>
            </div>

            <dl class="track-facts">
                <div><dt>Route</dt><dd id="factRoute">&mdash;</dd></div>
                <div><dt>Bus</dt><dd id="factBus">&mdash;</dd></div>
                <div><dt>Driver</dt><dd id="factDriver">&mdash;</dd></div>
                <div><dt>Departs</dt><dd id="factDeparts">&mdash;</dd></div>
                <div><dt>Arrives</dt><dd id="factArrives">&mdash;</dd></div>
                <div><dt>Status</dt><dd id="factStatus">&mdash;</dd></div>
            </dl>

            <h2 style="font-size:1.05rem;margin:22px 0 6px;">Stops on this route</h2>
            <ul class="stop-list" id="stopList"></ul>

        </asp:Panel>

    </div>

    <script src="<%= ResolveUrl("~/Scripts/leaflet/leaflet.js") %>"></script>
    <script type="text/javascript">
        // ------------------------------------------------------------------
        // ADDENDUM A section A2 - the passenger half of live tracking.
        //
        // Polls Handlers/TripTracking.ashx every 10 seconds and redraws. The page
        // works in three descending states, so it is never simply broken:
        //
        //   1. Leaflet present + tiles reachable -> full map
        //   2. Leaflet missing or offline        -> the stop list below carries the
        //                                           route, and the status strip still
        //                                           shows where the bus is
        //   3. No trips at all                   -> an explanatory panel instead
        // ------------------------------------------------------------------
        (function () {
            var endpoint = '<%= ResolveUrl("~/Handlers/TripTracking.ashx") %>';
            var picker = document.getElementById('ddlTrip');
            if (!picker) return;

            var POLL_MS = 10000;
            var map = null, routeLine = null, busMarker = null, stopLayer = null;
            var haveMap = (typeof L !== 'undefined' && L && L.map);
            var fittedFor = null;
            var timer = null;

            function text(id, value) {
                var el = document.getElementById(id);
                if (el) { el.textContent = value; }
            }

            if (haveMap) {
                var fallback = document.getElementById('mapFallback');
                if (fallback && fallback.parentNode) { fallback.parentNode.removeChild(fallback); }

                map = L.map('busMap', { scrollWheelZoom: false }).setView([-32.9765, 27.888], 8);
                L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
                    maxZoom: 18,
                    attribution: '&copy; OpenStreetMap contributors'
                }).addTo(map);
                stopLayer = L.layerGroup().addTo(map);
            } else {
                // No Leaflet, or it failed to load. Collapse the empty map box rather
                // than leaving 380px of grey, and point at what IS on the page.
                var box = document.getElementById('busMap');
                if (box) { box.style.height = 'auto'; }
                text('mapFallback',
                    'The map could not load, so this route is shown as a stop list below. '
                    + 'Where the bus is, and how long it has to run, are shown underneath.');
            }

            function drawMap(data) {
                if (!haveMap || !data.stops || data.stops.length === 0) return;

                var points = data.stops.map(function (s) { return [s.lat, s.lng]; });

                if (routeLine) { map.removeLayer(routeLine); }
                routeLine = L.polyline(points, { color: '#2E5F9E', weight: 5, opacity: .75 }).addTo(map);

                stopLayer.clearLayers();
                data.stops.forEach(function (s, i) {
                    var terminus = (i === 0 || i === data.stops.length - 1);
                    L.circleMarker([s.lat, s.lng], {
                        radius: terminus ? 7 : 5,
                        color: terminus ? '#E8A020' : '#2E5F9E',
                        weight: 3, fillColor: '#FFFFFF', fillOpacity: 1
                    }).bindTooltip(String(s.name).replace(/[&<>"']/g, function (c) { return '&#' + c.charCodeAt(0) + ';'; })).addTo(stopLayer);
                });

                // Fit once per trip, so the map does not jump while someone is panning.
                if (fittedFor !== data.scheduleId) {
                    map.fitBounds(routeLine.getBounds(), { padding: [30, 30] });
                    fittedFor = data.scheduleId;
                }

                if (busMarker) { map.removeLayer(busMarker); busMarker = null; }
                if (data.position) {
                    var live = data.source === 'GPS';
                    busMarker = L.marker([data.position.lat, data.position.lng], {
                        icon: L.divIcon({
                            className: '',
                            html: '<div class="bus-pin' + (live ? '' : ' is-estimated') + '"></div>',
                            iconSize: [26, 26],
                            iconAnchor: [13, 13]
                        })
                    }).addTo(map);
                    busMarker.bindTooltip(live ? 'Bus (live)' : 'Bus (estimated)');
                }
            }

            function drawStops(data) {
                var list = document.getElementById('stopList');
                if (!list) return;
                list.innerHTML = '';
                (data.stops || []).forEach(function (s) {
                    var li = document.createElement('li');
                    li.textContent = s.name;
                    list.appendChild(li);
                });
            }

            function render(data) {
                var badge = document.getElementById('liveBadge');
                var live = data.source === 'GPS';
                if (badge) { badge.className = 'badge' + (live ? ' is-live' : ''); }

                text('liveLabel', live ? 'Live' : (data.source === 'Estimated' ? 'Estimated' : 'No position'));
                text('positionNote', data.positionNote || '');
                text('factRoute', data.routeName || '—');
                text('factBus', data.busNumber || '—');
                text('factDriver', data.driverName || '—');
                text('factDeparts', data.departure || '—');
                text('factArrives', data.arrival || '—');
                text('factStatus', data.status === 'InProgress' ? 'On the road' : (data.status || '—'));

                var eta = document.getElementById('etaValue');
                if (eta) {
                    var label = '<span>time to destination</span>';
                    if (data.etaMinutes === null || typeof data.etaMinutes === 'undefined') {
                        eta.innerHTML = '&mdash;' + label;
                    } else if (data.etaMinutes < 1) {
                        eta.innerHTML = 'Arriving' + label;
                    } else if (data.etaMinutes < 60) {
                        eta.innerHTML = Math.round(data.etaMinutes) + ' min' + label;
                    } else {
                        var h = Math.floor(data.etaMinutes / 60), m = Math.round(data.etaMinutes % 60);
                        eta.innerHTML = h + 'h ' + m + 'm' + label;
                    }
                }

                drawStops(data);
                drawMap(data);
            }

            function poll() {
                var scheduleId = picker.value;
                if (!scheduleId) return;

                var request = new XMLHttpRequest();
                request.open('GET', endpoint + '?action=status&scheduleId=' + encodeURIComponent(scheduleId), true);
                request.onload = function () {
                    if (request.status !== 200) {
                        text('positionNote', 'Tracking is unavailable right now. Trying again shortly.');
                        return;
                    }
                    try { render(JSON.parse(request.responseText)); }
                    catch (e) { text('positionNote', 'Tracking returned something unreadable.'); }
                };
                request.onerror = function () {
                    text('positionNote', 'Could not reach the tracking service. Trying again shortly.');
                };
                request.send();
            }

            function restart() {
                fittedFor = null;
                if (timer) { clearInterval(timer); }
                poll();
                timer = setInterval(poll, POLL_MS);
            }

            picker.addEventListener('change', restart);
            restart();
        })();
    </script>

</asp:Content>
