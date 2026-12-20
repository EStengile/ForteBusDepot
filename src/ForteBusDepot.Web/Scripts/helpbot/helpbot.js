/*
 * Forte Help - navigation help assistant
 * ---------------------------------------------------------------------------
 * A rule-based chat widget that answers "how do I ...?" and "where is ...?"
 * questions for the signed-in actor. It runs entirely in the browser: no
 * server call, no API key, no internet connection and no database access.
 *
 * Include it once per master page, after helpbot-kb.js:
 *
 *   <script src="~/Scripts/helpbot/helpbot.js"
 *           data-role="admin | driver | maintenance | passenger | guest"
 *           data-base="<application root, from ResolveUrl("~/")>"></script>
 *
 * The role only chooses which answers are offered. It grants no access:
 * every page is still protected by AppAuth.CanAccessPath on the server.
 */
(function () {
    "use strict";

    var script = document.currentScript;
    var KB = window.ForteHelpKB;
    if (!script || !KB) { return; }

    var ROLE = (script.getAttribute("data-role") || "guest").toLowerCase();
    var BASE = script.getAttribute("data-base") || "/";
    var ENTRIES = KB[ROLE] || KB.guest;
    var STORE_KEY = "forteHelp." + ROLE;
    var MIN_SCORE = 2;          // below this, the question is treated as not understood
    var ROLE_NAMES = {
        admin: "System Administrator", driver: "Bus Driver",
        maintenance: "Maintenance Staff", passenger: "Passenger", guest: "Visitor"
    };

    /* ---------- Text matching ------------------------------------------------ */

    var STOP = ("a an the i me my we our you your is are am be do does did can could how what where when " +
        "which who why to of in on for at it this that there please want need would like get go find " +
        "show tell with and or so if not any some".split(" "));

    // Words people use that mean the same thing as a word in the knowledge base.
    var SYNONYMS = {
        timetable: "schedule", times: "schedule", roster: "schedule",
        tix: "ticket", booking: "book", reserve: "book", buy: "book", purchase: "book",
        petrol: "fuel", diesel: "fuel", refuel: "fuel", litre: "fuel", liter: "fuel",
        logon: "login", signin: "login", password: "login",
        broke: "breakdown", broken: "breakdown", fault: "breakdown",
        vehicle: "bus", coach: "bus", fleet: "bus",
        employee: "user", staff: "user", account: "user",
        license: "licence", repair: "maintenance", service: "maintenance", fix: "maintenance"
    };

    function normalise(text) {
        return (text || "").toLowerCase().replace(/['\u2019]/g, "").replace(/[^a-z0-9\s]/g, " ")
            .replace(/\s+/g, " ").trim();
    }

    function stem(word) {
        if (word.length > 5 && /ing$/.test(word)) { return word.slice(0, -3); }
        if (word.length > 4 && /ed$/.test(word)) { return word.slice(0, -2); }
        if (word.length > 3 && /es$/.test(word) && !/(ses|ues)$/.test(word)) { return word.slice(0, -2); }
        if (word.length > 3 && /s$/.test(word) && !/ss$/.test(word)) { return word.slice(0, -1); }
        return word;
    }

    function tokens(text) {
        return normalise(text).split(" ").filter(function (w) {
            return w && STOP.indexOf(w) === -1;
        }).map(function (w) {
            var s = stem(w);
            return SYNONYMS[w] || SYNONYMS[s] || s;
        });
    }

    // Phrase hits score highest, then single-word hits on the keys, then on the question.
    function score(entry, question) {
        var norm = " " + normalise(question) + " ";
        var qTokens = tokens(question);
        var total = 0;

        (entry.keys || []).forEach(function (key) {
            var k = normalise(key);
            if (k.indexOf(" ") > -1 && norm.indexOf(" " + k + " ") > -1) { total += 4; }
        });

        var keyTokens = [];
        (entry.keys || []).forEach(function (key) { keyTokens = keyTokens.concat(tokens(key)); });
        var titleTokens = tokens(entry.q || "");

        qTokens.forEach(function (t) {
            if (keyTokens.indexOf(t) > -1) { total += 2; }
            else if (titleTokens.indexOf(t) > -1) { total += 1; }
        });
        return total;
    }

    function rank(question) {
        return ENTRIES.map(function (e) { return { entry: e, score: score(e, question) }; })
            .filter(function (r) { return r.score > 0; })
            .sort(function (a, b) { return b.score - a.score; });
    }

    function smallTalk(question) {
        var norm = " " + normalise(question) + " ";
        var words = normalise(question).split(" ");
        if (words.length > 5) { return null; }   // a real question that happens to start with "hi"
        var hit = null;
        (KB.smallTalk || []).some(function (s) {
            return s.keys.some(function (k) {
                if (norm.indexOf(" " + normalise(k) + " ") > -1) { hit = s; return true; }
                return false;
            });
        });
        return hit;
    }

    /* ---------- Helpers -------------------------------------------------------- */

    function resolve(url) {
        if (!url) { return "#"; }
        if (url.indexOf("~/") === 0) { return BASE.replace(/\/?$/, "/") + url.slice(2); }
        return url;
    }

    function el(tag, cls, text) {
        var node = document.createElement(tag);
        if (cls) { node.className = cls; }
        if (text != null) { node.textContent = text; }
        return node;
    }

    function load() {
        try { return JSON.parse(window.sessionStorage.getItem(STORE_KEY)) || null; }
        catch (e) { return null; }
    }

    function save(state) {
        try { window.sessionStorage.setItem(STORE_KEY, JSON.stringify(state)); }
        catch (e) { /* storage unavailable - the chat still works, it just is not kept */ }
    }

    // The answer for the page the user is on, so "what is this page?" works.
    function currentPageEntry() {
        var path = window.location.pathname.toLowerCase();
        var match = null;
        ENTRIES.some(function (e) {
            if (e.link && e.link.url) {
                var page = e.link.url.toLowerCase().split("/").pop();
                if (page && path.slice(-page.length) === page) { match = e; return true; }
            }
            return false;
        });
        return match;
    }

    /* ---------- Widget --------------------------------------------------------- */

    var state = load() || { open: false, log: [] };
    var launcher, panel, logEl, input, chipsEl;

    function build() {
        launcher = el("button", "fh-launcher");
        launcher.type = "button";
        launcher.setAttribute("aria-label", "Open help assistant");
        launcher.setAttribute("aria-expanded", "false");
        launcher.innerHTML =
            '<svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M4 5h16v10H8l-4 4z" ' +
            'fill="none" stroke="currentColor" stroke-width="2" stroke-linejoin="round"/>' +
            '<circle cx="9" cy="10" r="1.2" fill="currentColor"/><circle cx="12" cy="10" r="1.2" fill="currentColor"/>' +
            '<circle cx="15" cy="10" r="1.2" fill="currentColor"/></svg><span>Help</span>';

        panel = el("section", "fh-panel");
        panel.setAttribute("role", "dialog");
        panel.setAttribute("aria-label", "Forte Help");
        panel.hidden = true;

        var head = el("header", "fh-head");
        var titles = el("div", "fh-titles");
        titles.appendChild(el("strong", null, "Forte Help"));
        titles.appendChild(el("span", null, "Navigation help \u00B7 " + (ROLE_NAMES[ROLE] || "Visitor")));
        var reset = el("button", "fh-icon-btn", "\u21BA");
        reset.type = "button";
        reset.title = "Start again";
        reset.setAttribute("aria-label", "Start the conversation again");
        var close = el("button", "fh-icon-btn", "\u00D7");
        close.type = "button";
        close.title = "Close";
        close.setAttribute("aria-label", "Close help assistant");
        head.appendChild(titles);
        head.appendChild(reset);
        head.appendChild(close);

        logEl = el("div", "fh-log");
        logEl.setAttribute("role", "log");
        logEl.setAttribute("aria-live", "polite");

        chipsEl = el("div", "fh-chips");

        var bar = el("div", "fh-bar");
        input = el("input", "fh-input");
        input.type = "text";
        input.maxLength = 200;
        input.placeholder = "Type your question";
        input.setAttribute("aria-label", "Type your question");
        input.setAttribute("autocomplete", "off");
        var send = el("button", "fh-send", "Ask");
        send.type = "button";
        bar.appendChild(input);
        bar.appendChild(send);

        var foot = el("p", "fh-foot", "Answers come from a fixed help guide, not from live data.");

        panel.appendChild(head);
        panel.appendChild(logEl);
        panel.appendChild(chipsEl);
        panel.appendChild(bar);
        panel.appendChild(foot);

        document.body.appendChild(panel);
        document.body.appendChild(launcher);

        launcher.addEventListener("click", function () { toggle(!state.open); });
        close.addEventListener("click", function () { toggle(false); launcher.focus(); });
        reset.addEventListener("click", function () { state.log = []; save(state); greet(); });
        send.addEventListener("click", submit);
        input.addEventListener("keydown", function (e) {
            // Enter must never reach the ASP.NET form and cause a postback.
            if (e.key === "Enter") { e.preventDefault(); e.stopPropagation(); submit(); }
        });
        panel.addEventListener("keydown", function (e) {
            if (e.key === "Escape") { toggle(false); launcher.focus(); }
        });
    }

    function toggle(open) {
        state.open = open;
        panel.hidden = !open;
        launcher.setAttribute("aria-expanded", open ? "true" : "false");
        launcher.classList.toggle("fh-hidden", open);
        save(state);
        if (open) {
            if (!state.log.length) { greet(); }
            logEl.scrollTop = logEl.scrollHeight;
            input.focus();
        }
    }

    /* A message is stored as plain data so it can be redrawn after a postback. */
    function render(msg) {
        var row = el("div", "fh-msg fh-" + msg.from);
        var bubble = el("div", "fh-bubble");
        if (msg.text) { bubble.appendChild(el("p", null, msg.text)); }
        if (msg.steps && msg.steps.length) {
            var ol = el("ol");
            msg.steps.forEach(function (s) { ol.appendChild(el("li", null, s)); });
            bubble.appendChild(ol);
        }
        if (msg.link) {
            var a = el("a", "fh-link", msg.link.text + " \u2192");
            a.href = resolve(msg.link.url);
            bubble.appendChild(a);
        }
        row.appendChild(bubble);
        logEl.appendChild(row);
        logEl.scrollTop = logEl.scrollHeight;
    }

    function say(msg) {
        state.log.push(msg);
        if (state.log.length > 40) { state.log = state.log.slice(-40); }
        save(state);
        render(msg);
    }

    function showChips(list) {
        chipsEl.innerHTML = "";
        list.slice(0, 4).forEach(function (e) {
            var chip = el("button", "fh-chip", e.q);
            chip.type = "button";
            chip.addEventListener("click", function () { ask(e.q, e); });
            chipsEl.appendChild(chip);
        });
    }

    function defaultChips() {
        var here = currentPageEntry();
        var list = ENTRIES.filter(function (e) { return e !== here; });
        showChips(here ? [here].concat(list) : list);
    }

    function greet() {
        logEl.innerHTML = "";
        var here = currentPageEntry();
        var text = "Hi! I can show you where things are and how to do them. Pick a question or type your own.";
        if (here) { text += " You are on the page for: \u201C" + here.q + "\u201D"; }
        say({ from: "bot", text: text });
        defaultChips();
    }

    function answer(entry) {
        say({ from: "bot", text: entry.a, steps: entry.steps, link: entry.link });
    }

    function ask(question, chosen) {
        say({ from: "user", text: question });

        if (chosen) { answer(chosen); defaultChips(); return; }

        var talk = smallTalk(question);
        if (talk) { say({ from: "bot", text: talk.a }); defaultChips(); return; }

        var results = rank(question);
        if (results.length && results[0].score >= MIN_SCORE) {
            answer(results[0].entry);
            // Offer the next-best matches as follow-ups, then the usual questions.
            var others = results.slice(1).filter(function (r) { return r.score >= MIN_SCORE; })
                .map(function (r) { return r.entry; });
            showChips(others.length ? others : ENTRIES.filter(function (e) { return e !== results[0].entry; }));
            return;
        }

        var guesses = results.map(function (r) { return r.entry; });
        say({
            from: "bot",
            text: guesses.length
                ? "I am not sure what you mean. Did you mean one of these?"
                : "Sorry, I do not have an answer for that. Try other words, or pick one of these questions."
        });
        showChips(guesses.length ? guesses : ENTRIES);
    }

    function submit() {
        var q = input.value.trim();
        if (!q) { return; }
        input.value = "";
        ask(q);
    }

    function start() {
        build();
        state.log.forEach(render);
        defaultChips();
        if (state.open) { toggle(true); }
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", start);
    } else {
        start();
    }
})();
