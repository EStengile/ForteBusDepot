<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/Passengers.Master" AutoEventWireup="true" CodeBehind="BookTicket.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.BookTicket" %>
<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Book a Ticket
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <style>
        /* Addendum A sections A1, A3 and A4 - booking, phone first. */
        .book-wrap { max-width: 640px; margin: 0 auto; padding: 0 16px 48px; }
        .book-head { margin: 20px 0 6px; }
        .book-head h1 { font-size: 1.5rem; margin: 0 0 4px; }
        .book-head p { margin: 0; color: #626E85; font-size: .9rem; line-height: 1.5; }

        .book-field { margin: 18px 0; }
        .book-field label {
            display: block; font-size: .72rem; letter-spacing: .1em; text-transform: uppercase;
            color: #626E85; margin-bottom: 6px;
        }
        .book-field select {
            width: 100%; min-height: 46px; padding: 10px 12px; font-size: .95rem;
            border: 1px solid #D7DFEA; border-radius: 8px; background: #FFFFFF; color: #0B1628;
        }
        .book-field .hint { display: block; margin-top: 6px; font-size: .82rem; color: #626E85; line-height: 1.45; }
        .book-field .hint:empty { display: none; }

        .fare {
            display: flex; justify-content: space-between; align-items: center; gap: 16px;
            background: #0B1628; color: #E8EDF5; padding: 16px 18px; border-radius: 10px; margin: 20px 0;
        }
        .fare .label { font-size: .72rem; letter-spacing: .1em; text-transform: uppercase; color: #AEBBCE; }
        .fare .amount { font-size: 1.6rem; font-weight: 700; }

        .sim-note {
            border-left: 3px solid #E8A020; background: #F7E9CF; color: #6B4A0F;
            padding: 12px 14px; border-radius: 0 8px 8px 0; font-size: .85rem; line-height: 1.5;
            margin: 4px 0 18px;
        }

        .btn-book {
            width: 100%; min-height: 50px; border: 0; border-radius: 8px;
            background: #E8A020; color: #0B1628; font-weight: 700; font-size: 1rem; cursor: pointer;
        }
        .btn-book:disabled { background: #D7DFEA; color: #8794AB; cursor: not-allowed; }

        .book-msg { display: block; margin: 14px 0; padding: 12px 14px; border-radius: 8px; font-size: .9rem; }
        .book-msg.error { background: #F7E2E0; color: #8A2F29; }
        .book-msg.success { background: #DFEFE6; color: #1F5A3C; }
    </style>

    <div class="book-wrap">

        <div class="book-head">
            <h1>Book a ticket</h1>
            <p>Pick a trip. The seat, the fare and your ticket number are all worked out for you.</p>
        </div>

        <asp:Label ID="lblMessage" runat="server" Visible="false" CssClass="book-msg error"></asp:Label>

        <asp:Panel ID="pnlBooking" runat="server">

            <div class="book-field">
                <asp:Label runat="server" AssociatedControlID="ddlTrip" Text="Trip"></asp:Label>
                <asp:DropDownList ID="ddlTrip" runat="server" AutoPostBack="true"
                    OnSelectedIndexChanged="ddlTrip_SelectedIndexChanged"></asp:DropDownList>
                <asp:Label ID="lblTripHint" runat="server" CssClass="hint"></asp:Label>
            </div>

            <div class="book-field">
                <asp:Label runat="server" AssociatedControlID="ddlSeat" Text="Seat"></asp:Label>
                <asp:DropDownList ID="ddlSeat" runat="server"></asp:DropDownList>
                <asp:Label ID="lblSeatHint" runat="server" CssClass="hint"></asp:Label>
            </div>

            <div class="fare">
                <span class="label">Fare</span>
                <span class="amount"><asp:Literal ID="litFare" runat="server">R 0.00</asp:Literal></span>
            </div>

            <div class="book-field">
                <asp:Label runat="server" AssociatedControlID="ddlPayment" Text="How are you paying?"></asp:Label>
                <asp:DropDownList ID="ddlPayment" runat="server" AutoPostBack="true"
                    OnSelectedIndexChanged="ddlPayment_SelectedIndexChanged">
                    <asp:ListItem Text="Card - enter your card details on the next screen" Value="CARD"></asp:ListItem>
                    <asp:ListItem Text="Cash at the depot counter, before the trip" Value="CASH"></asp:ListItem>
                </asp:DropDownList>
            </div>

            <asp:Panel ID="pnlSimulated" runat="server" CssClass="sim-note">
                <strong>Simulated payment - no money is transferred.</strong>
                Your seat is held while you enter your card details on the next screen. The boarding
                pass and its QR code are issued only once the payment is approved. This prototype has
                no payment provider connected; a real provider would be integrated at that step.
            </asp:Panel>

            <asp:Panel ID="pnlCashNote" runat="server" CssClass="sim-note" Visible="false">
                <strong>Pay at the depot counter before your trip.</strong>
                Your seat is held, but your boarding pass has no QR code until you pay. Cash cannot be
                paid on the bus. Paying by card now is quicker - you board straight from your phone.
            </asp:Panel>

            <asp:Button ID="btnBook" runat="server" CssClass="btn-book"
                Text="Book and issue my pass" OnClick="btnBook_Click" />

        </asp:Panel>

    </div>

</asp:Content>
