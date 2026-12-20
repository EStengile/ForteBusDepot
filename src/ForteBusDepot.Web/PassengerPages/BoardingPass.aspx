<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/Passengers.Master" AutoEventWireup="true" CodeBehind="BoardingPass.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.BoardingPass" %>
<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Boarding Pass
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <style>
        /* Addendum A section A3 - the pass is styled as a travel card, not a receipt,
           and sized to be held up to a conductor's phone without pinch-zoom (A4). */
        .pass-wrap { max-width: 460px; margin: 0 auto; padding: 20px 16px 48px; }

        .pass {
            background: #0B1628; color: #E8EDF5; border-radius: 16px; overflow: hidden;
            box-shadow: 0 18px 40px -14px rgba(11,22,40,.55);
        }
        .pass-top { padding: 20px 22px 16px; }
        .pass-brand {
            font-size: .68rem; letter-spacing: .18em; text-transform: uppercase; color: #E8A020;
            margin-bottom: 14px;
        }
        .pass-route { font-size: 1.45rem; font-weight: 700; line-height: 1.2; margin-bottom: 4px; }
        .pass-when { font-size: .9rem; color: #AEBBCE; }

        .pass-grid {
            display: grid; grid-template-columns: repeat(3, 1fr); gap: 14px;
            padding: 16px 22px 20px; border-top: 1px solid #23324B;
        }
        .pass-grid dt {
            font-size: .62rem; letter-spacing: .12em; text-transform: uppercase;
            color: #7C8CA5; margin-bottom: 3px;
        }
        .pass-grid dd { margin: 0; font-size: 1rem; font-weight: 600; }

        /* The notch and dashes read as a tear-off stub. */
        .pass-tear {
            position: relative; height: 26px; background: #0B1628;
            border-top: 2px dashed #23324B;
        }
        .pass-tear::before, .pass-tear::after {
            content: ""; position: absolute; top: -13px; width: 26px; height: 26px;
            border-radius: 50%; background: var(--page-bg, #F4F6F9);
        }
        .pass-tear::before { left: -13px; }
        .pass-tear::after  { right: -13px; }

        .pass-code { background: #FFFFFF; color: #0B1628; padding: 22px; text-align: center; }
        .pass-code img { width: 208px; height: 208px; image-rendering: pixelated; }
        .pass-ref {
            font-family: ui-monospace, Menlo, Consolas, monospace;
            font-size: 1.15rem; letter-spacing: .06em; font-weight: 600; margin-top: 12px;
        }
        .pass-code p { margin: 8px 0 0; font-size: .8rem; color: #626E85; line-height: 1.5; }

        .pass-pending { background: #F7E9CF; color: #6B4A0F; padding: 22px; text-align: center; }
        .pass-pending strong { display: block; font-size: 1.05rem; margin-bottom: 6px; }
        .pass-pending p { margin: 0; font-size: .86rem; line-height: 1.55; }

        .pass-paynow {
            display: inline-block; margin-top: 12px; padding: 10px 18px; border-radius: 8px;
            background: #0B1628; color: #FFFFFF; font-weight: 700; font-size: .9rem; text-decoration: none;
        }
        .pass-paynow:hover { filter: brightness(1.15); }
        .pass-paid { background: #DFEFE6; color: #1F5A3C; padding: 12px 14px; border-radius: 10px;
                     font-size: .88rem; line-height: 1.5; margin-bottom: 14px; }

        .pass-boarded { background: #DFEFE6; color: #1F5A3C; padding: 16px 22px; font-size: .88rem; }

        .pass-msg {
            padding: 22px; border: 1px dashed #D7DFEA; border-radius: 12px;
            color: #626E85; font-size: .93rem; line-height: 1.55; text-align: center;
        }
        .pass-back {
            display: block; margin-top: 18px; text-align: center; font-size: .9rem;
            color: #2E5F9E; text-decoration: none; font-weight: 600;
        }
        .pass-back:hover { text-decoration: underline; }
        .pass-back:focus-visible { outline: 2px solid #E8A020; outline-offset: 3px; border-radius: 4px; }
    </style>

    <div class="pass-wrap">

        <asp:Panel ID="pnlMissing" runat="server" Visible="false">
            <div class="pass-msg"><asp:Literal ID="litMissing" runat="server"></asp:Literal></div>
        </asp:Panel>

        <asp:Panel ID="pnlPass" runat="server" Visible="false">

            <asp:Panel ID="pnlPaidNote" runat="server" CssClass="pass-paid" Visible="false" role="status">
                <asp:Literal ID="litPaidNote" runat="server"></asp:Literal>
            </asp:Panel>

            <div class="pass">

                <div class="pass-top">
                    <div class="pass-brand">Forte Bus Depot &middot; Boarding pass</div>
                    <div class="pass-route"><asp:Literal ID="litRoute" runat="server"></asp:Literal></div>
                    <div class="pass-when"><asp:Literal ID="litWhen" runat="server"></asp:Literal></div>
                </div>

                <dl class="pass-grid">
                    <div><dt>Passenger</dt><dd><asp:Literal ID="litPassenger" runat="server"></asp:Literal></dd></div>
                    <div><dt>Seat</dt><dd><asp:Literal ID="litSeat" runat="server"></asp:Literal></dd></div>
                    <div><dt>Bus</dt><dd><asp:Literal ID="litBus" runat="server"></asp:Literal></dd></div>
                </dl>

                <div class="pass-tear"></div>

                <asp:Panel ID="pnlQr" runat="server" CssClass="pass-code" Visible="false">
                    <asp:Image ID="imgQr" runat="server" AlternateText="Boarding pass QR code" />
                    <div class="pass-ref"><asp:Literal ID="litReference" runat="server"></asp:Literal></div>
                    <p>Show this to the driver when you board. It works once.</p>
                </asp:Panel>

                <asp:Panel ID="pnlPending" runat="server" CssClass="pass-pending" Visible="false">
                    <strong>Payment pending</strong>
                    <p>
                        <asp:Literal ID="litPendingText" runat="server"></asp:Literal>
                        Reference <asp:Literal ID="litPendingRef" runat="server"></asp:Literal>.
                    </p>
                    <asp:HyperLink ID="hlPayNow" runat="server" CssClass="pass-paynow"></asp:HyperLink>
                </asp:Panel>

                <asp:Panel ID="pnlBoarded" runat="server" CssClass="pass-boarded" Visible="false">
                    <asp:Literal ID="litBoarded" runat="server"></asp:Literal>
                </asp:Panel>

            </div>

        </asp:Panel>

        <a class="pass-back" href="<%= ResolveUrl("~/PassengerPages/Home.aspx") %>">Back to home</a>

    </div>

</asp:Content>
