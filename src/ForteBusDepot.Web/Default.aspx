<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Default.aspx.cs" Inherits="ForteBusDepot.Web.Default" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Forte Bus Depot - Fleet &amp; Transit Management System</title>
    <link href="https://fonts.googleapis.com/css2?family=Syne:wght@400;500;600;700;800&family=DM+Sans:ital,opsz,wght@0,9..40,300;0,9..40,400;0,9..40,500;0,9..40,600;1,9..40,300&family=Source+Serif+4:ital,opsz,wght@0,8..60,400;0,8..60,500;1,8..60,400&family=Plus+Jakarta+Sans:wght@500;600;700&display=swap" rel="stylesheet" />
    <link rel="stylesheet" href="Styles/Site.css" />
    <script src="https://unpkg.com/lucide@latest/dist/umd/lucide.js"></script>
    <style>
        .site-nav {
            position: fixed; top: 0; left: 0; right: 0; z-index: 100;
            background: rgba(11, 22, 40, 0.95);
            backdrop-filter: blur(20px);
            border-bottom: 1px solid rgba(255,255,255,0.1);
            height: 70px; display: flex; align-items: center;
            transition: all var(--transition);
        }
        .nav-inner { display: flex; align-items: center; justify-content: space-between; width: 100%; }
        .nav-logo { display: flex; align-items: center; gap: 10px; }
        .nav-logo-mark {
            width: 40px; height: 40px; background: var(--accent);
            border-radius: var(--radius-xl); display: flex; align-items: center; justify-content: center;
            font-family: var(--font-head); font-weight: 800; font-size: 1.1rem; color: var(--navy-900);
            transition: all var(--transition);
            box-shadow: var(--shadow-md);
        }
        .nav-logo:hover .nav-logo-mark {
            transform: scale(1.05);
            box-shadow: var(--shadow-lg);
        }
        .nav-logo-text { font-family: var(--font-head); font-weight: 700; font-size: 1.05rem; color: var(--white); letter-spacing: 0.02em; }
        .nav-logo-text span { color: var(--accent); }
        .nav-links { display: flex; align-items: center; gap: 2rem; }
        .nav-links a { 
            font-size: 0.9rem; color: var(--grey-200); letter-spacing: 0.025em; 
            transition: all var(--transition); padding: 0.5rem 0; position: relative;
            font-weight: 500;
        }
        .nav-links a::after {
            content: ''; position: absolute; bottom: 0; left: 0; width: 0;
            height: 2px; background: var(--accent); transition: width var(--transition);
        }
        .nav-links a:hover { color: var(--white); }
        .nav-links a:hover::after { width: 100%; }
        .nav-actions { display: flex; gap: 0.75rem; align-items: center; }
        .nav-toggle {
            display: none;
            flex-direction: column;
            justify-content: center;
            gap: 5px;
            width: 44px;
            height: 44px;
            padding: 10px;
            border: none;
            border-radius: var(--radius-xl);
            background: rgba(255, 255, 255, 0.08);
            cursor: pointer;
            transition: background var(--transition);
        }
        .nav-toggle:hover {
            background: rgba(255, 255, 255, 0.14);
        }
        .nav-toggle span {
            display: block;
            width: 22px;
            height: 2px;
            background: var(--white);
            border-radius: 2px;
            transition: transform var(--transition), opacity var(--transition);
        }
        .nav-toggle.is-open span:nth-child(1) {
            transform: translateY(7px) rotate(45deg);
        }
        .nav-toggle.is-open span:nth-child(2) {
            opacity: 0;
        }
        .nav-toggle.is-open span:nth-child(3) {
            transform: translateY(-7px) rotate(-45deg);
        }
        .nav-mobile-menu {
            display: none;
            position: fixed;
            top: 70px;
            left: 0;
            right: 0;
            z-index: 99;
            background: rgba(11, 22, 40, 0.98);
            backdrop-filter: blur(20px);
            border-bottom: 1px solid rgba(255, 255, 255, 0.1);
            padding: 1.25rem 1.5rem 1.5rem;
            box-shadow: 0 16px 40px rgba(0, 0, 0, 0.35);
        }
        .nav-mobile-menu.is-open {
            display: block;
        }
        .nav-mobile-links {
            display: flex;
            flex-direction: column;
            gap: 0.25rem;
            margin-bottom: 1.25rem;
        }
        .nav-mobile-links a {
            font-size: 1rem;
            font-weight: 500;
            color: var(--grey-200);
            padding: 0.75rem 0;
            border-bottom: 1px solid rgba(255, 255, 255, 0.06);
            transition: color var(--transition);
        }
        .nav-mobile-links a:hover {
            color: var(--white);
        }
        .nav-mobile-actions {
            display: flex;
            flex-direction: column;
            gap: 0.65rem;
        }
        .nav-mobile-actions .btn {
            justify-content: center;
            width: 100%;
        }

        .hero {
            --hero-stack-gap: 50px;
            --hero-bg-interval: 6s;
            --hero-bg-fade: 1s;
            background: var(--navy-900);
            padding: 180px 0 var(--hero-stack-gap); position: relative; overflow: hidden;
            min-height: 100vh; display: flex; align-items: center;
        }
        .hero-bg {
            position: absolute;
            inset: 0;
            z-index: 0;
            overflow: hidden;
        }
        .hero-bg-slider {
            position: absolute;
            inset: 0;
        }
        .hero-bg-slide {
            position: absolute;
            inset: 0;
            opacity: 0;
            transition: opacity var(--hero-bg-fade) ease-in-out;
            will-change: opacity;
        }
        .hero-bg-slide.is-active {
            opacity: 1;
            z-index: 1;
        }
        .hero-bg-slide img {
            width: 100%;
            height: 100%;
            object-fit: cover;
            object-position: center;
            display: block;
            filter: brightness(1.08) contrast(1.06) saturate(1.05);
        }
        .hero-bg-overlay {
            position: absolute;
            inset: 0;
            z-index: 2;
            pointer-events: none;
            background: linear-gradient(
                135deg,
                rgba(11, 22, 40, 0.52) 0%,
                rgba(17, 35, 61, 0.4) 45%,
                rgba(11, 22, 40, 0.58) 100%
            );
        }
        .hero > .container-8xl {
            position: relative;
            z-index: 4;
            width: 100%;
        }
        .hero::before {
            content: ''; position: absolute; top: -100px; right: -150px;
            width: 800px; height: 800px;
            z-index: 3;
            background: radial-gradient(circle, rgba(46,95,158,0.15) 0%, rgba(232,160,32,0.05) 40%, transparent 70%);
            pointer-events: none; animation: pulse 8s ease-in-out infinite;
        }
        .hero::after {
            content: ''; position: absolute; bottom: -200px; left: -200px;
            width: 600px; height: 600px;
            z-index: 3;
            background: radial-gradient(circle, rgba(232,160,32,0.08) 0%, transparent 60%);
            pointer-events: none; animation: pulse 6s ease-in-out infinite reverse;
        }
        .hero-inner { 
            display: grid; grid-template-columns: 1fr 1fr; gap: 2rem; align-items: center;
            position: relative; z-index: 2;
        }
        .hero-tag {
            display: inline-flex; align-items: center; gap: 6px;
            width: fit-content;
            background: rgba(255, 255, 255, 0.06);
            border: none;
            color: var(--accent);
            font-size: 0.7rem;
            font-weight: 600;
            letter-spacing: 0.08em;
            text-transform: uppercase;
            padding: 6px 12px;
            border-radius: var(--radius-xl);
            margin-bottom: 1.5rem;
            animation: fadeIn 0.6s ease forwards;
            backdrop-filter: blur(12px);
            box-shadow: 0 10px 32px rgba(11, 22, 40, 0.55), 0 4px 12px rgba(0, 0, 0, 0.35);
            transition: all var(--transition);
        }
        .hero-tag:hover {
            transform: translateY(-2px);
            box-shadow: 0 14px 40px rgba(11, 22, 40, 0.6), 0 6px 16px rgba(0, 0, 0, 0.4);
        }
        .hero-tag::before { content: ''; width: 5px; height: 5px; background: var(--accent); border-radius: 50%; flex-shrink: 0; }
        .hero-content {
            display: flex;
            flex-direction: column;
        }
        .hero-content .hero-stats {
            display: none;
        }
        .hero-title {
            font-family: 'Plus Jakarta Sans', var(--font-body), sans-serif;
            font-size: clamp(2.75rem, 5.2vw, 4rem);
            font-weight: 600;
            color: var(--white);
            line-height: 1.18;
            letter-spacing: -0.025em;
            margin-bottom: 1.25rem;
            animation: fadeUp 0.7s ease 0.1s both;
            text-rendering: optimizeLegibility;
            -webkit-font-smoothing: antialiased;
            text-shadow: 0 2px 24px rgba(11, 22, 40, 0.65);
        }
        .hero-title-rotator {
            display: block;
            position: relative;
            min-height: 3.35em;
        }
        .hero-title-slide {
            display: block;
            position: absolute;
            top: 0;
            left: 0;
            width: 100%;
            opacity: 0;
            transform: translateY(18px);
            transition: opacity 0.65s cubic-bezier(0.4, 0, 0.2, 1),
                        transform 0.65s cubic-bezier(0.4, 0, 0.2, 1);
            pointer-events: none;
        }
        .hero-title-slide.is-active {
            position: relative;
            opacity: 1;
            transform: translateY(0);
            pointer-events: auto;
        }
        .hero-title-slide.is-exiting {
            position: absolute;
            opacity: 0;
            transform: translateY(-18px);
        }
        .hero-title-line {
            display: block;
        }
        .hero-title-line + .hero-title-line {
            margin-top: 0.08em;
        }
        .hero-title-accent {
            color: var(--accent);
            font-weight: 700;
        }
        .hero-subtitle {
            font-family: 'Source Serif 4', Georgia, serif;
            font-size: 1.35rem;
            font-weight: 400;
            font-style: italic;
            font-optical-sizing: auto;
            line-height: 1.65;
            letter-spacing: 0.015em;
            margin-bottom: 2rem;
            max-width: 32rem;
            animation: fadeUp 0.7s ease 0.2s both;
            background: linear-gradient(135deg, #ffffff 0%, #fff4d6 45%, var(--accent) 100%);
            -webkit-background-clip: text;
            background-clip: text;
            -webkit-text-fill-color: transparent;
            color: transparent;
        }
        .hero-actions { 
            display: flex;
            gap: 0.75rem;
            align-items: center;
            animation: fadeUp 0.7s ease 0.3s both; 
            margin-bottom: 0;
        }
        .hero-stats-wrap {
            display: flex;
            justify-content: center;
            width: 100%;
            margin-top: var(--hero-stack-gap);
            margin-bottom: 0;
            padding-bottom: 0.5rem;
        }
        .hero-stats {
            display: flex;
            justify-content: center;
            align-items: stretch;
            gap: 0.65rem;
            flex-wrap: wrap;
        }
        .stat-item { 
            backdrop-filter: blur(16px);
            padding: 0.85rem 1.1rem;
            text-align: center;
            border-radius: var(--radius-xl);
            border: none;
            min-width: 7.5rem;
            overflow: visible;
            box-shadow: 0 18px 28px -6px rgba(11, 22, 40, 0.65), 0 10px 16px -4px rgba(0, 0, 0, 0.5);
            opacity: 0;
            transform: translateY(22px);
            transition: opacity 0.95s cubic-bezier(0.22, 1, 0.36, 1),
                        transform 0.95s cubic-bezier(0.22, 1, 0.36, 1),
                        box-shadow var(--transition);
        }
        .stat-item.is-visible {
            opacity: 1;
            transform: translateY(0);
        }
        .stat-item.is-visible:hover {
            transform: translateY(-4px);
        }
        .stat-item--navy {
            background: linear-gradient(135deg, rgba(46, 95, 158, 0.45) 0%, rgba(74, 127, 193, 0.25) 100%);
        }
        .stat-item--navy:hover {
            background: linear-gradient(135deg, rgba(46, 95, 158, 0.55) 0%, rgba(74, 127, 193, 0.35) 100%);
        }
        .stat-item--navy .stat-number { color: var(--navy-100); }
        .stat-item--navy .stat-label { color: rgba(214, 228, 247, 0.85); }
        .stat-item--accent {
            background: linear-gradient(135deg, rgba(232, 160, 32, 0.45) 0%, rgba(212, 145, 26, 0.25) 100%);
        }
        .stat-item--accent:hover {
            background: linear-gradient(135deg, rgba(232, 160, 32, 0.55) 0%, rgba(212, 145, 26, 0.35) 100%);
        }
        .stat-item--accent .stat-number { color: var(--accent-light); }
        .stat-item--accent .stat-label { color: rgba(253, 240, 213, 0.9); }
        .stat-item--success {
            background: linear-gradient(135deg, rgba(26, 122, 74, 0.5) 0%, rgba(26, 122, 74, 0.28) 100%);
        }
        .stat-item--success:hover {
            background: linear-gradient(135deg, rgba(26, 122, 74, 0.6) 0%, rgba(26, 122, 74, 0.38) 100%);
        }
        .stat-item--success .stat-number { color: #6ee7a0; }
        .stat-item--success .stat-label { color: rgba(200, 245, 220, 0.9); }
        .stat-item.is-visible:hover {
            box-shadow: 0 22px 36px -4px rgba(11, 22, 40, 0.72), 0 14px 22px -2px rgba(0, 0, 0, 0.55);
        }
        .stat-number { 
            font-family: var(--font-head);
            font-size: 1.25rem;
            font-weight: 700;
            margin-bottom: 0.2rem;
            letter-spacing: -0.02em;
            line-height: 1.2;
        }
        .stat-label { 
            font-family: var(--font-body);
            font-size: 0.65rem;
            text-transform: uppercase;
            letter-spacing: 0.1em;
            font-weight: 500;
        }

        .hero-visual {
            animation: fadeIn 0.9s ease 0.3s both;
            position: relative;
            display: flex;
            justify-content: center;
            align-items: center;
        }
        .tablet-device {
            position: relative;
            width: 100%;
            max-width: 360px;
            margin: 0 auto;
            transition: transform var(--transition);
        }
        .tablet-device:hover {
            transform: translateY(-6px);
        }
        .tablet-frame {
            position: relative;
            padding: 16px;
            display: flex;
            flex-direction: column;
            align-items: center;
            justify-content: center;
            background: linear-gradient(160deg, #3d3d42 0%, #252528 35%, #141416 100%);
            border-radius: 32px;
            box-shadow:
                0 0 0 1px rgba(255, 255, 255, 0.08),
                0 0 0 3px #1c1c1f,
                0 28px 70px rgba(0, 0, 0, 0.45),
                inset 0 1px 0 rgba(255, 255, 255, 0.12),
                inset 0 -2px 4px rgba(0, 0, 0, 0.3);
        }
        .tablet-btn {
            position: absolute;
            background: linear-gradient(180deg, #5a5a60 0%, #35353a 50%, #2a2a2e 100%);
            border-radius: 2px;
            box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.15), 0 1px 2px rgba(0, 0, 0, 0.4);
            z-index: 2;
        }
        .tablet-btn--power {
            right: -4px;
            top: 22%;
            width: 4px;
            height: 42px;
            border-radius: 0 3px 3px 0;
        }
        .tablet-btn--vol-up {
            right: -4px;
            top: 38%;
            width: 4px;
            height: 28px;
            border-radius: 0 3px 3px 0;
        }
        .tablet-btn--vol-down {
            right: -4px;
            top: 50%;
            width: 4px;
            height: 28px;
            border-radius: 0 3px 3px 0;
        }
        .tablet-screen {
            background: var(--navy-900);
            border-radius: 20px;
            overflow: hidden;
            border: 2px solid #0a0a0c;
            box-shadow: inset 0 0 0 1px rgba(255, 255, 255, 0.04);
            aspect-ratio: 3 / 4.25;
            min-height: 460px;
            width: 100%;
            margin: 0 auto;
            display: flex;
            flex-direction: column;
            align-self: center;
        }
        .tablet-bezel-top {
            display: flex;
            align-items: center;
            justify-content: center;
            padding: 10px 16px 6px;
            background: linear-gradient(180deg, var(--navy-800) 0%, var(--navy-900) 100%);
            position: relative;
        }
        .tablet-camera {
            width: 8px;
            height: 8px;
            background: radial-gradient(circle at 30% 30%, #3a3a42, #0a0a0c 70%);
            border-radius: 50%;
            box-shadow: inset 0 0 2px rgba(0, 0, 0, 0.8), 0 0 0 1px rgba(255, 255, 255, 0.06);
        }
        .tablet-status-bar {
            display: flex;
            align-items: center;
            justify-content: space-between;
            padding: 8px 14px 6px;
            background: var(--navy-800);
            border-bottom: 1px solid rgba(255, 255, 255, 0.06);
            font-size: 0.65rem;
            font-weight: 600;
            color: var(--grey-200);
            letter-spacing: 0.02em;
        }
        .tablet-status-time { font-variant-numeric: tabular-nums; }
        .tablet-status-icons {
            display: flex;
            align-items: center;
            gap: 6px;
            font-size: 0.6rem;
            color: var(--grey-400);
        }
        .tablet-app-header {
            padding: 0.75rem 1rem;
            background: var(--navy-700);
            border-bottom: 1px solid rgba(255, 255, 255, 0.08);
            font-family: var(--font-head);
            font-size: 0.7rem;
            font-weight: 700;
            color: var(--grey-200);
            letter-spacing: 0.08em;
            text-transform: uppercase;
        }
        .tablet-screen-body { padding: 1rem 1.1rem 0.85rem; flex: 1; }
        .tablet-home-bar {
            width: 36%;
            height: 4px;
            background: rgba(255, 255, 255, 0.35);
            border-radius: 4px;
            margin: 10px auto 8px;
        }
        .mock-row {
            display: flex; align-items: center; justify-content: space-between;
            padding: 0.55rem 0; border-bottom: 1px solid rgba(255,255,255,0.06); font-size: 0.72rem;
        }
        .mock-row:last-child { border-bottom: none; }
        .mock-label { color: var(--grey-200); }
        .mock-badge { font-size: 0.72rem; font-weight: 500; padding: 4px 12px; border-radius: var(--radius-xl); }
        .badge-green  { background: rgba(26,122,74,0.25); color: #4ade80; }
        .badge-amber  { background: rgba(232,160,32,0.2); color: var(--accent); }
        .badge-blue   { background: rgba(74,127,193,0.2); color: #93c5fd; }
        .mock-bar-wrap { flex: 1; margin: 0 1rem; background: rgba(255,255,255,0.08); border-radius: 2px; height: 4px; }
        .mock-bar { height: 4px; border-radius: 2px; background: var(--navy-400); }

        .strip { 
            background: linear-gradient(135deg, var(--accent) 0%, #d4911a 100%); 
            padding: 1rem 0; 
            box-shadow: var(--shadow-lg);
            overflow: hidden;
            width: 100%;
        }
        .strip-marquee {
            display: flex;
            width: max-content;
            animation: stripMarquee 28s linear infinite;
        }
        .strip-marquee:hover {
            animation-play-state: paused;
        }
        .strip-track {
            display: flex;
            align-items: center;
            gap: 3rem;
            flex-shrink: 0;
            padding-right: 3rem;
        }
        .strip-item {
            display: inline-flex; align-items: center; gap: 8px; white-space: nowrap;
            font-family: var(--font-head);
            font-size: 0.82rem; font-weight: 700; color: var(--navy-900);
            letter-spacing: 0.06em; text-transform: uppercase;
        }
        .strip-item::before { content: '>'; font-size: 0.6rem; }
        @keyframes stripMarquee {
            0% { transform: translateX(0); }
            100% { transform: translateX(-50%); }
        }
        @media (prefers-reduced-motion: reduce) {
            .strip-marquee { animation: none; }
            .strip { overflow-x: auto; }
            .features-marquee { animation: none; }
            .features-marquee-wrap { overflow-x: auto; }
            .hero-title-slide { transition: none; }
            .hero-title-accent { animation: none; }
            .hero-bg-slide { transition: none; }
            .stat-item {
                opacity: 1;
                transform: none;
                transition: box-shadow var(--transition), transform var(--transition);
            }
        }

        .features { padding: 100px 0; background: var(--off-white); overflow: hidden; }
        .section-header { text-align: center; margin-bottom: 3rem; }
        .section-tag {
            display: inline-block; font-size: 0.75rem; font-weight: 600; color: var(--navy-500);
            letter-spacing: 0.1em; text-transform: uppercase; margin-bottom: 1rem;
            border-bottom: 2px solid var(--navy-500); padding-bottom: 4px;
        }
        .section-title { font-family: var(--font-head); font-size: 2.2rem; font-weight: 700; color: var(--navy-900); line-height: 1.2; margin-bottom: 1rem; }
        .section-title--typewriter {
            min-height: 2.65em;
            margin-bottom: 0.4rem;
        }
        .typewriter-line {
            display: block;
        }
        #features .section-sub {
            margin-top: 0;
            font-family: 'Source Serif 4', Georgia, serif;
            font-style: italic;
            font-weight: 400;
            font-optical-sizing: auto;
            letter-spacing: 0.015em;
            line-height: 1.75;
            font-size: 1.05rem;
            color: var(--grey-600);
        }
        .section-sub { font-size: 1rem; color: var(--grey-600); max-width: 520px; margin: 0 auto; }
        .btn-sign-in {
            background: linear-gradient(145deg, var(--navy-600) 0%, var(--navy-500) 100%);
            color: var(--white);
            border: none;
            font-weight: 600;
            box-shadow: 0 10px 32px rgba(11, 22, 40, 0.55), 0 4px 12px rgba(0, 0, 0, 0.35);
        }
        .btn-sign-in:hover {
            background: linear-gradient(145deg, var(--navy-500) 0%, var(--navy-400) 100%);
            border: none;
            color: var(--white);
            box-shadow: 0 14px 40px rgba(11, 22, 40, 0.6), 0 6px 16px rgba(0, 0, 0, 0.4);
            transform: translateY(-2px);
        }
        .btn-sign-in:active {
            transform: translateY(0);
            box-shadow: 0 8px 24px rgba(11, 22, 40, 0.5), 0 4px 10px rgba(0, 0, 0, 0.3);
        }
        .features-marquee-wrap {
            width: 100vw;
            max-width: 100%;
            margin-left: calc(50% - 50vw);
            overflow: hidden;
            padding: 0.5rem 0 2.5rem;
        }
        .features-marquee {
            display: flex;
            width: max-content;
            animation: featuresMarquee 45s linear infinite;
        }
        .features-marquee:hover {
            animation-play-state: paused;
        }
        .features-track {
            display: flex;
            align-items: stretch;
            gap: 1.25rem;
            flex-shrink: 0;
            padding-right: 1.25rem;
            padding-bottom: 0.5rem;
        }
        @keyframes featuresMarquee {
            0% { transform: translateX(-50%); }
            100% { transform: translateX(0); }
        }
        .feature-card {
            background: linear-gradient(145deg, var(--navy-800) 0%, var(--navy-700) 100%);
            border: none;
            border-radius: var(--radius-2xl);
            padding: 1.35rem 1.5rem;
            transition: transform var(--transition), box-shadow var(--transition);
            position: relative;
            overflow: visible;
            box-shadow: 0 18px 28px -6px rgba(11, 22, 40, 0.65), 0 10px 16px -4px rgba(0, 0, 0, 0.5);
            min-width: 300px;
            max-width: 300px;
            flex-shrink: 0;
        }
        .feature-card:hover {
            transform: translateY(-4px);
            box-shadow: 0 22px 36px -4px rgba(11, 22, 40, 0.72), 0 14px 22px -2px rgba(0, 0, 0, 0.55);
        }
        .feature-icon {
            width: 40px;
            height: 40px;
            background: var(--accent);
            border-radius: 50%;
            display: flex;
            align-items: center;
            justify-content: center;
            margin-bottom: 0.65rem;
            transition: all var(--transition);
            box-shadow: 0 6px 20px rgba(11, 22, 40, 0.45);
        }
        .feature-icon svg {
            width: 18px;
            height: 18px;
            color: var(--navy-900);
        }
        .feature-card:hover .feature-icon {
            transform: scale(1.08);
            box-shadow: 0 8px 24px rgba(11, 22, 40, 0.55);
        }
        .feature-title {
            font-family: var(--font-head);
            font-size: 0.95rem;
            font-weight: 700;
            color: var(--white);
            margin-bottom: 0.35rem;
        }
        .feature-desc {
            font-size: 0.8rem;
            color: var(--grey-200);
            line-height: 1.45;
        }

        .roles { padding: 100px 0; background: var(--navy-900); overflow: hidden; }
        .roles .section-title { color: var(--white); }
        #roles .section-title--typewriter .typewriter-line { color: var(--white); }
        .roles .section-sub   { color: var(--grey-400); }
        .roles .section-tag   { color: var(--accent); border-color: var(--accent); }
        .roles-circle-wrap {
            width: min(100%, 1120px);
            margin: 2.5rem auto 0;
            container-type: inline-size;
            container-name: roles-layout;
            overflow-x: auto;
            -webkit-overflow-scrolling: touch;
        }
        .roles-circle {
            cursor: default;
            --card-spread: clamp(2rem, 5cqi, 3.5rem);
            --role-card-size: 320px;
            --orbit-radius: min(
                calc((100cqi - var(--role-card-size)) / 2),
                calc(var(--role-card-size) + var(--card-spread))
            );
            min-width: calc(var(--orbit-radius) * 2 + var(--role-card-size));
            position: relative;
            width: 100%;
            min-height: calc(var(--orbit-radius) * 2 + var(--role-card-size) + 1rem);
            box-sizing: border-box;
        }
        @supports not (width: 1cqi) {
            .roles-circle-wrap {
                max-width: 1120px;
            }
            .roles-circle {
                --card-spread: 2.5rem;
                --role-card-size: 320px;
                --orbit-radius: min(
                    calc((100% - var(--role-card-size)) / 2),
                    calc(var(--role-card-size) + var(--card-spread))
                );
            }
        }
        @container roles-layout (max-width: 720px) {
            .roles-circle {
                --card-spread: 1.75rem;
            }
        }
        @container roles-layout (max-width: 480px) {
            .roles-circle {
                --card-spread: 1.25rem;
            }
        }

        /* Roles: responsive grid on tablet/mobile (circle layout on desktop) */
        @media (max-width: 900px) {
            .roles .section-title {
                font-size: 1.85rem;
            }
            .roles .section-sub {
                font-size: 0.95rem;
                padding: 0 0.25rem;
            }
            .roles-circle-wrap {
                width: 100%;
                max-width: 100%;
                overflow-x: visible;
                margin-top: 2rem;
            }
            .roles-circle {
                display: grid;
                grid-template-columns: repeat(2, minmax(0, 1fr));
                gap: 1.15rem 0.85rem;
                width: 100%;
                min-width: 0;
                min-height: 0;
                position: relative;
                justify-items: center;
            }
            .roles-circle .role-card {
                position: relative;
                top: auto;
                left: auto;
                width: min(100%, 210px);
                height: auto;
                aspect-ratio: 1;
                max-width: 210px;
                margin: 0;
                padding: 1rem 0.8rem;
                transform: none !important;
            }
            .roles-circle.is-cycling .role-card:not(.is-spotlight) {
                opacity: 0.55;
                filter: saturate(0.7) brightness(0.88);
            }
            .roles-circle .role-card {
                pointer-events: none;
            }
            .roles-circle .role-card.is-spotlight {
                opacity: 1 !important;
                filter: none !important;
                transform: translateY(-10px) scale(1.08) !important;
                box-shadow:
                    0 0 0 3px rgba(232, 160, 32, 0.75),
                    0 0 28px rgba(232, 160, 32, 0.4),
                    0 22px 40px -6px rgba(11, 22, 40, 0.75) !important;
            }
            .roles-circle .role-card.animate-on-scroll,
            .roles-circle .role-card.animate-on-scroll.revealed {
                opacity: 1;
                transform: none !important;
            }
            .role-desc {
                -webkit-line-clamp: 3;
                max-width: 100%;
            }
            .role-perms .perm-tag:nth-child(n+3) {
                display: none;
            }
        }

        @media (max-width: 480px) {
            .roles {
                padding: 72px 0;
            }
            .roles .section-title {
                font-size: 1.55rem;
            }
            .roles-circle {
                grid-template-columns: 1fr;
                gap: 1.25rem;
            }
            .roles-circle .role-card {
                width: min(100%, 300px);
                max-width: 300px;
                padding: 1.1rem 0.95rem;
            }
            .role-avatar {
                width: 52px;
                height: 52px;
                font-size: 0.9rem;
            }
            .role-name {
                font-size: 0.9rem;
            }
            .role-desc {
                font-size: 0.72rem;
                -webkit-line-clamp: 4;
            }
            .role-perms .perm-tag:nth-child(n+3) {
                display: inline-flex;
            }
            .role-perms .perm-tag:nth-child(n+4) {
                display: none;
            }
            .perm-tag {
                font-size: 0.58rem;
                padding: 3px 7px;
            }
        }

        .role-card {
            --orbit-angle: -90deg;
            position: absolute;
            top: 50%;
            left: 50%;
            width: var(--role-card-size);
            height: var(--role-card-size);
            margin: 0;
            padding: 1.15rem 1.05rem;
            background: linear-gradient(145deg, var(--navy-800) 0%, var(--navy-700) 100%);
            border: none;
            border-radius: 50%;
            display: flex;
            flex-direction: column;
            align-items: center;
            justify-content: center;
            text-align: center;
            transition: transform 0.22s ease, box-shadow 0.22s ease, opacity 0.3s ease, filter 0.3s ease;
            overflow: hidden;
            box-shadow: 0 18px 28px -6px rgba(11, 22, 40, 0.65), 0 10px 16px -4px rgba(0, 0, 0, 0.5);
            transform: translate(-50%, -50%) rotate(var(--orbit-angle)) translateY(calc(-1 * var(--orbit-radius))) rotate(calc(-1 * var(--orbit-angle)));
            z-index: 1;
            opacity: 1;
            filter: none;
            pointer-events: none;
            cursor: default;
        }
        .roles-circle.is-cycling .role-card:not(.is-spotlight) {
            opacity: 0.55;
            filter: saturate(0.7) brightness(0.88);
        }
        /* Scroll-reveal must not override orbit positioning (see Site.css .animate-on-scroll) */
        .roles-circle .role-card.animate-on-scroll,
        .roles-circle .role-card.animate-on-scroll.revealed {
            opacity: 1;
            transform: translate(-50%, -50%) rotate(var(--orbit-angle)) translateY(calc(-1 * var(--orbit-radius))) rotate(calc(-1 * var(--orbit-angle)));
        }
        /* Four consolidated actors, spaced 90 degrees apart around the orbit */
        .role-card:nth-child(1) { --orbit-angle: 0deg; }     /* top    */
        .role-card:nth-child(2) { --orbit-angle: 90deg; }    /* right  */
        .role-card:nth-child(3) { --orbit-angle: 180deg; }   /* bottom */
        .role-card:nth-child(4) { --orbit-angle: 270deg; }   /* left   */
        .role-card.is-spotlight {
            z-index: 5;
            opacity: 1 !important;
            filter: none !important;
            box-shadow:
                0 0 0 3px rgba(232, 160, 32, 0.75),
                0 0 32px rgba(232, 160, 32, 0.45),
                0 26px 44px -6px rgba(11, 22, 40, 0.8),
                0 14px 24px -4px rgba(0, 0, 0, 0.55);
            transform: translate(-50%, -50%) rotate(var(--orbit-angle)) translateY(calc(-1 * var(--orbit-radius))) rotate(calc(-1 * var(--orbit-angle))) translateY(-12px) scale(1.1);
        }
        .role-avatar {
            width: clamp(44px, 26%, 60px);
            height: clamp(44px, 26%, 60px);
            border-radius: 50%;
            background: var(--accent);
            display: flex;
            align-items: center;
            justify-content: center;
            font-family: var(--font-head);
            font-weight: 700;
            font-size: clamp(0.75rem, 2vw, 1rem);
            color: var(--navy-900);
            margin-bottom: 0.45rem;
            transition: transform 0.22s ease, box-shadow 0.22s ease;
            box-shadow: 0 6px 20px rgba(11, 22, 40, 0.45);
            flex-shrink: 0;
        }
        .role-card.is-spotlight .role-avatar {
            transform: scale(1.15);
            box-shadow: 0 0 0 2px rgba(255, 255, 255, 0.35), 0 10px 28px rgba(232, 160, 32, 0.5);
        }
        .role-card.is-spotlight .role-name {
            color: var(--accent);
        }
        .role-name {
            font-family: var(--font-head);
            font-weight: 700;
            color: var(--white);
            font-size: clamp(0.75rem, 2vw, 0.95rem);
            margin-bottom: 0.3rem;
            line-height: 1.2;
        }
        .role-desc {
            font-size: clamp(0.62rem, 1.6vw, 0.78rem);
            color: var(--grey-200);
            line-height: 1.45;
            display: -webkit-box;
            -webkit-line-clamp: 3;
            -webkit-box-orient: vertical;
            overflow: hidden;
            max-width: 92%;
        }
        .role-perms {
            margin-top: 0.45rem;
            display: flex;
            flex-wrap: wrap;
            justify-content: center;
            gap: 5px;
            max-width: 95%;
        }
        .perm-tag {
            font-size: clamp(0.54rem, 1.3vw, 0.66rem);
            padding: 3px 8px;
            background: rgba(255, 255, 255, 0.1);
            color: var(--grey-200);
            border-radius: var(--radius-xl);
            transition: all var(--transition);
            border: none;
        }

        .site-footer {
            position: relative;
            background: var(--off-white);
            border-top: none;
            padding: 1.75rem 0 0;
            overflow: hidden;
        }
        .site-footer::before {
            content: '';
            position: absolute;
            top: 0;
            left: 0;
            right: 0;
            height: 4px;
            border-radius: 0 0 2px 2px;
            background: linear-gradient(
                90deg,
                transparent 0%,
                rgba(46, 95, 158, 0.35) 18%,
                rgba(232, 160, 32, 0.88) 50%,
                rgba(46, 95, 158, 0.35) 82%,
                transparent 100%
            );
            box-shadow: 0 1px 2px rgba(46, 95, 158, 0.12);
        }
        .site-footer::after {
            content: '';
            position: absolute;
            bottom: -120px;
            right: -80px;
            width: 360px;
            height: 360px;
            background: radial-gradient(circle, rgba(46, 95, 158, 0.08) 0%, transparent 70%);
            pointer-events: none;
        }
        .footer-main {
            position: relative;
            z-index: 1;
            display: grid;
            grid-template-columns: minmax(0, 1.35fr) repeat(2, minmax(0, 1fr));
            gap: 1.25rem 1.75rem;
            padding-bottom: 1.35rem;
        }
        .footer-brand-block {
            max-width: 22rem;
        }
        .footer-logo {
            display: inline-flex;
            align-items: center;
            gap: 10px;
            margin-bottom: 0.6rem;
            text-decoration: none;
        }
        .footer-logo-mark {
            width: 38px;
            height: 38px;
            background: var(--accent);
            border-radius: var(--radius-xl);
            display: flex;
            align-items: center;
            justify-content: center;
            font-family: var(--font-head);
            font-weight: 800;
            font-size: 1rem;
            color: var(--navy-900);
            box-shadow: 0 8px 24px rgba(232, 160, 32, 0.25);
        }
        .footer-logo-text {
            font-family: var(--font-head);
            font-weight: 700;
            font-size: 1.05rem;
            color: var(--navy-900);
            letter-spacing: 0.02em;
        }
        .footer-logo-text span { color: var(--accent); }
        .footer-tagline {
            font-size: 0.85rem;
            color: var(--grey-600);
            line-height: 1.5;
            margin: 0;
        }
        .footer-col-title {
            font-size: 0.7rem;
            font-weight: 700;
            letter-spacing: 0.14em;
            text-transform: uppercase;
            color: var(--navy-500);
            margin: 0 0 0.6rem;
        }
        .footer-nav {
            list-style: none;
            margin: 0;
            padding: 0;
            display: flex;
            flex-direction: column;
            gap: 0.45rem;
        }
        .footer-nav a {
            font-size: 0.9rem;
            color: var(--grey-600);
            text-decoration: none;
            transition: color 0.2s ease, transform 0.2s ease;
            display: inline-block;
        }
        .footer-nav a:hover { color: var(--navy-900); }
        .footer-bottom {
            position: relative;
            z-index: 1;
            border-top: none;
            padding: 0.85rem 0 1rem;
            display: flex;
            flex-direction: column;
            flex-wrap: wrap;
            align-items: center;
            justify-content: center;
            text-align: center;
            gap: 0.65rem;
            background-image: linear-gradient(
                90deg,
                transparent 8%,
                rgba(46, 95, 158, 0.3) 30%,
                rgba(232, 160, 32, 0.6) 50%,
                rgba(46, 95, 158, 0.3) 70%,
                transparent 92%
            );
            background-size: 100% 3px;
            background-repeat: no-repeat;
            background-position: 0 0;
        }
        .footer-copy {
            font-size: 0.8rem;
            color: var(--grey-600);
            margin: 0;
            text-align: center;
            width: 100%;
        }
        .footer-legal {
            display: flex;
            flex-wrap: wrap;
            justify-content: center;
            gap: 1.25rem;
            width: 100%;
        }
        .footer-legal a {
            font-size: 0.78rem;
            color: var(--grey-600);
            text-decoration: none;
            transition: color 0.2s ease;
        }
        .footer-legal a:hover { color: var(--navy-900); }

        @media (max-width: 1024px) {
            .footer-main {
                grid-template-columns: 1fr 1fr;
                row-gap: 1.25rem;
            }
            .footer-brand-block {
                grid-column: 1 / -1;
                max-width: 28rem;
            }
        }

        /* Enhanced mobile responsiveness */
        @media (max-width: 1200px) {
            .container-8xl { max-width: 1160px; }
            .hero-inner { gap: 1.75rem; }
            .hero-title { font-size: 2.6rem; }
        }
        
        @media (max-width: 1024px) {
            .container-8xl { padding: 0 1.5rem; }
            .hero-title { font-size: 2.35rem; }
            .hero-inner { gap: 1.5rem; }
        }

        @media (max-width: 900px) {
            .hero {
                --hero-stack-gap: 32px;
                min-height: auto;
                align-items: flex-start;
                padding: 120px 0 var(--hero-stack-gap);
            }
            .hero-inner {
                grid-template-columns: 1fr;
                gap: 1.75rem;
            }
            .hero-visual {
                display: flex;
                justify-content: center;
                order: 2;
            }
            .hero-content {
                order: 1;
            }
            .hero-title { font-size: 2.15rem; line-height: 1.2; }
            .hero-subtitle { font-size: 1.15rem; max-width: 100%; }
            .hero-actions {
                justify-content: center;
                width: 100%;
            }
            .hero-actions .btn {
                flex: 0 0 auto;
                width: auto;
                min-width: 0;
            }
            .tablet-device { max-width: min(320px, 88vw); }
            .tablet-screen { min-height: 380px; }
            .hero-stats-wrap .hero-stats {
                display: grid;
                grid-template-columns: repeat(3, 1fr);
                gap: 0.5rem;
                width: 100%;
                flex-wrap: nowrap;
            }
            .hero-stats-wrap .stat-item {
                min-width: 0;
                width: 100%;
            }
            .features { padding: 80px 0; }
            .roles { padding: 80px 0; }
            .site-footer { padding-top: 1.5rem; }
            .footer-main { grid-template-columns: 1fr 1fr; gap: 1.25rem; }
        }

        @media (max-width: 768px) {
            .container { padding: 0 1.5rem; }
            .container-8xl { padding: 0 1.5rem; }
            .site-nav { height: 65px; }
            .nav-links,
            .nav-actions { display: none; }
            .nav-toggle { display: flex; }
            .nav-mobile-menu { top: 65px; }
            .nav-logo-text { font-size: 0.95rem; }
            .nav-logo-mark { width: 36px; height: 36px; font-size: 1rem; }
            .hero {
                --hero-stack-gap: 28px;
                padding: 100px 0 var(--hero-stack-gap);
            }
            .hero-title { font-size: 2rem; }
            .hero-subtitle { font-size: 1.05rem; }
            .hero-actions {
                justify-content: center;
                width: 100%;
            }
            .hero-actions .btn {
                flex: 0 0 auto;
                width: auto;
                min-width: 0;
                max-width: 11rem;
                padding-left: 1.25rem;
                padding-right: 1.25rem;
            }
            .feature-card { min-width: 260px; max-width: 260px; padding: 1.2rem 1.35rem; }
            .stat-label { font-size: 0.58rem; letter-spacing: 0.06em; }
            .stat-number { font-size: 1.05rem; }
            /* Compact footer: brand row, then two link columns */
            .site-footer { padding: 1.1rem 0 0; }
            .site-footer::after {
                width: 220px;
                height: 220px;
                bottom: -60px;
                right: -40px;
            }
            .footer-main {
                grid-template-columns: 1fr 1fr;
                gap: 0.55rem 1.25rem;
                padding-bottom: 0.7rem;
                align-items: start;
            }
            .footer-brand-block {
                grid-column: 1 / -1;
                max-width: 24rem;
                margin: 0 auto;
                text-align: center;
            }
            .footer-logo {
                justify-content: center;
                margin-bottom: 0.3rem;
            }
            .footer-logo-mark {
                width: 34px;
                height: 34px;
                font-size: 0.88rem;
            }
            .footer-logo-text { font-size: 0.95rem; }
            .footer-tagline {
                font-size: 0.76rem;
                line-height: 1.35;
                margin: 0 auto;
                display: -webkit-box;
                -webkit-line-clamp: 2;
                -webkit-box-orient: vertical;
                overflow: hidden;
            }
            .footer-main > div:nth-child(2),
            .footer-main > div:nth-child(3) {
                text-align: left;
            }
            .footer-col-title {
                margin-bottom: 0.32rem;
                font-size: 0.62rem;
            }
            .footer-nav {
                align-items: flex-start;
                gap: 0.28rem;
            }
            .footer-nav a { font-size: 0.82rem; }
            .footer-bottom {
                padding: 0.5rem 0 0.65rem;
                gap: 0.35rem;
            }
            .footer-copy { font-size: 0.74rem; }
            .footer-legal { gap: 0.85rem; }
            .footer-legal a { font-size: 0.7rem; }
        }

        @media (max-width: 480px) {
            .container { padding: 0 1rem; }
            .container-8xl { padding: 0 1rem; }
            .hero {
                --hero-stack-gap: 24px;
                padding: 92px 0 var(--hero-stack-gap);
            }
            .hero-inner { gap: 1.25rem; }
            .hero-title { font-size: 1.75rem; }
            .hero-subtitle { font-size: 0.95rem; }
            .hero-tag { font-size: 0.62rem; padding: 5px 10px; }
            .tablet-device { max-width: min(280px, 92vw); }
            .tablet-screen { min-height: 340px; }
            .hero-stats-wrap .hero-stats { gap: 0.4rem; }
            .hero-stats-wrap .stat-item {
                padding: 0.6rem 0.35rem;
                border-radius: var(--radius-lg);
            }
            .stat-number { font-size: 0.95rem; }
            .stat-label { font-size: 0.5rem; }
            .site-footer { padding-top: 0.85rem; }
            .footer-main {
                gap: 0.45rem 0.85rem;
                padding-bottom: 0.5rem;
            }
            .footer-tagline {
                font-size: 0.7rem;
                line-height: 1.3;
                -webkit-line-clamp: 2;
            }
            .footer-logo-mark {
                width: 32px;
                height: 32px;
            }
            .footer-nav a { font-size: 0.78rem; }
            .footer-bottom { padding: 0.5rem 0 0.55rem; gap: 0.3rem; }
            .footer-copy { font-size: 0.68rem; }
            .footer-legal a { font-size: 0.66rem; }
            .strip-track { gap: 2rem; padding-right: 2rem; }
            .strip-item { font-size: 0.78rem; }
            .nav-mobile-menu { padding: 1rem; }
        }
    </style>
</head>
<body>

    <nav class="site-nav">
        <div class="container-8xl nav-inner">
            <a href="Default.aspx" class="nav-logo">
                <div class="nav-logo-mark">FB</div>
                <span class="nav-logo-text">Forte <span>Depot</span></span>
            </a>
            <div class="nav-links">
                <a href="#features">Features</a>
                <a href="#roles">User Roles</a>
                <a href="#about">About</a>
            </div>
            <div class="nav-actions">
                <a href="Login.aspx" class="btn btn-sign-in">Sign In</a>
                <a href="Register.aspx" class="btn btn-accent">Register</a>
            </div>
            <button type="button" class="nav-toggle" id="navToggle" aria-label="Open menu" aria-expanded="false" aria-controls="navMobileMenu">
                <span></span>
                <span></span>
                <span></span>
            </button>
        </div>
        <div class="nav-mobile-menu" id="navMobileMenu" aria-hidden="true">
            <div class="nav-mobile-links">
                <a href="#features">Features</a>
                <a href="#roles">User Roles</a>
                <a href="#about">About</a>
            </div>
            <div class="nav-mobile-actions">
                <a href="Login.aspx" class="btn btn-sign-in">Sign In</a>
                <a href="Register.aspx" class="btn btn-accent">Register</a>
            </div>
        </div>
    </nav>

    <section class="hero">
        <div class="hero-bg" aria-hidden="true">
            <div class="hero-bg-slider" id="heroBgSlider">
                <div class="hero-bg-slide is-active"><img src="Images/Hero/hero1.jpg" alt="" decoding="async" /></div>
                <div class="hero-bg-slide"><img src="Images/Hero/hero2.jpg" alt="" decoding="async" loading="lazy" /></div>
                <div class="hero-bg-slide"><img src="Images/Hero/hero3.jpg" alt="" decoding="async" loading="lazy" /></div>
                <div class="hero-bg-slide"><img src="Images/Hero/hero4.jpg" alt="" decoding="async" loading="lazy" /></div>
                <div class="hero-bg-slide"><img src="Images/Hero/hero5.jpg" alt="" decoding="async" loading="lazy" /></div>
                <div class="hero-bg-slide"><img src="Images/Hero/hero6.jpg" alt="" decoding="async" loading="lazy" /></div>
                <div class="hero-bg-slide"><img src="Images/Hero/hero8.jpg" alt="" decoding="async" loading="lazy" /></div>
            </div>
            <div class="hero-bg-overlay"></div>
        </div>
        <div class="container-8xl">
            <div class="hero-inner">
                <div class="hero-content">
                    <div class="hero-tag">Forte Bus Depot &amp; Transit Management</div>
                    <h1 class="hero-title" id="heroTitle">
                        <span class="hero-title-rotator" aria-live="polite">
                            <span class="hero-title-slide is-active">
                                <span class="hero-title-line">Smarter Fleet.</span>
                                <span class="hero-title-line"><span class="hero-title-accent">Stronger Operations.</span></span>
                            </span>
                            <span class="hero-title-slide">
                                <span class="hero-title-line">One Platform.</span>
                                <span class="hero-title-line"><span class="hero-title-accent">Every Route Covered.</span></span>
                            </span>
                            <span class="hero-title-slide">
                                <span class="hero-title-line">Real-time Tracking.</span>
                                <span class="hero-title-line"><span class="hero-title-accent">Safer Journeys.</span></span>
                            </span>
                            <span class="hero-title-slide">
                                <span class="hero-title-line">Digital Depot.</span>
                                <span class="hero-title-line"><span class="hero-title-accent">Zero Paperwork.</span></span>
                            </span>
                        </span>
                    </h1>
                    <p class="hero-subtitle">A centralised digital platform for Forte Bus Depot - managing routes, drivers, maintenance, and fuel from a single, secure system.</p>
                    <div class="hero-actions">
                        <a href="Register.aspx" class="btn btn-accent">Get Started</a>
                    </div>
                    <div class="hero-stats">
                        <div class="stat-item stat-item--navy"><div class="stat-number">100%</div><div class="stat-label">Digital Records</div></div>
                        <div class="stat-item stat-item--accent"><div class="stat-number">4</div><div class="stat-label">User Roles</div></div>
                        <div class="stat-item stat-item--success"><div class="stat-number">Real-time</div><div class="stat-label">Fleet Visibility</div></div>
                    </div>
                </div>
                <div class="hero-visual">
                    <div class="tablet-device">
                        <div class="tablet-btn tablet-btn--power" aria-hidden="true"></div>
                        <div class="tablet-btn tablet-btn--vol-up" aria-hidden="true"></div>
                        <div class="tablet-btn tablet-btn--vol-down" aria-hidden="true"></div>
                        <div class="tablet-frame">
                            <div class="tablet-screen">
                                <div class="tablet-bezel-top">
                                    <span class="tablet-camera" aria-hidden="true"></span>
                                </div>
                                <div class="tablet-status-bar">
                                    <span class="tablet-status-time">9:41</span>
                                    <span class="tablet-status-icons">||| Wi-Fi </span>
                                </div>
                                <div class="tablet-app-header">Operations Dashboard</div>
                                <div class="tablet-screen-body">
                            <div class="mock-row"><span class="mock-label">Bus #FBD-012 - Route 4</span><span class="mock-badge badge-green">On Route</span></div>
                            <div class="mock-row"><span class="mock-label">Driver: S. Dlamini</span><span class="mock-badge badge-blue">Active</span></div>
                            <div class="mock-row">
                                <span class="mock-label">Fuel Level</span>
                                <div class="mock-bar-wrap"><div class="mock-bar" style="width:72%"></div></div>
                                <span class="mock-label" style="font-size:0.78rem;color:var(--grey-400)">72%</span>
                            </div>
                            <div class="mock-row"><span class="mock-label">Bus #FBD-007 - Route 2</span><span class="mock-badge badge-amber">Maintenance</span></div>
                            <div class="mock-row"><span class="mock-label">Bus #FBD-019 - Route 7</span><span class="mock-badge badge-green">On Route</span></div>
                            <div class="mock-row">
                                <span class="mock-label">Fuel Level</span>
                                <div class="mock-bar-wrap"><div class="mock-bar" style="width:45%;background:var(--accent)"></div></div>
                                <span class="mock-label" style="font-size:0.7rem;color:var(--grey-400)">45%</span>
                            </div>
                                </div>
                                <div class="tablet-home-bar" aria-hidden="true"></div>
                            </div>
                        </div>
                    </div>
                </div>
            </div>
            <div class="hero-stats-wrap">
                <div class="hero-stats">
                    <div class="stat-item stat-item--navy"><div class="stat-number">100%</div><div class="stat-label">Digital Records</div></div>
                    <div class="stat-item stat-item--accent"><div class="stat-number">4</div><div class="stat-label">User Roles</div></div>
                    <div class="stat-item stat-item--success"><div class="stat-number">Real-time</div><div class="stat-label">Fleet Visibility</div></div>
                </div>
            </div>
        </div>
    </section>

    <div class="strip">
        <div class="strip-marquee" aria-label="Platform capabilities">
            <div class="strip-track">
                <span class="strip-item">Route Scheduling</span>
                <span class="strip-item">Driver Allocation</span>
                <span class="strip-item">Fuel Monitoring</span>
                <span class="strip-item">Maintenance Tracking</span>
                <span class="strip-item">Performance Reports</span>
                <span class="strip-item">Role-Based Access</span>
            </div>
            <div class="strip-track" aria-hidden="true">
                <span class="strip-item">Route Scheduling</span>
                <span class="strip-item">Driver Allocation</span>
                <span class="strip-item">Fuel Monitoring</span>
                <span class="strip-item">Maintenance Tracking</span>
                <span class="strip-item">Performance Reports</span>
                <span class="strip-item">Role-Based Access</span>
            </div>
        </div>
    </div>

    <section class="features" id="features">
        <div class="container-8xl">
            <div class="section-header animate-on-scroll">
                <span class="section-tag">System Features</span>
                <h2 class="section-title section-title--typewriter">
                    <span class="typewriter-line" id="featuresTypewriterLine1"></span>
                    <span class="typewriter-line" id="featuresTypewriterLine2"></span>
                </h2>
                <p class="section-sub">Replacing paper-based processes with an integrated, efficient, and data-driven operational environment.</p>
            </div>
        </div>
        <div class="features-marquee-wrap">
                <div class="features-marquee" aria-label="System features">
                    <div class="features-track">
                <article class="feature-card">
                    <div class="feature-icon">
                        <i data-lucide="map-pin"></i>
                    </div>
                    <h3 class="feature-title">Route Scheduling</h3>
                    <p class="feature-desc">Centralised route creation and driver assignment. Eliminate conflicts and miscommunication with structured scheduling.</p>
                </article>
                <article class="feature-card">
                    <div class="feature-icon">
                        <i data-lucide="user-check"></i>
                    </div>
                    <h3 class="feature-title">Driver Management</h3>
                    <p class="feature-desc">Track route completion, punctuality, and schedule adherence. Support performance reviews with data-driven records.</p>
                </article>
                <article class="feature-card">
                    <div class="feature-icon">
                        <i data-lucide="wrench"></i>
                    </div>
                    <h3 class="feature-title">Maintenance Tracking</h3>
                    <p class="feature-desc">Shift from reactive to preventive maintenance. Automate service reminders and keep full digital vehicle histories.</p>
                </article>
                <article class="feature-card">
                    <div class="feature-icon">
                        <i data-lucide="fuel"></i>
                    </div>
                    <h3 class="feature-title">Fuel Monitoring</h3>
                    <p class="feature-desc">Detailed fuel usage tracking per vehicle and route. Identify inefficiencies and control operational costs.</p>
                </article>
                <article class="feature-card">
                    <div class="feature-icon">
                        <i data-lucide="bar-chart-3"></i>
                    </div>
                    <h3 class="feature-title">Automated Reporting</h3>
                    <p class="feature-desc">Generate route summaries, fuel trends, driver performance metrics, and maintenance schedules on demand.</p>
                </article>
                <article class="feature-card">
                    <div class="feature-icon">
                        <i data-lucide="shield-check"></i>
                    </div>
                    <h3 class="feature-title">Secure Role Access</h3>
                    <p class="feature-desc">Role-based access ensures each user sees only what they need. Managed by the System Administrator.</p>
                </article>
                    </div>
                    <div class="features-track" aria-hidden="true">
                <article class="feature-card">
                    <div class="feature-icon"><i data-lucide="map-pin"></i></div>
                    <h3 class="feature-title">Route Scheduling</h3>
                    <p class="feature-desc">Centralised route creation and driver assignment. Eliminate conflicts and miscommunication with structured scheduling.</p>
                </article>
                <article class="feature-card">
                    <div class="feature-icon"><i data-lucide="user-check"></i></div>
                    <h3 class="feature-title">Driver Management</h3>
                    <p class="feature-desc">Track route completion, punctuality, and schedule adherence. Support performance reviews with data-driven records.</p>
                </article>
                <article class="feature-card">
                    <div class="feature-icon"><i data-lucide="wrench"></i></div>
                    <h3 class="feature-title">Maintenance Tracking</h3>
                    <p class="feature-desc">Shift from reactive to preventive maintenance. Automate service reminders and keep full digital vehicle histories.</p>
                </article>
                <article class="feature-card">
                    <div class="feature-icon"><i data-lucide="fuel"></i></div>
                    <h3 class="feature-title">Fuel Monitoring</h3>
                    <p class="feature-desc">Detailed fuel usage tracking per vehicle and route. Identify inefficiencies and control operational costs.</p>
                </article>
                <article class="feature-card">
                    <div class="feature-icon"><i data-lucide="bar-chart-3"></i></div>
                    <h3 class="feature-title">Automated Reporting</h3>
                    <p class="feature-desc">Generate route summaries, fuel trends, driver performance metrics, and maintenance schedules on demand.</p>
                </article>
                <article class="feature-card">
                    <div class="feature-icon"><i data-lucide="shield-check"></i></div>
                    <h3 class="feature-title">Secure Role Access</h3>
                    <p class="feature-desc">Role-based access ensures each user sees only what they need. Managed by the System Administrator.</p>
                </article>
                    </div>
                </div>
            </div>
    </section>

    <section class="roles" id="roles">
        <div class="container-8xl">
            <div class="section-header animate-on-scroll">
                <span class="section-tag">User Roles</span>
                <h2 class="section-title section-title--typewriter">
                    <span class="typewriter-line" id="rolesTypewriterLine1"></span>
                    <span class="typewriter-line" id="rolesTypewriterLine2"></span>
                </h2>
                <p class="section-sub">Each role has a tailored experience with the access and tools they need.</p>
            </div>
            <div class="roles-circle-wrap">
            <div class="roles-circle" aria-label="User roles">
                <!-- Sprint 1 actor set: Administrator + Depot Manager + Ticketing Staff
                     were consolidated into a single System Administrator actor. -->
                <div class="role-card">
                    <div class="role-avatar">SA</div>
                    <div class="role-name">System Administrator</div>
                    <p class="role-desc">Manage users, buses, drivers and routes, assign schedules, and generate depot reports.</p>
                    <div class="role-perms">
                        <span class="perm-tag">User Accounts</span>
                        <span class="perm-tag">Fleet &amp; Routes</span>
                        <span class="perm-tag">Schedules</span>
                        <span class="perm-tag">Reports</span>
                    </div>
                </div>
                <div class="role-card">
                    <div class="role-avatar">BD</div>
                    <div class="role-name">Bus Driver</div>
                    <p class="role-desc">View daily trip assignments and report issues such as breakdowns or delays.</p>
                    <div class="role-perms">
                        <span class="perm-tag">My Schedule</span>
                        <span class="perm-tag">Trip Reports</span>
                        <span class="perm-tag">Issue Logs</span>
                    </div>
                </div>
                <div class="role-card">
                    <div class="role-avatar">MS</div>
                    <div class="role-name">Maintenance Staff</div>
                    <p class="role-desc">Log maintenance activities, check service queues, and update vehicle records.</p>
                    <div class="role-perms">
                        <span class="perm-tag">Vehicle Records</span>
                        <span class="perm-tag">Service Logs</span>
                        <span class="perm-tag">Reminders</span>
                    </div>
                </div>
                <div class="role-card">
                    <div class="role-avatar">PA</div>
                    <div class="role-name">Passenger</div>
                    <p class="role-desc">Access accurate bus schedules, book tickets, and track buses on their route.</p>
                    <div class="role-perms">
                        <span class="perm-tag">Schedules</span>
                        <span class="perm-tag">Bookings</span>
                        <span class="perm-tag">Bus Tracking</span>
                    </div>
                </div>
            </div>
            </div>
        </div>
    </section>

    <footer class="site-footer" id="about">
        <div class="container-8xl">
            <div class="footer-main">
                <div class="footer-brand-block">
                    <a href="Default.aspx" class="footer-logo">
                        <span class="footer-logo-mark">FB</span>
                        <span class="footer-logo-text">Forte <span>Depot</span></span>
                    </a>
                    <p class="footer-tagline">Fleet and transit management for a smarter, paper-free depot - routes, drivers, maintenance, and fuel in one place.</p>
                </div>
                <div>
                    <h3 class="footer-col-title">Explore</h3>
                    <ul class="footer-nav">
                        <li><a href="#features">Features</a></li>
                        <li><a href="#roles">User Roles</a></li>
                        <li><a href="Default.aspx">Home</a></li>
                    </ul>
                </div>
                <div>
                    <h3 class="footer-col-title">Account</h3>
                    <ul class="footer-nav">
                        <li><a href="Login.aspx">Sign In</a></li>
                        <li><a href="Register.aspx">Register</a></li>
                    </ul>
                </div>
            </div>
            <div class="footer-bottom">
                <p class="footer-copy">&copy; 2026 Forte Bus Depot. C# GEMS Team.</p>
                <div class="footer-legal">
                    <a href="#">Privacy</a>
                    <a href="#">Terms</a>
                </div>
            </div>
        </div>
    </footer>

    <script>
        // Initialize Lucide icons
        lucide.createIcons();

        // Scroll-triggered animations
        const observerOptions = {
            threshold: 0.1,
            rootMargin: '0px 0px -50px 0px'
        };

        const observer = new IntersectionObserver((entries) => {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    entry.target.classList.add('revealed');
                }
            });
        }, observerOptions);

        // Features section typewriter (loops continuously)
        function initFeaturesTypewriter() {
            const line1El = document.getElementById('featuresTypewriterLine1');
            const line2El = document.getElementById('featuresTypewriterLine2');
            const header = document.querySelector('#features .section-header');
            if (!line1El || !line2El || !header) return;

            const lines = ['Everything the depot needs,', 'in one place'];
            const charDelay = 42;
            const deleteDelay = 24;
            const linePause = 280;
            const holdPause = 2200;
            const cyclePause = 600;

            function delay(ms) {
                return new Promise(resolve => setTimeout(resolve, ms));
            }

            async function typeLine(element, text) {
                element.textContent = '';
                for (let i = 0; i < text.length; i++) {
                    element.textContent += text.charAt(i);
                    await delay(charDelay);
                }
            }

            async function deleteLine(element) {
                while (element.textContent.length > 0) {
                    element.textContent = element.textContent.slice(0, -1);
                    await delay(deleteDelay);
                }
            }

            async function runTypewriterLoop() {
                while (true) {
                    line1El.textContent = '';
                    line2El.textContent = '';
                    await typeLine(line1El, lines[0]);
                    await delay(linePause);
                    await typeLine(line2El, lines[1]);
                    await delay(holdPause);
                    await deleteLine(line2El);
                    await deleteLine(line1El);
                    await delay(cyclePause);
                }
            }

            if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
                line1El.textContent = lines[0];
                line2El.textContent = lines[1];
                return;
            }

            runTypewriterLoop();
        }

        // Roles section typewriter (loops continuously; mirrors Features)
        function initRolesTypewriter() {
            const line1El = document.getElementById('rolesTypewriterLine1');
            const line2El = document.getElementById('rolesTypewriterLine2');
            const header = document.querySelector('#roles .section-header');
            if (!line1El || !line2El || !header) return;

            const lines = ['Built for every person', 'at the depot'];
            const charDelay = 42;
            const deleteDelay = 24;
            const linePause = 280;
            const holdPause = 2200;
            const cyclePause = 600;

            function delay(ms) {
                return new Promise(resolve => setTimeout(resolve, ms));
            }

            async function typeLine(element, text) {
                element.textContent = '';
                for (let i = 0; i < text.length; i++) {
                    element.textContent += text.charAt(i);
                    await delay(charDelay);
                }
            }

            async function deleteLine(element) {
                while (element.textContent.length > 0) {
                    element.textContent = element.textContent.slice(0, -1);
                    await delay(deleteDelay);
                }
            }

            async function runTypewriterLoop() {
                while (true) {
                    line1El.textContent = '';
                    line2El.textContent = '';
                    await typeLine(line1El, lines[0]);
                    await delay(linePause);
                    await typeLine(line2El, lines[1]);
                    await delay(holdPause);
                    await deleteLine(line2El);
                    await deleteLine(line1El);
                    await delay(cyclePause);
                }
            }

            if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
                line1El.textContent = lines[0];
                line2El.textContent = lines[1];
                return;
            }

            runTypewriterLoop();
        }

        // Hero stats stagger reveal
        function initHeroStatsReveal() {
            const hero = document.querySelector('.hero');
            const stats = document.querySelectorAll('.hero-stats-wrap .stat-item');
            if (!hero || !stats.length) return;

            const staggerMs = 380;
            let hasRevealed = false;

            function revealStats() {
                if (hasRevealed) return;
                hasRevealed = true;

                if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
                    stats.forEach(stat => stat.classList.add('is-visible'));
                    return;
                }

                stats.forEach((stat, index) => {
                    setTimeout(() => stat.classList.add('is-visible'), index * staggerMs);
                });
            }

            const statsObserver = new IntersectionObserver((entries) => {
                entries.forEach(entry => {
                    if (entry.isIntersecting) {
                        revealStats();
                        statsObserver.disconnect();
                    }
                });
            }, { threshold: 0.15, rootMargin: '0px 0px -40px 0px' });

            statsObserver.observe(hero);

            if (hero.getBoundingClientRect().top < window.innerHeight) {
                revealStats();
            }
        }

        // Hero background slideshow (Images/Hero)
        function initHeroBgSlider() {
            const slides = document.querySelectorAll('.hero-bg-slide');
            if (!slides.length) return;

            if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
                slides.forEach((slide, i) => slide.classList.toggle('is-active', i === 0));
                return;
            }

            let current = 0;
            const intervalMs = 6000;

            setInterval(() => {
                slides[current].classList.remove('is-active');
                current = (current + 1) % slides.length;
                slides[current].classList.add('is-active');
            }, intervalMs);
        }

        // Hero title rotator
        function initHeroTitleRotator() {
            const slides = document.querySelectorAll('.hero-title-slide');
            const rotator = document.querySelector('.hero-title-rotator');
            if (!slides.length || !rotator) return;

            if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
                slides.forEach((slide, i) => slide.classList.toggle('is-active', i === 0));
                rotator.style.minHeight = slides[0].offsetHeight + 'px';
                return;
            }

            let current = 0;
            const intervalMs = 4000;
            const transitionMs = 650;
            let timerId = null;

            function setRotatorHeight() {
                const active = rotator.querySelector('.hero-title-slide.is-active');
                if (active) rotator.style.minHeight = active.offsetHeight + 'px';
            }

            function goToSlide(nextIndex) {
                if (nextIndex === current) return;
                const prev = slides[current];
                const next = slides[nextIndex];

                prev.classList.remove('is-active');
                prev.classList.add('is-exiting');

                setTimeout(() => {
                    prev.classList.remove('is-exiting');
                    next.classList.add('is-active');
                    current = nextIndex;
                    setRotatorHeight();
                }, transitionMs);
            }

            function startRotator() {
                if (timerId) clearInterval(timerId);
                timerId = setInterval(() => {
                    goToSlide((current + 1) % slides.length);
                }, intervalMs);
            }

            setRotatorHeight();
            window.addEventListener('resize', setRotatorHeight);
            startRotator();

            rotator.addEventListener('mouseenter', () => clearInterval(timerId));
            rotator.addEventListener('mouseleave', startRotator);
        }

        // Observe all elements with animate-on-scroll class
        // Roles cards: sequential auto-highlight (one at a time, every 4s)
        function initRolesCardSpotlight() {
            const wrap = document.querySelector('.roles-circle');
            const cards = document.querySelectorAll('.roles-circle .role-card');
            if (!wrap || !cards.length) return;

            let current = 0;
            const intervalMs = 4000;
            let timerId = null;

            function applySpotlight() {
                cards.forEach((card, i) => card.classList.toggle('is-spotlight', i === current));
            }

            function startSpotlight() {
                if (timerId) clearInterval(timerId);
                wrap.classList.add('is-cycling');
                applySpotlight();
                timerId = setInterval(() => {
                    current = (current + 1) % cards.length;
                    applySpotlight();
                }, intervalMs);
            }

            if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
                wrap.classList.add('is-cycling');
                cards[0].classList.add('is-spotlight');
                return;
            }

            startSpotlight();
        }

        function initMobileNav() {
            const toggle = document.getElementById('navToggle');
            const menu = document.getElementById('navMobileMenu');
            if (!toggle || !menu) return;

            const mobileLinks = menu.querySelectorAll('a');

            function closeMenu() {
                toggle.classList.remove('is-open');
                menu.classList.remove('is-open');
                toggle.setAttribute('aria-expanded', 'false');
                toggle.setAttribute('aria-label', 'Open menu');
                menu.setAttribute('aria-hidden', 'true');
                document.body.style.overflow = '';
            }

            function openMenu() {
                toggle.classList.add('is-open');
                menu.classList.add('is-open');
                toggle.setAttribute('aria-expanded', 'true');
                toggle.setAttribute('aria-label', 'Close menu');
                menu.setAttribute('aria-hidden', 'false');
                document.body.style.overflow = 'hidden';
            }

            toggle.addEventListener('click', () => {
                if (menu.classList.contains('is-open')) {
                    closeMenu();
                } else {
                    openMenu();
                }
            });

            mobileLinks.forEach(link => {
                link.addEventListener('click', () => closeMenu());
            });

            window.addEventListener('resize', () => {
                if (window.innerWidth > 768 && menu.classList.contains('is-open')) {
                    closeMenu();
                }
            });
        }

        document.addEventListener('DOMContentLoaded', () => {
            initHeroBgSlider();
            initHeroTitleRotator();
            initHeroStatsReveal();
            initFeaturesTypewriter();
            initRolesTypewriter();
            initRolesCardSpotlight();
            initMobileNav();

            const animateElements = document.querySelectorAll('.animate-on-scroll');
            animateElements.forEach(el => observer.observe(el));

            // Enhanced navbar scroll effect
            let lastScrollY = window.scrollY;
            const navbar = document.querySelector('.site-nav');
            
            window.addEventListener('scroll', () => {
                const scrollY = window.scrollY;
                
                if (scrollY > 50) {
                    navbar.style.background = 'rgba(11, 22, 40, 0.98)';
                    navbar.style.backdropFilter = 'blur(25px)';
                    navbar.style.borderBottomColor = 'rgba(255,255,255,0.15)';
                } else {
                    navbar.style.background = 'rgba(11, 22, 40, 0.95)';
                    navbar.style.backdropFilter = 'blur(20px)';
                    navbar.style.borderBottomColor = 'rgba(255,255,255,0.1)';
                }
                
                lastScrollY = scrollY;
            });

            // Smooth scroll for anchor links
            document.querySelectorAll('a[href^="#"]').forEach(anchor => {
                anchor.addEventListener('click', function (e) {
                    e.preventDefault();
                    const target = document.querySelector(this.getAttribute('href'));
                    if (target) {
                        target.scrollIntoView({
                            behavior: 'smooth',
                            block: 'start'
                        });
                    }
                });
            });

            // Add hover effects to buttons
            const buttons = document.querySelectorAll('.btn');
            buttons.forEach(btn => {
                btn.addEventListener('mouseenter', () => {
                    btn.style.transform = 'translateY(-2px)';
                });
                
                btn.addEventListener('mouseleave', () => {
                    btn.style.transform = 'translateY(0)';
                });
            });
        });

        // Respect user's motion preferences
        if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
            document.querySelectorAll('.animate-on-scroll').forEach(el => {
                el.classList.add('revealed');
            });
        }
        
        // Add some additional CSS animations
        const style = document.createElement('style');
        style.textContent = `
            @keyframes slowPulse {
                0%, 100% { opacity: 1; transform: scale(1); }
                50% { opacity: 0.8; transform: scale(1.02); }
            }
            
            .hero::before, .hero::after {
                animation: slowPulse 8s ease-in-out infinite;
            }
            
            .hero::after {
                animation-delay: -4s;
            }
        `;
        document.head.appendChild(style);
    </script>

    <%-- Forte Help: navigation help assistant (rule-based, runs in the browser; no server call) --%>
    <link rel="stylesheet" href="Scripts/helpbot/helpbot.css" />
    <script src="Scripts/helpbot/helpbot-kb.js"></script>
    <script src="Scripts/helpbot/helpbot.js" data-role="guest" data-base="./"></script>
</body>
</html>
