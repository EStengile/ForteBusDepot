<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/Passengers.Master" AutoEventWireup="true" CodeBehind="MyTickets.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.MyTickets" %>
<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    My Tickets
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <style>
        /* Addendum A section A4 - cards, not a table. A GridView renders a <table>,
           which cannot be read on a 390px screen, and this is a phone-first page. */
        .tickets-wrap { max-width: 640px; margin: 0 auto; padding: 20px 16px 48px; }
        .tickets-head { margin-bottom: 18px; }
        .tickets-head h1 { font-size: 1.5rem; margin: 0 0 4px; }
        .tickets-head p { margin: 0; color: #626E85; font-size: .9rem; line-height: 1.5; }

        .ticket-card {
            display: block; text-decoration: none; color: inherit;
            border: 1px solid #D7DFEA; border-radius: 12px; background: #FFFFFF;
            padding: 16px 18px; margin-bottom: 12px;
            transition: border-color .15s ease, transform .15s ease;
        }
        .ticket-card:hover, .ticket-card:focus-visible { border-color: #2E5F9E; transform: translateY(-1px); }
        .ticket-card:focus-visible { outline: 2px solid #E8A020; outline-offset: 2px; }

        .ticket-top { display: flex; justify-content: space-between; gap: 12px; align-items: baseline; }
        .ticket-route { font-weight: 700; font-size: 1.05rem; color: #0B1628; }
        .ticket-ref {
            font-family: ui-monospace, Menlo, Consolas, monospace;
            font-size: .78rem; color: #626E85; white-space: nowrap;
        }
        .ticket-when { color: #626E85; font-size: .88rem; margin-top: 3px; }

        .ticket-chips { display: flex; flex-wrap: wrap; gap: 8px; margin-top: 12px; }
        .chip {
            font-size: .68rem; letter-spacing: .07em; text-transform: uppercase; font-weight: 600;
            padding: 4px 9px; border-radius: 999px;
        }
        .chip-seat    { background: #EAEFF6; color: #34405A; }
        .chip-paid    { background: #DFEFE6; color: #1F5A3C; }
        .chip-pending { background: #F7E9CF; color: #6B4A0F; }
        .chip-boarded { background: #E7E9EF; color: #626E85; }

        .tickets-empty {
            padding: 26px; border: 1px dashed #D7DFEA; border-radius: 12px;
            text-align: center; color: #626E85; font-size: .93rem; line-height: 1.6;
        }
        .tickets-empty a { color: #2E5F9E; font-weight: 600; }
    </style>

    <div class="tickets-wrap">

        <div class="tickets-head">
            <h1>My tickets</h1>
            <p>Tap a ticket to open its boarding pass.</p>
        </div>

        <asp:Repeater ID="rptTickets" runat="server">
            <ItemTemplate>
                <a class="ticket-card" href='<%# ResolveUrl("~/PassengerPages/BoardingPass.aspx?ref=") + Server.UrlEncode(Convert.ToString(Eval("TicketReference"))) %>'>

                    <div class="ticket-top">
                        <span class="ticket-route"><%#: Eval("Journey") %></span>
                        <span class="ticket-ref"><%#: Eval("TicketReference") %></span>
                    </div>

                    <div class="ticket-when"><%#: Eval("WhenText") %></div>

                    <div class="ticket-chips">
                        <span class="chip chip-seat">Seat <%#: Eval("SeatNumber") %></span>
                        <span class='chip <%# Convert.ToBoolean(Eval("IsPaid")) ? "chip-paid" : "chip-pending" %>'>
                            <%# Convert.ToBoolean(Eval("IsPaid")) ? "Paid" : "Payment pending" %>
                        </span>
                        <asp:PlaceHolder runat="server" Visible='<%# Convert.ToBoolean(Eval("IsBoarded")) %>'>
                            <span class="chip chip-boarded">Boarded</span>
                        </asp:PlaceHolder>
                    </div>

                </a>
            </ItemTemplate>
        </asp:Repeater>

        <asp:Panel ID="pnlEmpty" runat="server" Visible="false" CssClass="tickets-empty">
            <asp:Literal ID="litEmpty" runat="server"></asp:Literal>
        </asp:Panel>

    </div>

</asp:Content>
