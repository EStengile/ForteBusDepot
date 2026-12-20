<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/Admin.Master" AutoEventWireup="true" CodeBehind="SellTicket.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.SellTicket" %>

<%-- ============================================================
     UC - Sell Ticket (counter).

     A walk-up at the depot paying at the counter. Spec 1.2 merged
     Ticketing Staff into System Administrator, so counter selling is
     an administrator function. The page therefore uses Admin.Master
     and the same layout classes as the other administrator screens
     (admin-page-head, admin-panel, admin-input, table-card).

     The passenger is identified by email address, the same key the
     online booking and My Tickets use, so a ticket sold here appears
     in the passenger's own account if they have one. The separate
     Passenger Records screen was removed: passenger records are
     created here, at the point of sale, or through registration.
     ============================================================ --%>

<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Sell Ticket
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .sell-page .sell-grid {
            display: grid;
            grid-template-columns: minmax(0, 1.15fr) minmax(0, 1fr);
            gap: 24px;
            align-items: start;
        }
        @media (max-width: 1000px) { .sell-page .sell-grid { grid-template-columns: 1fr; } }

        .sell-page .panel-sub {
            font-size: .85rem;
            color: var(--grey-200);
            margin: -6px 0 18px;
            line-height: 1.5;
        }
        .sell-page .field { margin-bottom: 16px; }
        .sell-page .field label {
            display: block;
            font-family: var(--font-body);
            font-size: 11px;
            text-transform: uppercase;
            letter-spacing: .7px;
            color: var(--muted);
            margin-bottom: 6px;
        }
        .sell-page .field .req { color: var(--danger); }
        .sell-page .field-hint {
            margin: 6px 0 0;
            font-size: .76rem;
            line-height: 1.45;
            color: var(--muted);
        }
        .sell-page .field-pair {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 14px 18px;
        }
        @media (max-width: 600px) { .sell-page .field-pair { grid-template-columns: 1fr; } }

        .sell-page .seats-left { font-size: .8rem; color: var(--grey-200); margin-top: 6px; }
        .sell-page .seats-left strong { color: var(--accent); }
        .sell-page .seats-left.is-full strong { color: var(--danger); }

        /* Fare - read from SystemSettings, never typed (spec Part 4.1) */
        .sell-page .fare-box {
            display: flex;
            align-items: baseline;
            justify-content: space-between;
            gap: 12px;
            padding: 14px 16px;
            background: rgba(232, 160, 32, .08);
            border: 1px solid rgba(232, 160, 32, .35);
            border-radius: 10px;
            margin-bottom: 16px;
        }
        .sell-page .fare-label {
            font-size: 11px;
            font-weight: 700;
            letter-spacing: .08em;
            text-transform: uppercase;
            color: var(--accent);
        }
        .sell-page .fare-value { font-size: 1.5rem; font-weight: 700; color: var(--white); }

        .sell-page .admin-form-actions { justify-content: flex-start; margin-top: .5rem; }

        /* Receipt shown after a sale */
        .sell-page .receipt {
            border: 1px solid rgba(232, 160, 32, .55);
            border-radius: var(--radius-3xl);
            background: linear-gradient(145deg, var(--navy-800) 0%, var(--navy-700) 100%);
            box-shadow: var(--shadow-card);
            padding: 1.4rem 1.6rem;
            margin-bottom: 24px;
        }
        .sell-page .receipt h3 {
            margin: 0 0 10px;
            font-size: 11px;
            letter-spacing: .1em;
            text-transform: uppercase;
            color: var(--accent);
        }
        .sell-page .receipt-ref {
            font-family: ui-monospace, Consolas, monospace;
            font-size: 1.7rem;
            font-weight: 700;
            letter-spacing: .04em;
            color: var(--white);
            margin-bottom: 4px;
        }
        .sell-page .receipt-hint { font-size: .84rem; color: var(--grey-200); line-height: 1.55; margin: 0 0 14px; }
        .sell-page .receipt-lines,
        .sell-page .booking-lines {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(140px, 1fr));
            gap: 12px 16px;
            margin: 0;
        }
        .sell-page .receipt-lines { border-top: 1px solid rgba(255, 255, 255, .1); padding-top: 14px; }
        .sell-page .receipt-lines dt,
        .sell-page .booking-lines dt {
            font-size: 10px;
            letter-spacing: .1em;
            text-transform: uppercase;
            color: var(--muted);
        }
        .sell-page .receipt-lines dd,
        .sell-page .booking-lines dd { margin: 3px 0 0; font-weight: 600; color: var(--grey-100); }

        /* Take payment for an online booking */
        .sell-page .pay-booking { margin-bottom: 24px; }
        .sell-page .lookup-row { display: flex; gap: 12px; align-items: flex-end; flex-wrap: wrap; }
        .sell-page .lookup-row .field { flex: 1 1 240px; margin-bottom: 0; }
        .sell-page .booking-card {
            margin-top: 16px;
            padding: 14px 16px;
            border-radius: 10px;
            border: 1px solid rgba(255, 255, 255, .12);
            background: rgba(11, 22, 40, .35);
        }
        .sell-page .booking-lines { margin-bottom: 12px; }
        .sell-page .booking-state { margin: 0 0 12px; font-size: .9rem; font-weight: 600; }
        .sell-page .booking-state.ok  { color: #6ee7a0; }
        .sell-page .booking-state.due { color: var(--warn); }
        .sell-page .booking-state.bad { color: var(--danger); }

        .sell-page .admin-msg { margin: 0 0 18px; }
        .sell-page .admin-msg--error {
            background: rgba(231, 76, 60, .1);
            border: 1px solid rgba(231, 76, 60, .4);
            color: #ff9b9b;
        }

        .sell-page .table-card .admin-table { min-width: 420px; }
    </style>
</asp:Content>

<asp:Content ID="Content4" ContentPlaceHolderID="MainContent" runat="server">

    <div class="dashboard-container dashboard-home sell-page">

        <div class="admin-page-head">
            <div class="admin-page-title-row">
                <div class="admin-page-icon" aria-hidden="true">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                        <path d="M3 9a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2 2 2 0 0 0 0 6 2 2 0 0 1-2 2H5a2 2 0 0 1-2-2 2 2 0 0 0 0-6z"/>
                        <line x1="13" y1="7" x2="13" y2="17"/>
                    </svg>
                </div>
                <div class="admin-page-title-text">
                    <h1>Sell ticket</h1>
                </div>
            </div>
            <span class="admin-page-divider" aria-hidden="true"></span>
        </div>

        <%-- Shown after a successful sale. The reference is the same one the
             driver's Check a Pass screen accepts. --%>
        <asp:Panel ID="pnlReceipt" runat="server" CssClass="receipt" Visible="false">
            <h3>Ticket issued</h3>
            <div class="receipt-ref"><asp:Literal ID="litReference" runat="server"></asp:Literal></div>
            <p class="receipt-hint">
                Give this reference to the passenger. The driver checks it at the door, either
                by scanning the pass or by typing this code.
            </p>
            <dl class="receipt-lines">
                <div><dt>Passenger</dt><dd><asp:Literal ID="litRcptPassenger" runat="server"></asp:Literal></dd></div>
                <div><dt>Trip</dt><dd><asp:Literal ID="litRcptTrip" runat="server"></asp:Literal></dd></div>
                <div><dt>Seat</dt><dd><asp:Literal ID="litRcptSeat" runat="server"></asp:Literal></dd></div>
                <div><dt>Paid</dt><dd><asp:Literal ID="litRcptPaid" runat="server"></asp:Literal></dd></div>
            </dl>
        </asp:Panel>

        <asp:Label ID="lblMessage" runat="server" Visible="false"></asp:Label>

        <!-- ============ TAKE PAYMENT FOR AN ONLINE BOOKING ============ -->
        <div class="pay-booking">
            <div class="dash-section-head">
                <h2>Take payment for an online booking</h2>
            </div>

            <div class="admin-panel">
                <p class="panel-sub" style="margin-top:0;">
                    For a passenger who booked online and chose to pay cash at the depot. Type the
                    reference from their phone; once the cash is received, their QR code appears on
                    their boarding pass straight away.
                </p>

                <asp:Panel ID="pnlLookup" runat="server" CssClass="lookup-row" DefaultButton="btnFindBooking">
                    <div class="field">
                        <label for="<%=txtPayReference.ClientID%>">Ticket reference</label>
                        <asp:TextBox ID="txtPayReference" runat="server" CssClass="admin-input" MaxLength="20"
                            placeholder="FBD-261017-0042" autocomplete="off" />
                    </div>
                    <asp:Button ID="btnFindBooking" runat="server" Text="Find booking"
                        CssClass="btn btn-ghost" OnClick="btnFindBooking_Click" CausesValidation="false" />
                </asp:Panel>

                <asp:Panel ID="pnlBooking" runat="server" CssClass="booking-card" Visible="false">
                    <dl class="booking-lines">
                        <div><dt>Passenger</dt><dd><asp:Literal ID="litBkPassenger" runat="server"></asp:Literal></dd></div>
                        <div><dt>Trip</dt><dd><asp:Literal ID="litBkTrip" runat="server"></asp:Literal></dd></div>
                        <div><dt>Seat</dt><dd><asp:Literal ID="litBkSeat" runat="server"></asp:Literal></dd></div>
                        <div><dt>Fare</dt><dd><asp:Literal ID="litBkFare" runat="server"></asp:Literal></dd></div>
                    </dl>
                    <p class="booking-state" id="bookingState" runat="server">
                        <asp:Literal ID="litBkState" runat="server"></asp:Literal>
                    </p>
                    <asp:Button ID="btnTakeCash" runat="server" CssClass="btn btn-primary"
                        Text="Cash received" OnClick="btnTakeCash_Click" CausesValidation="false"
                        OnClientClick="return confirm('Confirm that the cash has been received.');" />
                </asp:Panel>
            </div>
        </div>

        <div class="sell-grid">

            <!-- ============ THE SALE ============ -->
            <div class="admin-form-wrap">
                <div class="dash-section-head">
                    <h2>Issue a ticket</h2>
                </div>

                <div class="admin-panel">
                    <p class="panel-sub" style="margin-top:0;">
                        For a passenger buying at the depot counter. The fare and the seat come from
                        the system; only the passenger's details are typed.
                    </p>

                    <div class="field">
                        <label for="<%=ddlSchedule.ClientID%>">Trip <span class="req">*</span></label>
                        <asp:DropDownList ID="ddlSchedule" runat="server" CssClass="admin-input"
                            AutoPostBack="true" OnSelectedIndexChanged="ddlSchedule_SelectedIndexChanged">
                        </asp:DropDownList>
                        <div class="seats-left" id="seatsLeft" runat="server">
                            <asp:Literal ID="litSeatsLeft" runat="server"></asp:Literal>
                        </div>
                    </div>

                    <div class="field">
                        <label for="<%=ddlSeat.ClientID%>">Seat <span class="req">*</span></label>
                        <asp:DropDownList ID="ddlSeat" runat="server" CssClass="admin-input"></asp:DropDownList>
                        <p class="field-hint">Only free seats are listed, and the next free one is already selected.</p>
                    </div>

                    <div class="fare-box">
                        <span class="fare-label">Fare</span>
                        <span class="fare-value"><asp:Literal ID="litFare" runat="server" Text="R 0.00"></asp:Literal></span>
                    </div>

                    <div class="field-pair">
                        <div class="field">
                            <label for="<%=txtFullName.ClientID%>">Passenger name <span class="req">*</span></label>
                            <asp:TextBox ID="txtFullName" runat="server" CssClass="admin-input" MaxLength="100"
                                placeholder="e.g. Thabo Mokoena" />
                        </div>
                        <div class="field">
                            <label for="<%=txtEmail.ClientID%>">Email <span class="req">*</span></label>
                            <asp:TextBox ID="txtEmail" runat="server" CssClass="admin-input" MaxLength="100"
                                TextMode="Email" placeholder="name@example.com" />
                        </div>
                    </div>

                    <div class="field">
                        <label for="<%=txtPhone.ClientID%>">Phone</label>
                        <asp:TextBox ID="txtPhone" runat="server" CssClass="admin-input" MaxLength="20"
                            placeholder="Optional" />
                        <p class="field-hint">
                            The email identifies the passenger. A passenger who already has an account or
                            has bought before keeps one record, and the ticket appears under My Tickets
                            when they sign in.
                        </p>
                    </div>

                    <div class="field">
                        <label for="<%=ddlPayment.ClientID%>">Payment</label>
                        <asp:DropDownList ID="ddlPayment" runat="server" CssClass="admin-input">
                            <asp:ListItem Text="Cash at the counter" Value="Cash" Selected="True" />
                            <asp:ListItem Text="Card (simulated)" Value="Card" />
                        </asp:DropDownList>
                        <p class="field-hint">Card payment is simulated for the prototype; no money is transferred.</p>
                    </div>

                    <p class="admin-form-actions">
                        <asp:Button ID="btnSell" runat="server" Text="Issue ticket"
                            CssClass="btn btn-create-user" OnClick="btnSell_Click" />
                    </p>
                </div>
            </div>

            <!-- ============ WHO IS ON THIS TRIP ============ -->
            <div class="dash-section dash-section--table">
                <div class="dash-section-head">
                    <h2>Seats taken on this trip</h2>
                </div>

                <div class="table-card">
                    <asp:GridView ID="gvSeats" runat="server"
                        AutoGenerateColumns="False"
                        GridLines="None"
                        CssClass="admin-table"
                        ShowHeaderWhenEmpty="true"
                        EmptyDataText="Nobody has booked this trip yet.">
                        <Columns>
                            <asp:BoundField DataField="SeatNumber" HeaderText="Seat" />
                            <asp:BoundField DataField="PassengerName" HeaderText="Passenger" />
                            <asp:BoundField DataField="TicketReference" HeaderText="Reference" />
                            <asp:BoundField DataField="Origin" HeaderText="Sold" />
                        </Columns>
                    </asp:GridView>
                </div>
            </div>

        </div>

    </div>

</asp:Content>
