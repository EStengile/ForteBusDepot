<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Register.aspx.cs" Inherits="ForteBusDepot.Web.Register" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Register - Forte Bus Depot</title>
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
                url('Images/Hero/hero5.jpg');
            background-size: cover;
            background-position: center;
            background-repeat: no-repeat;
            background-attachment: fixed;
        }

        @media (max-width: 900px) {
            body {
                background-attachment: scroll;
            }
        }

        /* Top-left back (replaces full nav) */
        .reg-back {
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
        .reg-back:hover {
            transform: translateY(-2px);
            box-shadow: 0 16px 36px rgba(11, 22, 40, 0.45), 0 6px 14px rgba(0, 0, 0, 0.2);
        }
        .reg-back:focus-visible {
            outline: 2px solid var(--accent);
            outline-offset: 3px;
        }
        .reg-back i,
        .reg-back svg {
            width: 22px;
            height: 22px;
            stroke-width: 2.25;
        }

        #frmRegister {
            flex: 1;
            display: flex;
            flex-direction: column;
            min-height: 0;
            width: 100%;
        }

        .reg-page {
            flex: 1;
            display: flex;
            flex-direction: column;
            min-height: 0;
            max-height: 100%;
        }

        .reg-content {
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
        .reg-card {
            background: var(--white);
            border: none;
            border-radius: var(--radius-2xl);
            width: 100%;
            max-width: 520px;
            max-height: 100%;
            overflow: hidden;
            display: flex;
            flex-direction: column;
            box-shadow: 0 18px 28px -6px rgba(11, 22, 40, 0.2), 0 10px 16px -4px rgba(0, 0, 0, 0.1);
            animation: fadeUp 0.55s ease both;
            container-type: inline-size;
            container-name: reg-card;
        }
        @keyframes fadeUp {
            from { opacity: 0; transform: translateY(14px); }
            to { opacity: 1; transform: translateY(0); }
        }

        .reg-card-header {
            padding: 0.65rem 1rem 0.55rem;
            flex-shrink: 0;
            background: linear-gradient(145deg, var(--navy-800) 0%, var(--navy-900) 100%);
            position: relative;
        }
        .reg-card-title,
        .reg-card-sub {
            text-align: center;
        }
        .reg-card-header::after {
            content: '';
            position: absolute;
            bottom: 0; left: 0; right: 0;
            height: 1px;
            background: linear-gradient(90deg, transparent, rgba(232, 160, 32, 0.25), transparent);
        }
        .reg-card-title {
            font-family: 'Plus Jakarta Sans', var(--font-head), sans-serif;
            font-size: 1.05rem;
            font-weight: 700;
            color: var(--white);
            margin: 0 0 0.2rem;
        }
        .reg-card-sub {
            font-size: 0.72rem;
            color: var(--grey-400);
            margin: 0;
            line-height: 1.35;
        }

        /* Multi-step indicator - lines flush between fixed circles (separate label row) */
        .reg-steps {
            margin-top: 0.6rem;
            padding-top: 0.55rem;
            border-top: 1px solid rgba(255, 255, 255, 0.1);
        }
        .reg-steps-track {
            display: flex;
            align-items: center;
            gap: 0;
            width: 100%;
        }
        .reg-step-wrap {
            flex: 0 0 auto;
        }
        .reg-step-node {
            position: relative;
            width: 32px;
            height: 32px;
            border-radius: 50%;
            display: flex;
            align-items: center;
            justify-content: center;
            font-family: 'Plus Jakarta Sans', var(--font-head), sans-serif;
            font-size: 0.78rem;
            font-weight: 800;
            line-height: 1;
            background: rgba(255, 255, 255, 0.06);
            border: 2px solid rgba(255, 255, 255, 0.18);
            color: rgba(255, 255, 255, 0.45);
            transition: background 0.25s, border-color 0.25s, color 0.25s, box-shadow 0.25s, transform 0.2s;
        }
        .reg-step-num,
        .reg-step-check {
            line-height: 1;
        }
        .reg-step-check {
            display: none;
            font-size: 0.85rem;
            color: var(--accent);
        }
        .reg-step-wrap--done .reg-step-num {
            display: none;
        }
        .reg-step-wrap--done .reg-step-check {
            display: block;
        }
        .reg-step-wrap--active .reg-step-node {
            background: var(--accent);
            border-color: var(--accent);
            color: var(--navy-900);
            box-shadow: 0 4px 18px rgba(232, 160, 32, 0.45), 0 0 0 1px rgba(255, 255, 255, 0.15) inset;
            transform: scale(1.06);
        }
        .reg-step-wrap--active .reg-step-check { display: none; }
        .reg-step-wrap--active .reg-step-num { display: block; }
        .reg-step-wrap--done .reg-step-node {
            background: linear-gradient(155deg, var(--navy-600) 0%, var(--navy-800) 100%);
            border-color: rgba(232, 160, 32, 0.45);
            color: var(--white);
            box-shadow: 0 2px 12px rgba(11, 22, 40, 0.45);
            transform: none;
        }
        .reg-step-line {
            flex: 1 1 12px;
            min-width: 6px;
            height: 3px;
            border-radius: 999px;
            margin: 0;
            background: linear-gradient(90deg,
                rgba(255, 255, 255, 0.12) 0%,
                rgba(255, 255, 255, 0.06) 100%);
            transition: background 0.35s, box-shadow 0.35s, opacity 0.35s;
            opacity: 0.75;
        }
        .reg-step-line--filled {
            background: linear-gradient(90deg,
                var(--accent) 0%,
                rgba(232, 160, 32, 0.65) 100%);
            box-shadow: 0 0 10px rgba(232, 160, 32, 0.3);
            opacity: 1;
        }
        .reg-steps-labels {
            display: grid;
            grid-template-columns: 1fr 1fr 1fr;
            margin-top: 0.35rem;
            gap: 0.25rem;
            text-align: center;
        }
        .reg-steps-labels .reg-step-lbl {
            font-size: 0.56rem;
            font-weight: 700;
            letter-spacing: 0.1em;
            text-transform: uppercase;
            color: rgba(255, 255, 255, 0.38);
            line-height: 1.25;
            transition: color 0.25s;
        }
        .reg-step-lbl--active {
            color: rgba(255, 255, 255, 0.95) !important;
        }
        .reg-step-lbl--done {
            color: rgba(214, 228, 247, 0.8) !important;
        }

        .reg-card-body {
            padding: 0.55rem 0.85rem 0.65rem;
            flex: 1;
            min-height: 0;
            overflow-y: auto;
            -webkit-overflow-scrolling: touch;
        }

        .form-row { display: grid; grid-template-columns: 1fr 1fr; gap: 0.4rem 0.5rem; align-items: start; }
        .form-row--3 {
            grid-template-columns: 1fr 1fr 1fr;
        }

        #frmRegister .form-group { margin-bottom: 0.38rem; gap: 3px; }

        #frmRegister .form-group input,
        #frmRegister .form-group select {
            border: none !important;
            border-radius: var(--radius-3xl);
            background-color: var(--grey-100);
            color: var(--grey-800);
            /* Match landing / CTA depth (--shadow-xl family + tight lift) */
            box-shadow:
                0 12px 40px rgba(11, 22, 40, 0.28),
                0 4px 14px rgba(11, 22, 40, 0.16),
                0 2px 6px rgba(0, 0, 0, 0.08);
            padding: 0.45rem 0.85rem;
            font-size: 0.82rem;
            transition: box-shadow var(--transition, 0.3s ease), background 0.2s;
        }
        #frmRegister .form-group input::placeholder {
            color: var(--grey-400);
            opacity: 1;
        }
        #frmRegister .form-group input:focus,
        #frmRegister .form-group select:focus {
            background-color: var(--off-white);
            box-shadow:
                0 16px 44px rgba(11, 22, 40, 0.32),
                0 6px 18px rgba(46, 95, 158, 0.14),
                0 2px 8px rgba(11, 22, 40, 0.1);
            outline: none;
        }
        #frmRegister .form-group input:-webkit-autofill,
        #frmRegister .form-group input:-webkit-autofill:hover,
        #frmRegister .form-group input:-webkit-autofill:focus {
            -webkit-text-fill-color: var(--grey-800);
            box-shadow:
                0 0 0 1000px var(--grey-100) inset,
                0 12px 40px rgba(11, 22, 40, 0.28),
                0 4px 14px rgba(11, 22, 40, 0.16);
            transition: background-color 99999s ease-out;
        }
        #frmRegister .form-group label {
            font-size: 0.62rem;
        }

        .password-input-wrap {
            position: relative;
            width: 100%;
            display: block;
        }
        #frmRegister .password-input-wrap input {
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
            font-family: 'Plus Jakarta Sans', var(--font-head), sans-serif;
            display: flex;
            align-items: center;
            gap: 0.45rem;
            font-size: 0.58rem;
            font-weight: 700;
            color: var(--navy-900);
            text-transform: uppercase;
            letter-spacing: 0.1em;
            padding-bottom: 0.22rem;
            border-bottom: 1px solid var(--grey-100);
            margin-bottom: 0.38rem;
            margin-top: 0;
        }
        .form-section-heading {
            letter-spacing: 0.1em;
        }
        .form-section-kicker {
            flex-shrink: 0;
            width: 1.35rem;
            height: 1.35rem;
            border-radius: 50%;
            display: flex;
            align-items: center;
            justify-content: center;
            font-size: 0.62rem;
            font-weight: 800;
            color: var(--accent);
            background: linear-gradient(155deg, var(--navy-800) 0%, var(--navy-900) 100%);
            box-shadow: 0 2px 8px rgba(11, 22, 40, 0.15), 0 0 0 1px rgba(232, 160, 32, 0.25) inset;
        }
        .form-section-title.is-section-active .form-section-kicker {
            box-shadow: 0 0 0 2px var(--accent), 0 2px 12px rgba(232, 160, 32, 0.35);
        }
        .form-section-title.spaced { margin-top: 0.45rem; }

        /* Step panels - all visible on desktop */
        .reg-form-step {
            display: block;
        }

        /* Mobile step navigation (hidden on desktop) */
        .reg-step-actions {
            display: none;
        }
        .reg-step-actions .btn {
            border: none;
            font-weight: 600;
            box-shadow: 0 10px 28px rgba(11, 22, 40, 0.28), 0 3px 10px rgba(0, 0, 0, 0.1);
        }
        .reg-step-prev {
            background: var(--grey-100);
            color: var(--navy-800);
        }
        .reg-step-prev:hover {
            background: var(--grey-200);
        }
        .reg-step-next {
            background: var(--accent);
            color: var(--navy-900);
            margin-left: auto;
        }
        .reg-step-next:hover {
            background: #d4911a;
        }

        .role-selector {
            display: grid;
            grid-template-columns: repeat(6, 1fr);
            gap: 0.35rem;
            margin-bottom: 0.45rem;
        }

        @container reg-card (max-width: 560px) {
            .role-selector {
                grid-template-columns: repeat(3, 1fr);
            }
        }
        @container reg-card (max-width: 400px) {
            .role-selector {
                grid-template-columns: repeat(2, 1fr);
            }
        }
        .reg-role-notice {
            display: flex; flex-direction: column; gap: .35rem;
            padding: .9rem 1rem; margin-bottom: 1rem;
            border: 1px solid var(--navy-200, #d6dbe6);
            border-left: 3px solid var(--navy-700, #24344d);
            border-radius: 8px;
            background: var(--navy-50, #f5f7fb);
        }
        .reg-role-notice strong { font-size: .78rem; color: var(--navy-900, #16233a); }
        .reg-role-notice span { font-size: .72rem; line-height: 1.5; color: var(--navy-600, #4a5a75); }

        .role-option { position: relative; }
        .role-option input[type="radio"] { position: absolute; opacity: 0; width: 0; height: 0; }
        .role-option label {
            display: flex;
            flex-direction: column;
            align-items: center;
            gap: 3px;
            padding: 0.42rem 0.2rem;
            border: 2px solid transparent;
            border-radius: var(--radius-2xl);
            cursor: pointer;
            transition: box-shadow 0.2s, background 0.2s, transform 0.2s, border-color 0.2s;
            text-align: center;
            box-shadow: 0 4px 14px rgba(11, 22, 40, 0.08);
        }
        .role-option label:hover {
            transform: translateY(-1px);
            filter: brightness(1.02);
        }

        /* System palette - one tone per role */
        .role-option--depot label {
            background: linear-gradient(165deg, var(--navy-50) 0%, var(--navy-100) 100%);
            border-color: rgba(46, 95, 158, 0.35);
        }
        .role-option--depot .role-option-icon { color: var(--navy-600); }
        .role-option--depot input:checked + label {
            border-color: var(--navy-500);
            box-shadow: 0 8px 22px rgba(46, 95, 158, 0.22), 0 0 0 1px rgba(46, 95, 158, 0.15);
        }

        .role-option--driver label {
            background: linear-gradient(165deg, var(--accent-light) 0%, var(--white) 100%);
            border-color: rgba(232, 160, 32, 0.45);
        }
        .role-option--driver .role-option-icon { color: var(--navy-900); }
        .role-option--driver input:checked + label {
            border-color: var(--accent);
            box-shadow: 0 8px 24px rgba(232, 160, 32, 0.32), 0 0 0 1px rgba(232, 160, 32, 0.25);
        }

        .role-option--maint label {
            background: linear-gradient(165deg, #e8f4ec 0%, var(--grey-100) 100%);
            border-color: rgba(26, 122, 74, 0.38);
        }
        .role-option--maint .role-option-icon { color: var(--success); }
        .role-option--maint input:checked + label {
            border-color: var(--success);
            box-shadow: 0 8px 22px rgba(26, 122, 74, 0.2), 0 0 0 1px rgba(26, 122, 74, 0.2);
        }

        .role-option--ticket label {
            background: linear-gradient(150deg, rgba(232, 160, 32, 0.18) 0%, var(--navy-50) 100%);
            border-color: var(--navy-400);
        }
        .role-option--ticket .role-option-icon { color: var(--navy-500); }
        .role-option--ticket input:checked + label {
            border-color: var(--navy-500);
            box-shadow: 0 8px 22px rgba(46, 95, 158, 0.2), 0 0 0 1px rgba(232, 160, 32, 0.25);
        }

        .role-option--passenger label {
            background: linear-gradient(165deg, var(--off-white) 0%, var(--navy-100) 100%);
            border-color: rgba(74, 127, 193, 0.45);
        }
        .role-option--passenger .role-option-icon { color: var(--navy-500); }
        .role-option--passenger input:checked + label {
            border-color: var(--navy-400);
            box-shadow: 0 8px 22px rgba(74, 127, 193, 0.18), 0 0 0 1px rgba(74, 127, 193, 0.2);
        }

        .role-option--admin label {
            background: linear-gradient(165deg, var(--navy-100) 0%, var(--navy-50) 100%);
            border-color: rgba(17, 34, 64, 0.55);
        }
        .role-option--admin .role-option-icon { color: var(--navy-800); }
        .role-option--admin input:checked + label {
            border-color: var(--navy-800);
            box-shadow: 0 8px 22px rgba(11, 22, 40, 0.25), 0 0 0 1px rgba(232, 160, 32, 0.35);
        }

        .role-option-icon {
            display: flex;
            align-items: center;
            justify-content: center;
        }
        .role-option-icon svg {
            width: 1.05rem;
            height: 1.05rem;
            stroke-width: 2;
        }
        .role-option input:checked + label .role-option-icon { color: var(--navy-900); }
        .role-option--maint input:checked + label .role-option-icon { color: var(--success); }
        .role-option--driver input:checked + label .role-option-icon { color: var(--navy-900); }
        .role-option-name { font-size: 0.58rem; font-weight: 700; color: var(--navy-900); line-height: 1.2; }
        .role-option-desc { display: none; }

        .password-strength { margin-top: 3px; }
        .strength-bar { height: 2px; border-radius: 2px; background: var(--grey-100); overflow: hidden; margin-bottom: 2px; }
        .strength-fill { height: 100%; width: 0; border-radius: 2px; transition: width 0.3s, background 0.3s; }
        .strength-label { font-size: 0.62rem; color: var(--grey-400); }

        .terms-row {
            display: flex;
            align-items: flex-start;
            gap: 6px;
            margin-bottom: 0.45rem;
            margin-top: 0;
        }
        .terms-row input[type="checkbox"] { margin-top: 2px; flex-shrink: 0; accent-color: var(--navy-800); transform: scale(0.9); }
        .terms-row label { font-size: 0.68rem; color: var(--grey-600); line-height: 1.35; }
        .terms-row label a { color: var(--navy-500); font-weight: 500; }

        /* Narrow CTA like landing, centered */
        .reg-submit-wrap {
            display: flex;
            justify-content: center;
            width: 100%;
            margin-top: 0.15rem;
        }
        #frmRegister .btn.btn-accent {
            width: auto;
            max-width: min(100%, 220px);
            min-width: 160px;
            margin-left: auto;
            margin-right: auto;
            justify-content: center;
            border: none !important;
            padding: 0.5rem 1.5rem;
            font-size: 0.875rem;
            font-weight: 600;
            box-shadow: 0 12px 32px rgba(11, 22, 40, 0.35), 0 4px 12px rgba(0, 0, 0, 0.12);
        }
        #frmRegister .btn.btn-accent:hover {
            box-shadow: 0 16px 40px rgba(11, 22, 40, 0.42), 0 6px 16px rgba(0, 0, 0, 0.15);
        }
        #frmRegister .btn.btn-accent:active {
            transform: translateY(0);
            box-shadow: 0 8px 24px rgba(11, 22, 40, 0.3), 0 2px 8px rgba(0, 0, 0, 0.1);
        }

        .reg-footer {
            text-align: center;
            margin-top: 0.4rem;
            font-size: 0.72rem;
            color: var(--grey-500);
        }
        .reg-footer a {
            color: var(--navy-500);
            font-weight: 600;
            text-decoration: none;
        }
        .reg-footer a:hover { text-decoration: underline; }

        .error-banner {
            background: #fef2f2;
            border: 1px solid #fca5a5;
            border-radius: var(--radius-lg);
            padding: 0.4rem 0.65rem;
            font-size: 0.75rem;
            color: var(--danger);
            margin-bottom: 0.45rem;
            display: block;
        }

        #frmRegister .form-error {
            font-size: 0.65rem;
        }

        @media (max-width: 700px) {
            html, body {
                height: 100%;
                max-height: 100dvh;
            }

            .reg-back {
                top: max(0.65rem, env(safe-area-inset-top, 0px));
                left: max(0.65rem, env(safe-area-inset-left, 0px));
                width: 44px;
                height: 44px;
            }
            .reg-back i,
            .reg-back svg {
                width: 20px;
                height: 20px;
            }

            /* Center form on screen; back button floats over page background */
            .reg-content {
                align-items: center;
                justify-content: center;
                padding-top: max(0.75rem, env(safe-area-inset-top, 0px));
                padding-left: max(0.75rem, env(safe-area-inset-left, 0px));
                padding-right: max(0.75rem, env(safe-area-inset-right, 0px));
                padding-bottom: max(0.75rem, env(safe-area-inset-bottom, 0px));
            }

            .reg-card {
                width: 100%;
                max-width: min(100%, 520px);
                margin-left: auto;
                margin-right: auto;
                max-height: calc(100dvh - 1.5rem - env(safe-area-inset-top, 0px) - env(safe-area-inset-bottom, 0px));
            }

            /* Mobile: two fields per row */
            .form-row,
            .form-row--3 {
                grid-template-columns: 1fr 1fr;
                gap: 0.4rem 0.45rem;
            }

            .role-selector {
                grid-template-columns: repeat(3, 1fr);
            }

            .reg-steps-labels .reg-step-lbl {
                font-size: 0.52rem;
                letter-spacing: 0.08em;
            }

            .reg-step-node {
                width: 28px;
                height: 28px;
                font-size: 0.72rem;
            }

            #frmRegister .form-group input,
            #frmRegister .form-group select {
                font-size: 0.78rem;
                padding: 0.42rem 0.65rem;
            }
            #frmRegister .password-input-wrap input {
                padding-right: 2.35rem;
            }
            .password-toggle {
                width: 28px;
                height: 28px;
                right: 0.35rem;
            }
            .password-toggle svg {
                width: 16px;
                height: 16px;
            }

            /* One step visible at a time on mobile */
            .reg-form-step {
                display: none;
            }
            .reg-form-step.reg-form-step--active {
                display: block;
            }
            .reg-card-body {
                overflow-y: auto;
            }

            .reg-step-actions {
                display: flex;
                align-items: center;
                gap: 0.5rem;
                margin-top: 0.65rem;
                padding-top: 0.5rem;
                border-top: 1px solid var(--grey-100);
            }
            .reg-step-actions .btn {
                flex: 1 1 auto;
                justify-content: center;
                padding: 0.48rem 0.85rem;
                font-size: 0.82rem;
                border-radius: var(--radius-2xl);
            }
            .reg-step-actions .reg-step-next {
                flex: 1.2 1 auto;
            }
            .reg-step-actions.is-first-step .reg-step-prev {
                display: none;
            }
            .reg-step-actions.is-last-step .reg-step-next {
                display: none;
            }

            /* Submit lives in step 3 - hide duplicate nav on last step optional */
            .reg-form-step[data-reg-panel="2"] .reg-submit-wrap {
                margin-top: 0.35rem;
            }
        }
        @media (max-width: 520px) {
            .role-selector {
                grid-template-columns: repeat(2, 1fr);
            }
            .reg-card-title {
                font-size: 0.98rem;
            }
            .reg-card-sub {
                font-size: 0.68rem;
            }
        }
        @media (max-width: 480px) {
            .reg-card-body {
                padding: 0.5rem 0.55rem 0.55rem;
            }
            .reg-card-header {
                padding: 0.55rem 0.65rem 0.45rem;
            }
            .form-row,
            .form-row--3 {
                gap: 0.32rem 0.35rem;
            }
            #frmRegister .form-group {
                margin-bottom: 0.32rem;
            }
            #frmRegister .form-group label {
                font-size: 0.56rem;
            }
            #frmRegister .form-group input,
            #frmRegister .form-group select {
                font-size: 0.72rem;
                padding: 0.38rem 0.55rem;
            }
            #frmRegister .password-input-wrap input {
                padding-right: 2.15rem;
            }
            .role-option-name {
                font-size: 0.54rem;
            }
            .role-option-icon svg {
                width: 0.95rem;
                height: 0.95rem;
            }
            .terms-row label {
                font-size: 0.62rem;
            }
        }
        @media (max-height: 720px) {
            .reg-card-header { padding: 0.5rem 0.85rem 0.45rem; }
            #frmRegister .form-group input,
            #frmRegister .form-group select {
                padding: 0.38rem 0.75rem;
                font-size: 0.78rem;
            }
        }
        /* Sprint 3 - student verification feedback */
        .success-banner {
            background: #f0fdf4;
            border: 1px solid #86efac;
            border-radius: var(--radius-lg);
            padding: 0.4rem 0.65rem;
            font-size: 0.75rem;
            color: #166534;
            margin-bottom: 0.45rem;
            display: block;
        }
    </style>
