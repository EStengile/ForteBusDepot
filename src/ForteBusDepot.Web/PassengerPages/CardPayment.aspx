<%@ Page Title="" Language="C#" MasterPageFile="~/MasterPages/Passengers.Master" AutoEventWireup="true" CodeBehind="CardPayment.aspx.cs" Inherits="ForteBusDepot.Web.MasterPages.CardPayment" %>
<asp:Content ID="Content1" ContentPlaceHolderID="PageTitle" runat="server">
    Card Payment
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <style>
        /* Simulated card payment gateway - same palette and phone-first layout as Book a Ticket. */
        .pay-wrap { max-width: 520px; margin: 0 auto; padding: 0 16px 48px; }
        .pay-head { margin: 20px 0 14px; }
        .pay-head h1 { font-size: 1.5rem; margin: 0 0 4px; }
        .pay-head p { margin: 0; color: #626E85; font-size: .9rem; line-height: 1.5; }

        .pay-steps { display: flex; gap: 6px; margin: 0 0 18px; padding: 0; list-style: none; font-size: .72rem;
                     letter-spacing: .08em; text-transform: uppercase; }
        .pay-steps li { flex: 1; padding: 8px 6px; text-align: center; border-radius: 6px; background: #EEF2F8; color: #8794AB; }
        .pay-steps li.done { background: #DFEFE6; color: #1F5A3C; }
        .pay-steps li.now { background: #0B1628; color: #E8EDF5; }

        .pay-summary { background: #0B1628; color: #E8EDF5; border-radius: 12px; padding: 16px 18px; margin-bottom: 18px; }
        .pay-summary .route { font-weight: 700; font-size: 1.05rem; margin-bottom: 2px; }
        .pay-summary .when { color: #AEBBCE; font-size: .86rem; }
        .pay-summary .row { display: flex; justify-content: space-between; align-items: baseline; gap: 12px;
                            margin-top: 12px; padding-top: 12px; border-top: 1px solid #23324B; }
        .pay-summary .label { font-size: .7rem; letter-spacing: .1em; text-transform: uppercase; color: #AEBBCE; }
        .pay-summary .amount { font-size: 1.6rem; font-weight: 700; }

        .pay-card { background: #FFFFFF; border: 1px solid #D7DFEA; border-radius: 12px; padding: 18px; }
        .pay-card-top { display: flex; justify-content: space-between; align-items: center; margin-bottom: 4px; }
        .pay-card-top strong { font-size: 1rem; color: #0B1628; }
        .pay-brand { font-size: .72rem; font-weight: 700; letter-spacing: .08em; padding: 4px 8px; border-radius: 5px;
                     background: #EEF2F8; color: #2E5F9E; min-width: 54px; text-align: center; }
        .pay-secure { font-size: .78rem; color: #1F5A3C; margin: 0 0 6px; }

        .pay-field { margin: 14px 0 0; }
        .pay-field label { display: block; font-size: .72rem; letter-spacing: .1em; text-transform: uppercase;
                           color: #626E85; margin-bottom: 6px; }
        .pay-field input { width: 100%; min-height: 46px; padding: 10px 12px; font-size: 1rem; box-sizing: border-box;
                           border: 1px solid #D7DFEA; border-radius: 8px; background: #FFFFFF; color: #0B1628; }
        .pay-field input:focus { outline: 2px solid #E8A020; outline-offset: 1px; }
        .pay-field input.mono { font-family: ui-monospace, Menlo, Consolas, monospace; letter-spacing: .06em; }
        .pay-pair { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; }

        .btn-pay { width: 100%; min-height: 50px; margin-top: 18px; border: 0; border-radius: 8px;
                   background: #E8A020; color: #0B1628; font-weight: 700; font-size: 1rem; cursor: pointer; }
        .btn-pay:hover { filter: brightness(1.05); }
        .pay-alt { display: flex; justify-content: space-between; gap: 12px; flex-wrap: wrap; margin-top: 14px; font-size: .88rem; }
        .pay-alt a, .pay-alt .link-btn { color: #2E5F9E; font-weight: 600; text-decoration: none; background: none; border: 0;
                                         padding: 0; font: inherit; cursor: pointer; }
        .pay-alt .link-btn.danger { color: #8A2F29; }
        .pay-alt a:hover, .pay-alt .link-btn:hover { text-decoration: underline; }

        .sim-note { border-left: 3px solid #E8A020; background: #F7E9CF; color: #6B4A0F; padding: 12px 14px;
                    border-radius: 0 8px 8px 0; font-size: .82rem; line-height: 1.5; margin: 18px 0 0; }
        .sim-note code { font-family: ui-monospace, Menlo, Consolas, monospace; font-size: .8rem; }

        .pay-msg { display: block; margin: 0 0 14px; padding: 12px 14px; border-radius: 8px; font-size: .9rem; line-height: 1.45; }
        .pay-msg.error { background: #F7E2E0; color: #8A2F29; }

        .pay-processing { position: fixed; inset: 0; z-index: 8000; display: none; align-items: center; justify-content: center;
                          background: rgba(11, 22, 40, .72); }
        .pay-processing.show { display: flex; }
        .pay-processing div { background: #FFFFFF; border-radius: 12px; padding: 26px 30px; text-align: center; color: #0B1628;
                              max-width: 280px; }
        .pay-spinner { width: 38px; height: 38px; margin: 0 auto 12px; border: 4px solid #D7DFEA; border-top-color: #E8A020;
                       border-radius: 50%; animation: pay-spin .8s linear infinite; }
        @keyframes pay-spin { to { transform: rotate(360deg); } }
        @media (prefers-reduced-motion: reduce) { .pay-spinner { animation: none; } }

        .pay-missing { padding: 22px; border: 1px dashed #D7DFEA; border-radius: 12px; color: #626E85; font-size: .93rem;
                       line-height: 1.55; text-align: center; }
    </style>

    <div class="pay-wrap">

        <div class="pay-head">
            <h1>Pay by card</h1>
            <p>Your seat is held while you pay. The boarding pass is issued as soon as the payment is approved.</p>
        </div>

        <ol class="pay-steps" aria-label="Booking progress">
            <li class="done">1 &middot; Trip</li>
            <li class="now" aria-current="step">2 &middot; Payment</li>
            <li>3 &middot; Your pass</li>
        </ol>

        <asp:Label ID="lblMessage" runat="server" Visible="false" CssClass="pay-msg error" role="alert"></asp:Label>

        <asp:Panel ID="pnlMissing" runat="server" Visible="false" CssClass="pay-missing">
            <asp:Literal ID="litMissing" runat="server"></asp:Literal>
        </asp:Panel>

        <asp:Panel ID="pnlPay" runat="server" Visible="false" DefaultButton="btnPay">

            <div class="pay-summary">
                <div class="route"><asp:Literal ID="litRoute" runat="server"></asp:Literal></div>
                <div class="when"><asp:Literal ID="litWhen" runat="server"></asp:Literal></div>
                <div class="row">
                    <span class="label">Seat <asp:Literal ID="litSeat" runat="server"></asp:Literal> &middot; Ref <asp:Literal ID="litRef" runat="server"></asp:Literal></span>
                    <span class="amount"><asp:Literal ID="litAmount" runat="server"></asp:Literal></span>
                </div>
            </div>

            <div class="pay-card">
                <div class="pay-card-top">
                    <strong>Card details</strong>
                    <span class="pay-brand" id="payBrand" aria-live="polite">CARD</span>
                </div>
                <p class="pay-secure">&#128274; Secure checkout (simulated)</p>

                <div class="pay-field">
                    <asp:Label runat="server" AssociatedControlID="txtCardName" Text="Name on card"></asp:Label>
                    <asp:TextBox ID="txtCardName" runat="server" MaxLength="60" autocomplete="cc-name"></asp:TextBox>
                </div>

                <div class="pay-field">
                    <asp:Label runat="server" AssociatedControlID="txtCardNumber" Text="Card number"></asp:Label>
                    <asp:TextBox ID="txtCardNumber" runat="server" MaxLength="23" CssClass="mono" EnableViewState="false"
                        inputmode="numeric" autocomplete="cc-number" placeholder="0000 0000 0000 0000"></asp:TextBox>
                </div>

                <div class="pay-pair">
                    <div class="pay-field">
                        <asp:Label runat="server" AssociatedControlID="txtExpiry" Text="Expiry (MM/YY)"></asp:Label>
                        <asp:TextBox ID="txtExpiry" runat="server" MaxLength="5" CssClass="mono" EnableViewState="false"
                            inputmode="numeric" autocomplete="cc-exp" placeholder="MM/YY"></asp:TextBox>
                    </div>
                    <div class="pay-field">
                        <asp:Label runat="server" AssociatedControlID="txtCvv" Text="CVV"></asp:Label>
                        <asp:TextBox ID="txtCvv" runat="server" MaxLength="4" CssClass="mono" TextMode="Password"
                            inputmode="numeric" autocomplete="cc-csc" placeholder="123"></asp:TextBox>
                    </div>
                </div>

                <asp:Button ID="btnPay" runat="server" CssClass="btn-pay" Text="Pay now"
                    OnClick="btnPay_Click" OnClientClick="return fortePayStart();" />

                <div class="pay-alt">
                    <asp:LinkButton ID="btnPayLater" runat="server" CssClass="link-btn" CausesValidation="false"
                        OnClick="btnPayLater_Click">Pay cash at the depot counter instead</asp:LinkButton>
                    <asp:LinkButton ID="btnCancel" runat="server" CssClass="link-btn danger" CausesValidation="false"
                        OnClick="btnCancel_Click"
                        OnClientClick="return confirm('Cancel this booking and release the seat?');">Cancel booking</asp:LinkButton>
                </div>
            </div>

            <div class="sim-note">
                <strong>Simulated payment - no money is transferred and no card details are stored.</strong>
                Any valid-format card number is approved, for example <code>4111 1111 1111 1111</code> with any future
                expiry date and any three-digit CVV. To demonstrate a declined payment, use <code>4000 0000 0000 0002</code>.
            </div>

        </asp:Panel>

    </div>

    <div class="pay-processing" id="payProcessing" role="status" aria-live="assertive">
        <div><div class="pay-spinner"></div><strong>Processing payment&hellip;</strong><br />Please do not close this page.</div>
    </div>

    <script>
        (function () {
            var num = document.getElementById('<%= txtCardNumber.ClientID %>');
            var exp = document.getElementById('<%= txtExpiry.ClientID %>');
            var cvv = document.getElementById('<%= txtCvv.ClientID %>');
            var brand = document.getElementById('payBrand');
            if (!num || !exp || !cvv) { return; }

            function digits(v) { return (v || '').replace(/\D/g, ''); }
            function brandOf(d) {
                if (/^4/.test(d)) return 'VISA';
                if (/^(5[1-5]|2[2-7])/.test(d)) return 'MASTERCARD';
                if (/^3[47]/.test(d)) return 'AMEX';
                return 'CARD';
            }

            // Groups of four as the number is typed (Amex: 4-6-5).
            num.addEventListener('input', function () {
                var d = digits(num.value).slice(0, 19), b = brandOf(d), out;
                out = b === 'AMEX'
                    ? [d.slice(0, 4), d.slice(4, 10), d.slice(10, 15)].filter(Boolean).join(' ')
                    : d.replace(/(.{4})/g, '$1 ').trim();
                num.value = out;
                brand.textContent = b;
                cvv.maxLength = b === 'AMEX' ? 4 : 3;
            });

            // MM/YY with the slash added automatically.
            exp.addEventListener('input', function () {
                var d = digits(exp.value).slice(0, 4);
                exp.value = d.length > 2 ? d.slice(0, 2) + '/' + d.slice(2) : d;
            });
            cvv.addEventListener('input', function () { cvv.value = digits(cvv.value).slice(0, 4); });

            // Shown only once the browser lets the post-back go ahead; the server repeats every check.
            window.fortePayStart = function () {
                document.getElementById('payProcessing').className = 'pay-processing show';
                return true;
            };
            window.addEventListener('pageshow', function () {
                document.getElementById('payProcessing').className = 'pay-processing';
            });
        })();
    </script>

</asp:Content>
