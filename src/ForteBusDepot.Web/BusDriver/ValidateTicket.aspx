<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/BusDriver.Master" AutoEventWireup="true" CodeBehind="ValidateTicket.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.ValidateTicket" %>
<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">Check a pass</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="TopBarTitle" runat="server">Check a pass</asp:Content>
<asp:Content ID="Content3" ContentPlaceHolderID="TopBarBreadcrumb" runat="server">Boarding</asp:Content>

<%-- ============================================================
     The page styled itself for a LIGHT background - white scan box,
     #D7DFEA borders, #626E85 note text - while the driver theme is
     dark navy, so the card floated as a white slab and the note text
     was barely readable. Rebuilt on the theme's variables. Class
     names are unchanged, because the code-behind sets
     pnlVerdict.CssClass = "verdict " + ok|used|bad and the scanner
     script looks controls up by ID.
     ============================================================ --%>
<asp:Content ID="Content5" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        /* Addendum A sections A3 and A4 - read at arm's length, on a phone, in a hurry.
           The verdict is a colour and one word before it is anything else. */
        .check-wrap {
            max-width: 540px;
            margin: 0 auto;
            padding: 0 0 40px;
        }

        .verdict {
            border-radius: var(--radius-lg);
            padding: 30px 24px;
            text-align: center;
            margin-bottom: 20px;
            border: 1px solid transparent;
            box-shadow: var(--shadow-card);
        }

            .verdict h2 {
                font-family: var(--font-display);
                font-weight: 800;
                margin: 0 0 8px;
                font-size: 2rem;
                letter-spacing: -.01em;
            }

            .verdict p {
                margin: 0;
                font-size: .95rem;
                line-height: 1.5;
                opacity: .92;
            }

            .verdict.ok {
                background: rgba(46,184,122,0.16);
                border-color: rgba(46,184,122,0.45);
                color: #9df3c8;
            }

                .verdict.ok h2 {
                    color: #6ceaa8;
                }

            .verdict.used {
                background: rgba(232,160,32,0.16);
                border-color: rgba(232,160,32,0.45);
                color: #f3d9a0;
            }

                .verdict.used h2 {
                    color: var(--accent-gold);
                }

            .verdict.bad {
                background: rgba(224,85,85,0.16);
                border-color: rgba(224,85,85,0.45);
                color: #f8b4b4;
            }

                .verdict.bad h2 {
                    color: #ff7d7d;
                }

            .verdict dl {
                display: grid;
                grid-template-columns: repeat(3,1fr);
                gap: 12px;
                margin: 20px 0 0;
                padding-top: 18px;
                border-top: 1px solid rgba(255,255,255,.18);
                text-align: left;
            }

            .verdict dt {
                font-size: .62rem;
                letter-spacing: .12em;
                text-transform: uppercase;
                opacity: .7;
            }

            .verdict dd {
                margin: 3px 0 0;
                font-weight: 700;
                font-size: .95rem;
                color: var(--white);
            }

        .scan-box {
            border: 1px solid rgba(255,255,255,0.07);
            border-radius: var(--radius-md);
            padding: 22px;
            background: var(--navy-800);
            box-shadow: var(--shadow-card);
        }

            .scan-box h3 {
                font-family: var(--font-display);
                font-weight: 700;
                margin: 0 0 14px;
                font-size: 1rem;
                color: var(--white);
            }

        #scanVideo {
            width: 100%;
            border-radius: var(--radius-sm);
            background: var(--navy-950);
            display: none;
            margin-bottom: 12px;
        }

        .scan-note {
            font-size: .84rem;
            color: var(--grey-400);
            line-height: 1.55;
            margin: 12px 0 0;
        }

        .manual {
            margin-top: 22px;
            padding-top: 20px;
            border-top: 1px solid rgba(255,255,255,0.06);
        }

            .manual label {
                display: block;
                font-size: .7rem;
                letter-spacing: .11em;
                text-transform: uppercase;
                color: var(--grey-400);
                font-weight: 700;
                margin-bottom: 7px;
            }

            .manual input[type=text] {
                width: 100%;
                min-height: 50px;
                padding: 10px 14px;
                background: var(--navy-900);
                border: 1px solid rgba(255,255,255,0.12);
                border-radius: var(--radius-sm);
                color: var(--white);
                font-size: 1.05rem;
                font-family: ui-monospace, Menlo, Consolas, monospace;
                letter-spacing: .06em;
                text-transform: uppercase;
                outline: none;
            }

                .manual input[type=text]:focus {
                    border-color: var(--teal-400);
                    box-shadow: 0 0 0 3px rgba(232,160,32,0.12);
                }

                .manual input[type=text]::placeholder {
                    color: var(--grey-600);
                    text-transform: none;
                    letter-spacing: normal;
                }

        .btn-check {
            width: 100%;
            min-height: 52px;
            margin-top: 14px;
            border: 0;
            border-radius: var(--radius-sm);
            background: var(--accent-gold);
            color: var(--navy-950);
            font-family: var(--font-body);
            font-weight: 700;
            font-size: 1rem;
            cursor: pointer;
            transition: filter .18s ease;
        }

            .btn-check:hover {
                filter: brightness(1.08);
            }

        .btn-scan {
            width: 100%;
            min-height: 48px;
            border: 1px solid rgba(232,160,32,0.4);
            border-radius: var(--radius-sm);
            background: transparent;
            color: var(--teal-200);
            font-family: var(--font-body);
            font-weight: 600;
            font-size: .95rem;
            cursor: pointer;
            transition: all .18s ease;
        }

            .btn-scan:hover:enabled {
                background: rgba(232,160,32,0.08);
                border-color: var(--teal-300);
            }

            .btn-scan:disabled {
                border-color: rgba(255,255,255,0.1);
                color: var(--grey-600);
                cursor: default;
            }
    </style>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="MainContent" runat="server">



    <div class="check-wrap">

        <div class="page-header" style="text-align: center;">
            <div class="page-header-title">Check a <span>Pass</span></div>
            <div class="page-header-sub">Scan the QR code, or type the reference. Either way gives the same answer.</div>
        </div>


        <%-- CssClass is set from the code-behind to verdict ok / used / bad. --%>
        <asp:Panel ID="pnlVerdict" runat="server" Visible="false" CssClass="verdict">
            <h2><asp:Literal ID="litVerdict" runat="server"></asp:Literal></h2>
            <p><asp:Literal ID="litExplain" runat="server"></asp:Literal></p>

            <asp:Panel ID="pnlDetail" runat="server" Visible="false">
                <dl>
                    <div><dt>Passenger</dt><dd><asp:Literal ID="litPassenger" runat="server"></asp:Literal></dd></div>
                    <div><dt>Seat</dt><dd><asp:Literal ID="litSeat" runat="server"></asp:Literal></dd></div>
                    <div><dt>Trip</dt><dd><asp:Literal ID="litTrip" runat="server"></asp:Literal></dd></div>
                </dl>
            </asp:Panel>
        </asp:Panel>

        <div class="scan-box">
            <h3>Scan the passenger's pass</h3>
            <video id="scanVideo" playsinline muted></video>
            <button type="button" id="btnScan" class="btn-scan">Use the camera</button>
            <p class="scan-note" id="scanNote">
                Or ask the passenger to read out the reference and type it below. Either way
                gives the same answer.
            </p>

            <div class="manual">
                <asp:Label runat="server" AssociatedControlID="txtReference" Text="Ticket reference"></asp:Label>
                <asp:TextBox ID="txtReference" runat="server" placeholder="FBD-260828-0417"></asp:TextBox>
                <asp:Button ID="btnCheck" runat="server" CssClass="btn-check" Text="Check pass" OnClick="btnCheck_Click" />
            </div>
        </div>

    </div>

    <script type="text/javascript">
        // ------------------------------------------------------------------
        // Camera scanning with the browser's built-in BarcodeDetector - no library,
        // nothing to download. Chrome and Edge have it; Firefox and Safari do not, and
        // there the button simply says so and the reference is typed instead.
        //
        // The passenger's own phone camera also opens the QR directly, because the code
        // holds a normal URL to this page. This scanner is the convenience, not the
        // mechanism.
        // ------------------------------------------------------------------
        (function () {
            var button = document.getElementById('btnScan');
            var video = document.getElementById('scanVideo');
            var note = document.getElementById('scanNote');
            var field = document.getElementById('<%= txtReference.ClientID %>');
            var submit = document.getElementById('<%= btnCheck.ClientID %>');
            if (!button || !video || !field) return;

            if (!('BarcodeDetector' in window) || !navigator.mediaDevices) {
                button.disabled = true;
                button.textContent = 'Camera scanning is not supported in this browser';
                return;
            }

            var stream = null, detector = null, stopped = false;

            function stop() {
                stopped = true;
                if (stream) { stream.getTracks().forEach(function (t) { t.stop(); }); stream = null; }
                video.style.display = 'none';
            }

            function readReference(raw) {
                // The code holds a URL; pull ?ref= out of it. A plain reference typed or
                // pasted in also works.
                var match = /[?&]ref=([^&]+)/i.exec(raw);
                return match ? decodeURIComponent(match[1]) : raw.trim();
            }

            function tick() {
                if (stopped) return;
                detector.detect(video).then(function (codes) {
                    if (codes && codes.length) {
                        field.value = readReference(codes[0].rawValue);
                        stop();
                        note.textContent = 'Pass scanned - checking…';
                        submit.click();
                        return;
                    }
                    requestAnimationFrame(tick);
                }).catch(function () { requestAnimationFrame(tick); });
            }

            button.addEventListener('click', function () {
                detector = new window.BarcodeDetector({ formats: ['qr_code'] });
                navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' } })
                    .then(function (s) {
                        stream = s; stopped = false;
                        video.srcObject = s; video.style.display = 'block';
                        return video.play();
                    })
                    .then(function () { note.textContent = 'Point the camera at the pass.'; tick(); })
                    .catch(function () {
                        note.textContent = 'The camera could not be opened. Type the reference below instead.';
                    });
            });
        })();
    </script>

</asp:Content>
