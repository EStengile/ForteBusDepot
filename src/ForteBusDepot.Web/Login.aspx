<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Login.aspx.cs" Inherits="ForteBusDepot.Web.Login" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Sign In - Forte Bus Depot</title>
    <link href="https://fonts.googleapis.com/css2?family=Syne:wght@400;500;600;700;800&family=DM+Sans:ital,opsz,wght@0,9..40,300;0,9..40,400;0,9..40,500;0,9..40,600;1,9..40,300&family=Source+Serif+4:ital,opsz,wght@0,8..60,400;1,8..60,400&family=Plus+Jakarta+Sans:wght@500;600;700&display=swap" rel="stylesheet" />
    <link rel="stylesheet" href="Styles/Site.css" />
    <script src="https://unpkg.com/lucide@latest/dist/umd/lucide.js"></script>
    <style>
        * { box-sizing: border-box; }
        html {
            height: 100%;
            overflow: hidden;
        }
        body {
            margin: 0;
            height: 100dvh;
            max-height: 100dvh;
            overflow: hidden;
            display: flex;
            flex-direction: column;
            background-color: var(--navy-900);
            background-image:
                linear-gradient(180deg, rgba(11, 22, 40, 0.52) 0%, rgba(11, 22, 40, 0.62) 45%, rgba(11, 22, 40, 0.74) 100%),
                url('Images/Hero/hero6.jpg');
            background-size: cover;
            background-position: center;
            background-repeat: no-repeat;
            background-attachment: fixed;
        }

        @media (max-width: 900px) {
            body { background-attachment: scroll; }
        }

        .auth-back {
            position: fixed;
            top: 1rem;
            left: 1rem;
            z-index: 60;
            width: 48px;
            height: 48px;
            border-radius: 50%;
            display: flex;
            align-items: center;
            justify-content: center;
            background: var(--white);
            color: var(--navy-900);
            text-decoration: none;
            border: none;
            box-shadow: 0 12px 28px rgba(11, 22, 40, 0.38), 0 4px 10px rgba(0, 0, 0, 0.18);
            transition: transform 0.2s, box-shadow 0.2s;
        }
        .auth-back:hover {
            transform: translateY(-2px);
            box-shadow: 0 16px 36px rgba(11, 22, 40, 0.45), 0 6px 14px rgba(0, 0, 0, 0.2);
        }
        .auth-back:focus-visible {
            outline: 2px solid var(--accent);
            outline-offset: 3px;
        }
        .auth-back i,
        .auth-back svg {
            width: 22px;
            height: 22px;
            stroke-width: 2.25;
        }

        #frmLogin {
            flex: 1;
            display: flex;
            flex-direction: column;
            min-height: 0;
            width: 100%;
        }

        .auth-page {
            flex: 1;
            display: flex;
            flex-direction: column;
            min-height: 0;
            max-height: 100%;
        }

        .auth-content {
            flex: 1;
            display: flex;
            align-items: center;
            justify-content: center;
            min-height: 0;
            padding: 0.35rem 0.75rem 0.5rem;
            padding-left: max(0.75rem, env(safe-area-inset-left));
            padding-right: max(0.75rem, env(safe-area-inset-right));
            padding-bottom: max(0.5rem, env(safe-area-inset-bottom));
        }

        .auth-card {
            background: var(--white);
            border: none;
            border-radius: var(--radius-2xl);
            width: 100%;
            max-width: 420px;
            max-height: 100%;
            overflow: hidden;
            display: flex;
            flex-direction: column;
            box-shadow:
                0 24px 56px rgba(11, 22, 40, 0.42),
                0 12px 40px rgba(11, 22, 40, 0.28),
                0 4px 16px rgba(0, 0, 0, 0.14);
            animation: fadeUp 0.55s ease both;
        }
        @keyframes fadeUp {
            from { opacity: 0; transform: translateY(14px); }
            to { opacity: 1; transform: translateY(0); }
        }

        .auth-card-header {
            padding: 0.85rem 1rem 0.75rem;
            flex-shrink: 0;
            background: linear-gradient(145deg, var(--navy-800) 0%, var(--navy-900) 100%);
            position: relative;
            text-align: center;
        }
        .auth-card-brand {
            display: flex;
            align-items: center;
            justify-content: center;
            gap: 10px;
            margin-bottom: 0.7rem;
        }
        .auth-brand-mark {
            width: 40px;
            height: 40px;
            background: var(--accent);
            border-radius: var(--radius-xl);
            display: flex;
            align-items: center;
            justify-content: center;
            font-family: var(--font-head);
            font-weight: 800;
            font-size: 1.05rem;
            color: var(--navy-900);
            box-shadow: 0 8px 24px rgba(232, 160, 32, 0.2);
            flex-shrink: 0;
        }
        .auth-brand-text {
            font-family: var(--font-head);
            font-weight: 700;
            font-size: 1.05rem;
            color: var(--white);
            letter-spacing: 0.02em;
            line-height: 1;
        }
        .auth-brand-text span {
            color: var(--accent);
        }
        .auth-card-header::after {
            content: '';
            position: absolute;
            bottom: 0; left: 0; right: 0;
            height: 1px;
            background: linear-gradient(90deg, transparent, rgba(232, 160, 32, 0.25), transparent);
        }
        .auth-card-title {
            font-family: 'Plus Jakarta Sans', var(--font-head), sans-serif;
            font-size: 1.15rem;
            font-weight: 700;
            color: var(--white);
            margin: 0 0 0.25rem;
        }
        .auth-card-sub {
            font-size: 0.75rem;
            color: var(--grey-400);
            margin: 0;
            line-height: 1.35;
        }

        .auth-card-body {
            padding: 1rem 1.1rem 1.15rem;
        }

        #frmLogin .form-group {
            margin-bottom: 0.65rem;
            gap: 5px;
        }
        #frmLogin .form-group label {
            font-size: 0.62rem;
        }
        #frmLogin .form-group input {
            border: none !important;
            border-radius: var(--radius-3xl);
            background-color: var(--grey-100);
            color: var(--grey-800);
            box-shadow:
                0 12px 40px rgba(11, 22, 40, 0.28),
                0 4px 14px rgba(11, 22, 40, 0.16),
                0 2px 6px rgba(0, 0, 0, 0.08);
            padding: 0.55rem 0.95rem;
            font-size: 0.85rem;
            transition: box-shadow var(--transition, 0.3s ease), background 0.2s;
        }
        #frmLogin .form-group input::placeholder {
            color: var(--grey-400);
            opacity: 1;
        }
        #frmLogin .form-group input:focus {
            background-color: var(--off-white);
            box-shadow:
                0 16px 44px rgba(11, 22, 40, 0.32),
                0 6px 18px rgba(46, 95, 158, 0.14),
                0 2px 8px rgba(11, 22, 40, 0.1);
            outline: none;
        }
        #frmLogin .form-group input:-webkit-autofill,
        #frmLogin .form-group input:-webkit-autofill:hover,
        #frmLogin .form-group input:-webkit-autofill:focus {
            -webkit-text-fill-color: var(--grey-800);
            box-shadow:
                0 0 0 1000px var(--grey-100) inset,
                0 12px 40px rgba(11, 22, 40, 0.28),
                0 4px 14px rgba(11, 22, 40, 0.16);
            transition: background-color 99999s ease-out;
        }

        .password-input-wrap {
            position: relative;
            width: 100%;
            display: block;
        }
        #frmLogin .password-input-wrap input {
            width: 100%;
            padding-right: 2.55rem;
        }
        .password-toggle {
            position: absolute;
            right: 0.42rem;
            top: 50%;
            transform: translateY(-50%);
            width: 32px;
            height: 32px;
            padding: 0;
            margin: 0;
            border: none;
            border-radius: var(--radius-lg);
            background: transparent;
            color: var(--grey-600);
            cursor: pointer;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            transition: color 0.15s, background 0.15s;
        }
        .password-toggle:hover {
            color: var(--navy-800);
            background: rgba(11, 22, 40, 0.06);
        }
        .password-toggle:focus-visible {
            outline: 2px solid var(--navy-500);
            outline-offset: 2px;
        }
        .password-toggle svg {
            width: 18px;
            height: 18px;
            stroke-width: 2;
        }

        .forgot-link {
            text-align: right;
            margin: -0.15rem 0 0.75rem;
        }
        .forgot-link a {
            font-size: 0.72rem;
            color: var(--navy-500);
            font-weight: 600;
            text-decoration: none;
        }
        .forgot-link a:hover { text-decoration: underline; }

        .auth-submit-wrap {
            display: flex;
            justify-content: center;
            margin-top: 0.25rem;
        }
        #frmLogin .btn.btn-accent {
            width: auto;
            min-width: 160px;
            max-width: min(100%, 220px);
            justify-content: center;
            border: none !important;
            padding: 0.5rem 1.5rem;
            font-size: 0.875rem;
            font-weight: 600;
            box-shadow: 0 12px 32px rgba(11, 22, 40, 0.35), 0 4px 12px rgba(0, 0, 0, 0.12);
        }
        #frmLogin .btn.btn-accent:hover {
            box-shadow: 0 16px 40px rgba(11, 22, 40, 0.42), 0 6px 16px rgba(0, 0, 0, 0.15);
        }
        #frmLogin .btn.btn-accent:active {
            transform: translateY(0);
            box-shadow: 0 8px 24px rgba(11, 22, 40, 0.3), 0 2px 8px rgba(0, 0, 0, 0.1);
        }

        .auth-footer {
            text-align: center;
            margin-top: 1rem;
            font-size: 0.78rem;
            color: var(--grey-500);
        }
        .auth-footer a {
            color: var(--navy-500);
            font-weight: 600;
            text-decoration: none;
        }
        .auth-footer a:hover { text-decoration: underline; }

        .auth-legal {
            text-align: center;
            margin-top: 0.65rem;
            font-size: 0.68rem;
            color: var(--grey-400);
            line-height: 1.4;
        }
        .auth-legal a {
            color: var(--navy-500);
            font-weight: 500;
            text-decoration: none;
        }
        .auth-legal a:hover { text-decoration: underline; }

        .error-banner {
            background: #fef2f2;
            border: 1px solid #fca5a5;
            border-radius: var(--radius-lg);
            padding: 0.5rem 0.75rem;
            font-size: 0.78rem;
            color: var(--danger);
            margin-bottom: 0.75rem;
            display: block;
        }

        #frmLogin .form-error {
            font-size: 0.65rem;
        }

        @media (max-width: 700px) {
            .auth-back {
                top: max(0.65rem, env(safe-area-inset-top, 0px));
                left: max(0.65rem, env(safe-area-inset-left, 0px));
                width: 44px;
                height: 44px;
            }
            .auth-back i,
            .auth-back svg {
                width: 20px;
                height: 20px;
            }
            .auth-content {
                align-items: center;
                justify-content: center;
                padding-top: max(0.75rem, env(safe-area-inset-top, 0px));
                padding-left: max(0.75rem, env(safe-area-inset-left, 0px));
                padding-right: max(0.75rem, env(safe-area-inset-right, 0px));
                padding-bottom: max(0.75rem, env(safe-area-inset-bottom, 0px));
            }
            .auth-card {
                width: 100%;
                max-width: min(100%, 420px);
                margin-left: auto;
                margin-right: auto;
                max-height: calc(100dvh - 1.5rem - env(safe-area-inset-top, 0px) - env(safe-area-inset-bottom, 0px));
            }
            .auth-card-body {
                overflow-y: auto;
            }
        }
        @media (max-width: 480px) {
            .auth-card-body { padding: 0.85rem 0.9rem 1rem; }
            .auth-card-header { padding: 0.75rem 0.85rem 0.65rem; }
            .auth-brand-mark {
                width: 36px;
                height: 36px;
                font-size: 0.95rem;
            }
            .auth-brand-text { font-size: 0.95rem; }
            #frmLogin .form-group input {
                font-size: 0.8rem;
                padding: 0.5rem 0.85rem;
            }
            #frmLogin .password-input-wrap input {
                padding-right: 2.35rem;
            }
        }
    </style>