</head>
<body>
    <a href="Default.aspx" class="reg-back" aria-label="Back to home"><i data-lucide="arrow-left"></i></a>

<form id="frmRegister" runat="server">

    <div class="reg-page">

        <!-- MAIN -->
        <div class="reg-content">
            <div class="reg-card">

                <div class="reg-card-header">
                    <h1 class="reg-card-title">Create your account</h1>
                    <p class="reg-card-sub">New account - Forte Bus Depot management system</p>
                    <nav class="reg-steps" id="regStepsNav" aria-label="Registration steps">
                        <div class="reg-steps-track">
                            <div class="reg-step-wrap reg-step-wrap--active" data-reg-step="0">
                                <div class="reg-step-node"><span class="reg-step-num">1</span><span class="reg-step-check" aria-hidden="true">v</span></div>
                            </div>
                            <div class="reg-step-line" aria-hidden="true"></div>
                            <div class="reg-step-wrap" data-reg-step="1">
                                <div class="reg-step-node"><span class="reg-step-num">2</span><span class="reg-step-check" aria-hidden="true">v</span></div>
                            </div>
                            <div class="reg-step-line" aria-hidden="true"></div>
                            <div class="reg-step-wrap" data-reg-step="2">
                                <div class="reg-step-node"><span class="reg-step-num">3</span><span class="reg-step-check" aria-hidden="true">v</span></div>
                            </div>
                        </div>
                        <div class="reg-steps-labels">
                            <span class="reg-step-lbl" data-reg-step="0">Details</span>
                            <span class="reg-step-lbl" data-reg-step="1">Security</span>
                            <span class="reg-step-lbl" data-reg-step="2">Confirm</span>
                        </div>
                    </nav>
                </div>

                <div class="reg-card-body">

                    <!-- Server-side error -->
                    <asp:Label ID="lblError" runat="server" CssClass="error-banner" Visible="false" />

                    <div class="reg-form-step reg-form-step--active" data-reg-panel="0">
                    <div class="form-section-title" data-reg-step="0">
                        <span class="form-section-kicker" aria-hidden="true">1</span>
                        <span class="form-section-heading">Your details</span>
                    </div>

                    <%-- Sprint 3: the student email is the only identity field. The
                         system reads the name, surname and student number from the
                         student database (StudentRegistry); see txtEmail_TextChanged. --%>
                    <div class="form-row">
                        <div class="form-group">
                            <label for="txtEmail">Student Email</label>
                            <asp:TextBox ID="txtEmail" runat="server" TextMode="Email"
                                placeholder="studentnumber@ufh.ac.za" ClientIDMode="Static"
                                AutoPostBack="true" OnTextChanged="txtEmail_TextChanged" />
                            <asp:RequiredFieldValidator ID="rfvEmail" runat="server"
                                ControlToValidate="txtEmail"
                                ErrorMessage="Student email required."
                                CssClass="form-error" Display="Dynamic" />
                            <asp:RegularExpressionValidator ID="revEmail" runat="server"
                                ControlToValidate="txtEmail"
                                ValidationExpression="^[^@\s]+@[^@\s]+\.[^@\s]+$"
                                ErrorMessage="Invalid email."
                                CssClass="form-error" Display="Dynamic" />
                        </div>
                        <div class="form-group">
                            <label for="txtPhone">Phone</label>
                            <asp:TextBox ID="txtPhone" runat="server" TextMode="Phone"
                                placeholder="071 234 5678" ClientIDMode="Static" />
                        </div>
                    </div>
                    </div><!-- /step 0 -->

                    <div class="reg-form-step" data-reg-panel="1">
                    <div class="form-section-title spaced" data-reg-step="1">
                        <span class="form-section-kicker" aria-hidden="true">2</span>
                        <span class="form-section-heading">Security</span>
                    </div>

                    <div class="form-row">
                        <div class="form-group">
                            <label for="txtPassword">Password</label>
                            <div class="password-input-wrap">
                                <asp:TextBox ID="txtPassword" runat="server" TextMode="Password"
                                    placeholder="Min. 8 characters" ClientIDMode="Static"
                                    onkeyup="checkStrength(this.value)" />
                                <button type="button" class="password-toggle" data-for="txtPassword"
                                    aria-label="Show password" aria-pressed="false">
                                    <i data-lucide="eye"></i>
                                </button>
                            </div>
                            <asp:RequiredFieldValidator ID="rfvPassword" runat="server"
                                ControlToValidate="txtPassword"
                                ErrorMessage="Password is required."
                                CssClass="form-error" Display="Dynamic" />
                            <asp:RegularExpressionValidator ID="revPassword" runat="server"
                                ControlToValidate="txtPassword"
                                ValidationExpression="^.{8,}$"
                                ErrorMessage="At least 8 characters."
                                CssClass="form-error" Display="Dynamic" />
                            <div class="password-strength">
                                <div class="strength-bar"><div class="strength-fill" id="strengthFill"></div></div>
                                <span class="strength-label" id="strengthLabel">Enter a password</span>
                            </div>
                        </div>
                        <div class="form-group">
                            <label for="txtConfirmPassword">Confirm</label>
                            <div class="password-input-wrap">
                                <asp:TextBox ID="txtConfirmPassword" runat="server" TextMode="Password"
                                    placeholder="Repeat password" ClientIDMode="Static" />
                                <button type="button" class="password-toggle" data-for="txtConfirmPassword"
                                    aria-label="Show password" aria-pressed="false">
                                    <i data-lucide="eye"></i>
                                </button>
                            </div>
                            <asp:RequiredFieldValidator ID="rfvConfirmPassword" runat="server"
                                ControlToValidate="txtConfirmPassword"
                                ErrorMessage="Confirm your password."
                                CssClass="form-error" Display="Dynamic" />
                            <asp:CompareValidator ID="cvPassword" runat="server"
                                ControlToValidate="txtConfirmPassword"
                                ControlToCompare="txtPassword"
                                ErrorMessage="Passwords do not match."
                                CssClass="form-error" Display="Dynamic" />
                        </div>
                    </div>
                    </div><!-- /step 1 -->

                    <div class="reg-form-step" data-reg-panel="2">
                    <%--
                        SPEC 1.3 - REGISTRATION IS PASSENGER-ONLY
                        The role selector (Depot Manager / Bus Driver / Maintenance /
                        Ticketing Staff / Passenger / Administrator radio buttons) has been
                        removed. Self-service sign-up creates a Passenger account and
                        nothing else - the role is a constant in Register.aspx.cs, so the
                        page cannot mint a privileged account even against a forged POST.

                        Staff accounts  -> Manage Users   (UC1)
                        Driver accounts -> Manage Drivers (UC3)
                    --%>
                    <div class="form-section-title spaced" data-reg-step="2">
                        <span class="form-section-kicker" aria-hidden="true">3</span>
                        <span class="form-section-heading">Confirm</span>
                    </div>

                    <div class="reg-role-notice">
                        <strong>Passenger account - Fort Hare students only</strong>
                        <span>
                            Signing up here creates a passenger account for booking and
                            viewing schedules. Only registered University of Fort Hare
                            students may sign up, using their student email. Staff and
                            driver accounts are created by the System Administrator.
                        </span>
                    </div>

                    <!-- TERMS -->
                    <div class="terms-row">
                        <asp:CheckBox ID="chkTerms" runat="server" ClientIDMode="Static" />
                        <label for="chkTerms">
                            I agree to the <a href="#">Terms of Use</a> and <a href="#">Privacy Policy</a>
                            of the Forte Bus Depot management system.
                        </label>
                    </div>

                    <div class="reg-submit-wrap">
                    <asp:Button ID="btnRegister" runat="server" Text="Create Account"
                        CssClass="btn btn-accent" OnClick="btnRegister_Click" />
                    </div>

                    <div class="reg-footer">
                        Already have an account? <a href="Login.aspx">Sign in here</a>
                    </div>
                    </div><!-- /step 2 -->

                    <div class="reg-step-actions is-first-step" id="regStepActions">
                        <button type="button" class="btn reg-step-prev" id="regStepPrev">Back</button>
                        <button type="button" class="btn reg-step-next" id="regStepNext">Next</button>
                    </div>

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

        (function initRegStepper() {
            var MOBILE_MQ = window.matchMedia('(max-width: 700px)');
            var scrollRoot = document.querySelector('.reg-card-body');
            var sections = document.querySelectorAll('.form-section-title[data-reg-step]');
            var panels = document.querySelectorAll('.reg-form-step[data-reg-panel]');
            var wraps = document.querySelectorAll('.reg-step-wrap');
            var lines = document.querySelectorAll('.reg-step-line');
            var stepActions = document.getElementById('regStepActions');
            var btnPrev = document.getElementById('regStepPrev');
            var btnNext = document.getElementById('regStepNext');
            if (!scrollRoot || !sections.length || !wraps.length || !panels.length) return;

            var mobileStep = 0;
            var maxStep = panels.length - 1;

            function applyStepUI(activeIndex) {
                var max = wraps.length - 1;
                if (activeIndex < 0) activeIndex = 0;
                if (activeIndex > max) activeIndex = max;
                for (var i = 0; i < wraps.length; i++) {
                    var w = wraps[i];
                    var on = i === activeIndex;
                    var done = i < activeIndex;
                    w.classList.toggle('reg-step-wrap--active', on);
                    w.classList.toggle('reg-step-wrap--done', done);
                    var node = w.querySelector('.reg-step-node');
                    if (node) {
                        if (on) node.setAttribute('aria-current', 'step');
                        else node.removeAttribute('aria-current');
                    }
                }
                sections.forEach(function (sec) {
                    var n = parseInt(sec.getAttribute('data-reg-step'), 10);
                    sec.classList.toggle('is-section-active', n === activeIndex);
                });
                document.querySelectorAll('.reg-steps-labels .reg-step-lbl').forEach(function (lbl, i) {
                    lbl.classList.toggle('reg-step-lbl--active', i === activeIndex);
                    lbl.classList.toggle('reg-step-lbl--done', i < activeIndex);
                });
                lines.forEach(function (ln, i) {
                    ln.classList.toggle('reg-step-line--filled', activeIndex > i);
                });
            }

            function showMobilePanel(index) {
                mobileStep = index;
                panels.forEach(function (panel) {
                    var n = parseInt(panel.getAttribute('data-reg-panel'), 10);
                    panel.classList.toggle('reg-form-step--active', n === index);
                });
                applyStepUI(index);
                if (stepActions) {
                    stepActions.classList.toggle('is-first-step', index === 0);
                    stepActions.classList.toggle('is-last-step', index === maxStep);
                }
                scrollRoot.scrollTop = 0;
            }

            function validatePanelStep(stepIndex) {
                var panel = document.querySelector('.reg-form-step[data-reg-panel="' + stepIndex + '"]');
                if (!panel) return true;
                var valid = true;

                if (typeof Page_Validators !== 'undefined' && Page_Validators.length) {
                    for (var i = 0; i < Page_Validators.length; i++) {
                        var v = Page_Validators[i];
                        var ctrlId = v.controltovalidate || v.controlToValidate;
                        if (!ctrlId) continue;
                        var ctrl = document.getElementById(ctrlId);
                        if (ctrl && panel.contains(ctrl)) {
                            ValidatorValidate(v);
                            if (v.isvalid === false) valid = false;
                        }
                    }
                } else {
                    panel.querySelectorAll('input, select, textarea').forEach(function (el) {
                        if (el.willValidate && !el.checkValidity()) {
                            el.reportValidity();
                            valid = false;
                        }
                    });
                }
                return valid;
            }

            function isMobileMode() {
                return MOBILE_MQ.matches;
            }

            function computeActiveFromScroll() {
                if (isMobileMode()) return;
                var rootRect = scrollRoot.getBoundingClientRect();
                var anchorY = rootRect.top + Math.min(rootRect.height * 0.2, 64);
                var active = 0;
                sections.forEach(function (sec) {
                    var r = sec.getBoundingClientRect();
                    if (r.top <= anchorY) {
                        var idx = parseInt(sec.getAttribute('data-reg-step'), 10);
                        if (!isNaN(idx)) active = idx;
                    }
                });
                applyStepUI(active);
            }

            function goToStepDesktop(step) {
                var sec = document.querySelector('.form-section-title[data-reg-step="' + step + '"]');
                if (sec) sec.scrollIntoView({ behavior: 'smooth', block: 'start' });
            }

            function bindStepHeaderClick(el) {
                el.style.cursor = 'pointer';
                el.addEventListener('click', function () {
                    var step = parseInt(el.getAttribute('data-reg-step'), 10);
                    if (isNaN(step)) return;
                    if (isMobileMode()) {
                        if (step <= mobileStep) showMobilePanel(step);
                    } else {
                        goToStepDesktop(step);
                    }
                });
            }

            wraps.forEach(function (w) {
                w.setAttribute('role', 'button');
                w.tabIndex = 0;
                bindStepHeaderClick(w);
                w.addEventListener('keydown', function (ev) {
                    if (ev.key === 'Enter' || ev.key === ' ') {
                        ev.preventDefault();
                        w.click();
                    }
                });
            });

            document.querySelectorAll('.reg-steps-labels .reg-step-lbl').forEach(bindStepHeaderClick);

            if (btnNext) {
                btnNext.addEventListener('click', function () {
                    if (!isMobileMode()) return;
                    if (!validatePanelStep(mobileStep)) return;
                    if (mobileStep < maxStep) showMobilePanel(mobileStep + 1);
                });
            }
            if (btnPrev) {
                btnPrev.addEventListener('click', function () {
                    if (!isMobileMode()) return;
                    if (mobileStep > 0) showMobilePanel(mobileStep - 1);
                });
            }

            function syncLayoutMode() {
                if (isMobileMode()) {
                    showMobilePanel(mobileStep);
                } else {
                    panels.forEach(function (p) {
                        p.classList.add('reg-form-step--active');
                    });
                    computeActiveFromScroll();
                }
            }

            scrollRoot.addEventListener('scroll', function () {
                if (!isMobileMode()) requestAnimationFrame(computeActiveFromScroll);
            }, { passive: true });

            MOBILE_MQ.addEventListener('change', syncLayoutMode);
            window.addEventListener('resize', function () {
                requestAnimationFrame(syncLayoutMode);
            });

            syncLayoutMode();
        })();
    });
    function checkStrength(val) {
        var fill  = document.getElementById('strengthFill');
        var label = document.getElementById('strengthLabel');
        if (!fill) return;
        var score = 0;
        if (val.length >= 8)  score++;
        if (/[A-Z]/.test(val)) score++;
        if (/[0-9]/.test(val)) score++;
        if (/[^A-Za-z0-9]/.test(val)) score++;
        var colors = ['#e24b4a','#e8a020','#3b82f6','#1a7a4a'];
        var labels = ['Weak','Fair','Good','Strong'];
        var widths = ['25%','50%','75%','100%'];
        if (val.length === 0) { fill.style.width = '0'; label.textContent = 'Enter a password'; return; }
        var idx = score > 0 ? score - 1 : 0;
        fill.style.width   = widths[idx];
        fill.style.background = colors[idx];
        label.textContent  = labels[idx];
    }
</script>
    <%-- Forte Help: navigation help assistant (rule-based, runs in the browser; no server call) --%>
    <link rel="stylesheet" href="Scripts/helpbot/helpbot.css" />
    <script src="Scripts/helpbot/helpbot-kb.js"></script>
    <script src="Scripts/helpbot/helpbot.js" data-role="guest" data-base="./"></script>
</body>
</html>
