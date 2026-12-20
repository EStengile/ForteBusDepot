<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/BusDriver.Master" AutoEventWireup="true" CodeBehind="LogFuel.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.LogFuel" %>
<%@ Import Namespace="ForteBusDepot.Web" %>

<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Log Fuel
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="TopBarTitle" runat="server">
    Log Fuel
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="TopBarBreadcrumb" runat="server">
    Fuel
</asp:Content>

<asp:Content ID="Content5" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .fuel-layout {
            display: grid;
            grid-template-columns: 1.4fr 1fr;
            gap: 18px;
            align-items: start;
        }

        .fuel-facts {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 10px;
            margin-bottom: 18px;
        }
        .fuel-fact {
            padding: 10px 12px;
            border-radius: var(--radius-sm, 8px);
            background: rgba(255,255,255,0.04);
            border: 1px solid rgba(255,255,255,0.06);
        }
        .fuel-fact-label {
            font-size: .68rem;
            letter-spacing: .1em;
            text-transform: uppercase;
            color: var(--grey-300, #94a3b8);
        }
        .fuel-fact-value { margin-top: 4px; font-weight: 700; color: var(--white, #fff); }

        .price-preview { margin-top: 6px; font-size: .82rem; color: var(--teal-300, #e8a020); min-height: 1.2em; }

        .form-actions {
            display: flex;
            align-items: center;
            gap: 16px;
            flex-wrap: wrap;
            margin-top: 22px;
            padding-top: 20px;
            border-top: 1px solid rgba(255,255,255,0.06);
        }
        .form-message { font-size: .85rem; font-weight: 600; line-height: 1.5; }

        /* Status pills rendered by FuelVerification; DriverTheme.css has no .pill. */
        .pill { display: inline-block; padding: 3px 10px; border-radius: 999px; font-size: .72rem; font-weight: 700; white-space: nowrap; }
        .pill-ok { background: rgba(46,184,122,.16); color: #6ee7a0; border: 1px solid rgba(110,231,160,.35); }
        .pill-warn { background: rgba(232,184,75,.14); color: #e8b84b; border: 1px solid rgba(232,184,75,.35); }
        .pill-crit { background: rgba(248,113,113,.14); color: #f87171; border: 1px solid rgba(248,113,113,.35); }
        .pill-muted { background: rgba(148,163,184,.12); color: var(--grey-300, #94a3b8); border: 1px solid rgba(148,163,184,.3); }
        .muted-cell { color: var(--grey-300, #94a3b8); }
        .outcome-note { display: block; margin-top: 4px; font-size: .78rem; color: var(--grey-300, #94a3b8); max-width: 340px; white-space: normal; }

        .guide-list { list-style: none; margin: 0; padding: 0; }
        .guide-list li {
            display: flex;
            gap: 11px;
            padding: 11px 0;
            border-bottom: 1px solid rgba(255,255,255,0.05);
            font-size: 0.83rem;
            color: var(--grey-200);
            line-height: 1.5;
        }
        .guide-list li:last-child { border-bottom: none; }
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

        .history-card { margin-top: 18px; }

        @media (max-width: 1000px) {
            .fuel-layout { grid-template-columns: 1fr; }
        }
        @media (max-width: 520px) {
            .fuel-facts { grid-template-columns: 1fr; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page-header">
        <div class="page-header-title">Log <span>Fuel</span></div>
        <div class="page-header-sub">
            Capture the fill from the fuel slip. The system checks it straight away and the depot sees it immediately.
        </div>
    </div>

    <div class="fuel-layout">

        <div class="card">
            <div class="card-title">Fuel Fill</div>
            <div class="card-subtitle">The bus is taken from your trip. Date and driver are filled in for you.</div>

            <div class="form-group">
                <asp:Label runat="server" CssClass="form-label" AssociatedControlID="ddlTrip" Text="Trip &mdash; required"></asp:Label>
                <asp:DropDownList ID="ddlTrip" runat="server" CssClass="form-control"
                    AutoPostBack="true" OnSelectedIndexChanged="ddlTrip_SelectedIndexChanged">
                </asp:DropDownList>
            </div>

            <div class="fuel-facts">
                <div class="fuel-fact">
                    <div class="fuel-fact-label">Bus</div>
                    <div class="fuel-fact-value"><asp:Literal ID="litBus" runat="server" Text="&mdash;" /></div>
                </div>
                <div class="fuel-fact">
                    <div class="fuel-fact-label">Last odometer reading</div>
                    <div class="fuel-fact-value"><asp:Literal ID="litLastOdometer" runat="server" Text="&mdash;" /></div>
                </div>
            </div>

            <div class="grid-2">
                <div class="form-group">
                    <asp:Label runat="server" CssClass="form-label" AssociatedControlID="txtLitres" Text="Litres filled &mdash; required"></asp:Label>
                    <asp:TextBox ID="txtLitres" runat="server" CssClass="form-control"
                        TextMode="Number" step="0.01" min="0" placeholder="e.g. 180"></asp:TextBox>
                </div>
                <div class="form-group">
                    <asp:Label runat="server" CssClass="form-label" AssociatedControlID="txtCost" Text="Total cost (R) &mdash; required"></asp:Label>
                    <asp:TextBox ID="txtCost" runat="server" CssClass="form-control"
                        TextMode="Number" step="0.01" min="0" placeholder="e.g. 4150.00"></asp:TextBox>
                    <div class="price-preview" id="pricePreview"></div>
                </div>
            </div>

            <div class="grid-2">
                <div class="form-group">
                    <asp:Label runat="server" CssClass="form-label" AssociatedControlID="txtOdometer" Text="Odometer (km) &mdash; required"></asp:Label>
                    <asp:TextBox ID="txtOdometer" runat="server" CssClass="form-control"
                        TextMode="Number" step="1" min="0" placeholder="Reading on the dashboard"></asp:TextBox>
                </div>
                <div class="form-group">
                    <asp:Label runat="server" CssClass="form-label" AssociatedControlID="txtReceipt" Text="Receipt number"></asp:Label>
                    <asp:TextBox ID="txtReceipt" runat="server" CssClass="form-control"
                        MaxLength="30" placeholder="From the fuel slip (optional)"></asp:TextBox>
                </div>
            </div>

            <div class="form-actions">
                <asp:Button ID="btnSave" runat="server"
                    Text="Submit Fuel Fill"
                    CssClass="btn btn-primary"
                    OnClick="btnSave_Click" />

                <asp:Label ID="lblMessage" runat="server" CssClass="form-message"></asp:Label>
            </div>
        </div>

        <div class="card">
            <div class="card-title">What the system checks</div>
            <div class="card-subtitle">So a mistake is caught now, not at month end.</div>

            <ul class="guide-list">
                <li><span class="guide-num">1</span><span>The odometer must be higher than the last reading for this bus, and the distance since the last fill must be believable.</span></li>
                <li><span class="guide-num">2</span><span>Kilometres per litre since the last fill must be in the normal range for a bus.</span></li>
                <li><span class="guide-num">3</span><span>The price per litre is compared with what the fleet has been paying recently.</span></li>
                <li><span class="guide-num">4</span><span>A second fill on the same day, or a receipt number already used, is picked up.</span></li>
                <li><span class="guide-num">5</span><span>If everything checks out the fill is <strong>Verified</strong>. If not it is <strong>Flagged</strong> and the depot reviews it. You will see the outcome below.</span></li>
            </ul>
        </div>

    </div>

    <div class="card history-card">
        <div class="card-title">My Fuel Fills</div>
        <div class="card-subtitle">
            Your 20 most recent fills &mdash; <asp:Literal ID="litFuelCount" runat="server" Text="" />
        </div>

        <asp:GridView ID="gvMyFuel" runat="server"
            AutoGenerateColumns="False"
            GridLines="None"
            CssClass="data-table"
            ShowHeaderWhenEmpty="true"
            EmptyDataText="You have not logged any fuel yet.">
            <Columns>
                <asp:TemplateField HeaderText="Date">
                    <ItemTemplate><%# ForteBusDepot.Web.MaintenanceView.DateCell(Eval("FuelDate")) %></ItemTemplate>
                </asp:TemplateField>
                <asp:BoundField DataField="BusNumber" HeaderText="Bus" />
                <asp:BoundField DataField="LitresFilled" HeaderText="Litres" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="FuelCost" HeaderText="Cost" DataFormatString="R {0:N2}" />
                <asp:TemplateField HeaderText="Per litre">
                    <ItemTemplate><%# ForteBusDepot.Web.FuelVerification.PricePerLitre(Eval("FuelCost"), Eval("LitresFilled")) %></ItemTemplate>
                </asp:TemplateField>
                <asp:BoundField DataField="OdometerReading" HeaderText="Odometer" DataFormatString="{0:N0} km" />
                <asp:TemplateField HeaderText="Outcome">
                    <ItemTemplate><%# OutcomeCell(Eval("VerificationStatus"), Eval("VerificationNotes"), Eval("ReviewNote")) %></ItemTemplate>
                </asp:TemplateField>
            </Columns>
        </asp:GridView>
    </div>

    <script type="text/javascript">
        // Shows the price per litre as the driver types, so a slip misread by a
        // digit is noticed before it is submitted.
        (function () {
            var litres = document.getElementById('<%= txtLitres.ClientID %>');
            var cost = document.getElementById('<%= txtCost.ClientID %>');
            var out = document.getElementById('pricePreview');
            if (!litres || !cost || !out) return;

            function refresh() {
                var l = parseFloat((litres.value || '').replace(',', '.'));
                var c = parseFloat((cost.value || '').replace(',', '.'));
                out.textContent = (l > 0 && c > 0) ? 'R ' + (c / l).toFixed(2) + ' per litre' : '';
            }

            litres.addEventListener('input', refresh);
            cost.addEventListener('input', refresh);
            refresh();
        })();
    </script>

</asp:Content>