</head>
<body>
    <a href="Default.aspx" class="auth-back" aria-label="Back to home"><i data-lucide="arrow-left"></i></a>

<form id="frmLogin" runat="server">

    <div class="auth-page">
        <div class="auth-content">
            <div class="auth-card">

                <div class="auth-card-header">
                    <div class="auth-card-brand" aria-hidden="true">
                        <div class="auth-brand-mark">FB</div>
                        <span class="auth-brand-text">Forte <span>Depot</span></span>
                    </div>
                    <h1 class="auth-card-title">Sign in</h1>
                    <p class="auth-card-sub">Welcome back - Forte Bus Depot management system</p>
                </div>

                <div class="auth-card-body">

                    <asp:Label ID="lblError" runat="server" CssClass="error-banner" Visible="false" />

                    <div class="form-group">
                        <label for="txtEmail">Email</label>
                        <asp:TextBox ID="txtEmail" runat="server"
                            placeholder="you@company.co.za"
                            ClientIDMode="Static" />
                       <%-- <asp:RequiredFieldValidator ID="rfvEmail" runat="server"
                            ControlToValidate="txtEmail"
                            ErrorMessage="Email is required."
                            CssClass="form-error" Display="Dynamic" />--%>
                    </div>

                    <div class="form-group">
                        <label for="txtPassword">Password</label>
                        <div class="password-input-wrap">
                            <asp:TextBox ID="txtPassword" runat="server" TextMode="Password"
                                placeholder="Enter your password"
                                ClientIDMode="Static" />
                            <button type="button" class="password-toggle" data-for="txtPassword"
                                aria-label="Show password" aria-pressed="false">
                                <i data-lucide="eye"></i>
                            </button>
                        </div>
                        <asp:RequiredFieldValidator ID="rfvPassword" runat="server"
                            ControlToValidate="txtPassword"
                            ErrorMessage="Password is required."
                            CssClass="form-error" Display="Dynamic" />
                    </div>

                    <div class="forgot-link">
                        <%-- Spec 1.4: "Forgot password?" removed - ForgotPassword.aspx does not exist.
                             Password resets are handled by the System Administrator via Manage Users. --%>
                    </div>

                    <div class="auth-submit-wrap">
                        <asp:Button ID="btnLogin" runat="server" Text="Sign In"
                            CssClass="btn btn-accent" OnClick="btnLogin_Click" />
                    </div>

                    <div class="auth-footer">
                        No account yet? <a href="Register.aspx">Create one</a>
                    </div>

                    <p class="auth-legal">
                        By signing in you agree to the <a href="#">Terms of Use</a>.
                    </p>

                </div>
            </div>
        </div>
    </div>

</form>

<script>
    document.addEventListener('DOMContentLoaded', function () {
        if (typeof lucide !== 'undefined' && lucide.createIcons) {
            lucide.createIcons();
        }

        document.querySelectorAll('.password-toggle').forEach(function (btn) {
            var id = btn.getAttribute('data-for');
            var input = document.getElementById(id);
            if (!input) return;
            function applyIcon(revealed) {
                btn.innerHTML = '<i data-lucide="' + (revealed ? 'eye-off' : 'eye') + '"></i>';
                if (typeof lucide !== 'undefined' && lucide.createIcons) lucide.createIcons();
            }
            btn.addEventListener('click', function () {
                var revealed = input.type === 'password';
                input.type = revealed ? 'text' : 'password';
                applyIcon(input.type === 'text');
                btn.setAttribute('aria-label', input.type === 'text' ? 'Hide password' : 'Show password');
                btn.setAttribute('aria-pressed', input.type === 'text' ? 'true' : 'false');
            });
        });
    });
</script>
    <%-- Forte Help: navigation help assistant (rule-based, runs in the browser; no server call) --%>
    <link rel="stylesheet" href="Scripts/helpbot/helpbot.css" />
    <script src="Scripts/helpbot/helpbot-kb.js"></script>
    <script src="Scripts/helpbot/helpbot.js" data-role="guest" data-base="./"></script>
</body>
</html>
