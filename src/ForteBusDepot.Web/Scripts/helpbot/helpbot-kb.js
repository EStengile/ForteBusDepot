/*
 * Forte Help - knowledge base
 * ---------------------------------------------------------------------------
 * The answers the navigation help assistant can give, grouped by actor.
 * Every link points to a page that exists in the solution and that the actor
 * is allowed to open (see AppAuth.CanAccessPath). Links start with "~/" and
 * are resolved against the application root by helpbot.js.
 *
 * Entry fields
 *   q      the question as it is shown on a suggestion chip
 *   keys   words and phrases that should lead to this answer
 *   a      the answer (plain text; the widget escapes it)
 *   steps  optional numbered steps
 *   link   optional { text, url } shown as a button under the answer
 *
 * To add an answer, copy an entry, change it and save. No build step and no
 * database change are needed.
 */
window.ForteHelpKB = {

    /* ------------------------------------------------------------------
     * Visitors who are not signed in (Default, Login and Register pages)
     * ------------------------------------------------------------------ */
    guest: [
        {
            q: "What is this system?",
            keys: ["what is this", "about", "system", "forte", "purpose", "what does it do"],
            a: "The Forte Bus Depot system runs the depot's buses, drivers, routes, schedules, maintenance, fuel and tickets. Passengers use it to view schedules, book tickets and track their bus.",
            link: { text: "Go to the home page", url: "~/Default.aspx" }
        },
        {
            q: "How do I create an account?",
            keys: ["register", "sign up", "signup", "create account", "new account", "join", "account", "student", "fort hare", "not a student"],
            a: "Self-registration is for passengers who are University of Fort Hare students. Register with your Fort Hare student email; if it is not in the student database, the system shows \"You are not a Fort Hare student.\"",
            steps: [
                "Open the Register page.",
                "Enter your Fort Hare student email. The system checks it and identifies you from the student database, so you do not enter your name or student number.",
                "Enter your phone number and a password.",
                "Type the password again in Confirm.",
                "Tick the box to accept the Terms of Use and Privacy Policy.",
                "Select Create Account, then sign in with your email and password."
            ],
            link: { text: "Open Register", url: "~/Register.aspx" }
        },
        {
            q: "How do I sign in?",
            keys: ["sign in", "signin", "log in", "login", "logon", "enter", "access"],
            a: "Sign in with the email address and password on your account. The system then opens the dashboard for your role.",
            steps: [
                "Open the Login page.",
                "Enter your email and password.",
                "Select Sign In."
            ],
            link: { text: "Open Login", url: "~/Login.aspx" }
        },
        {
            q: "I forgot my password",
            keys: ["forgot", "forgotten", "reset password", "lost password", "password", "locked out", "cannot sign in", "cant sign in"],
            a: "There is no self-service password reset. Ask the System Administrator, who can set a new password for you under Manage Users and tell you what it is."
        },
        {
            q: "How do staff get an account?",
            keys: ["staff", "driver account", "employee", "admin account", "maintenance account", "work", "role"],
            a: "Staff cannot register themselves. The System Administrator creates staff accounts under Manage Users, and driver accounts under Manage Drivers, where the licence details are captured."
        },
        {
            q: "Where will I land after signing in?",
            keys: ["dashboard", "after login", "land", "first page", "start page", "home page"],
            a: "Each role has its own starting page: passengers open Home, bus drivers open the Driver Dashboard, maintenance staff open the Maintenance Dashboard, and the System Administrator opens the Admin Dashboard."
        }
    ],

    /* ------------------------------------------------------------------
     * Passenger (Passengers.Master)
     * ------------------------------------------------------------------ */
    passenger: [
        {
            q: "How do I book a ticket?",
            keys: ["book", "booking", "buy", "purchase", "ticket", "reserve", "seat", "fare"],
            a: "You only pick the trip. The seat, the fare and your ticket number are worked out for you.",
            steps: [
                "Open Book a Ticket.",
                "Choose your trip.",
                "Choose how you will pay: card, or cash at the depot counter before the trip.",
                "For card, select Continue to payment, enter your card details and select Pay now. For cash, select Book and hold my seat."
            ],
            link: { text: "Open Book a Ticket", url: "~/PassengerPages/BookTicket.aspx" }
        },
        {
            q: "How do I pay by card?",
            keys: ["pay", "payment", "card", "credit card", "debit card", "visa", "mastercard", "declined", "pay now", "complete payment", "unpaid", "pending"],
            a: "Choose Card when you book, then enter the name on the card, the card number, the expiry date (MM/YY) and the CVV, and select Pay now. Your boarding pass and QR code appear as soon as the payment is approved. If you left before paying, open the ticket from My Tickets and select Complete card payment. Payments are simulated in this prototype, so no money is taken.",
            link: { text: "Open My Tickets", url: "~/PassengerPages/MyTickets.aspx" }
        },
        {
            q: "Where are my tickets?",
            keys: ["my tickets", "tickets", "bookings", "booked", "history", "previous"],
            a: "My Tickets lists every ticket you have booked. Tap a ticket to open its boarding pass.",
            link: { text: "Open My Tickets", url: "~/PassengerPages/MyTickets.aspx" }
        },
        {
            q: "How do I use my boarding pass?",
            keys: ["boarding pass", "pass", "qr", "code", "board", "show driver", "scan"],
            a: "Open the ticket from My Tickets and show the boarding pass to the driver when you board. The driver scans the QR code or types the reference. A pass works once. The QR code appears only after the ticket is paid: by card on the payment screen, or in cash at the depot counter before the trip. Cash cannot be paid on the bus.",
            link: { text: "Open My Tickets", url: "~/PassengerPages/MyTickets.aspx" }
        },
        {
            q: "Where is my bus?",
            keys: ["track", "where is", "location", "map", "live", "position", "late", "arrive"],
            a: "Track My Bus opens on your next trip and shows the bus on a map, with the stops on the route. The map refreshes on its own every ten seconds. The bus only appears once the driver has started the trip.",
            link: { text: "Open Track My Bus", url: "~/PassengerPages/TrackBus.aspx" }
        },
        {
            q: "When do the buses leave?",
            keys: ["schedule", "schedules", "timetable", "times", "departure", "when", "leave", "trip", "trips", "route"],
            a: "View Schedules lists the upcoming departures. You can search by route or bus number.",
            steps: [
                "Open View Schedules.",
                "Type a route name or bus number.",
                "Select Search."
            ],
            link: { text: "Open View Schedules", url: "~/PassengerPages/ViewSchedules.aspx" }
        },
        {
            q: "Are there any delays?",
            keys: ["delay", "delays", "alert", "alerts", "problem", "accident", "breakdown", "news"],
            a: "The Home page shows active delays and alerts, together with route information.",
            link: { text: "Open Home", url: "~/PassengerPages/Home.aspx" }
        },
        {
            q: "How do I contact the depot?",
            keys: ["contact", "support", "complain", "complaint", "message", "help desk", "email", "phone", "call"],
            a: "Contact Depot shows the depot's email address and phone number. Select Email the depot to write from your own email app, or Call the depot to phone. Include your ticket reference if your question is about a booking.",
            link: { text: "Open Contact Depot", url: "~/PassengerPages/Contact.aspx" }
        },
        {
            q: "How do I sign out?",
            keys: ["sign out", "signout", "log out", "logout", "exit", "leave"],
            a: "Select Sign Out at the top of the page. On a phone, open the menu first."
        }
    ],

    /* ------------------------------------------------------------------
     * Bus Driver (BusDriver.Master)
     * ------------------------------------------------------------------ */
    driver: [
        {
            q: "Where is my schedule?",
            keys: ["schedule", "my schedule", "trips", "trip", "today", "upcoming", "assigned", "roster", "history", "completed"],
            a: "My Schedule lists every trip assigned to you. Use the filter to show today's trips, upcoming trips, completed trips or all trips.",
            link: { text: "Open My Schedule", url: "~/BusDriver/MySchedule.aspx" }
        },
        {
            q: "How do I start a trip?",
            keys: ["start", "start trip", "begin", "depart", "pull off", "cannot start", "button"],
            a: "Start trip becomes available at the trip's departure time, not before. Until then the page shows the time it opens. While the trip is running, the bus position is shared so passengers can see it.",
            steps: [
                "Open My Schedule.",
                "Find the trip under Today's Trips.",
                "At the departure time, select Start trip."
            ],
            link: { text: "Open My Schedule", url: "~/BusDriver/MySchedule.aspx" }
        },
        {
            q: "How do I finish a trip?",
            keys: ["complete", "finish", "end", "arrive", "arrived", "done", "close trip"],
            a: "Select Complete trip on My Schedule when you arrive. This stops sharing the bus position and closes the trip for reporting.",
            link: { text: "Open My Schedule", url: "~/BusDriver/MySchedule.aspx" }
        },
        {
            q: "How do I check a passenger's ticket?",
            keys: ["validate", "check", "ticket", "pass", "boarding", "scan", "qr", "reference", "passenger"],
            a: "Validate Ticket checks a boarding pass. Scan the QR code, or type the reference the passenger reads out. Either way gives the same answer.",
            steps: [
                "Open Validate Ticket.",
                "Scan the QR code, or type the reference.",
                "Select Check pass."
            ],
            link: { text: "Open Validate Ticket", url: "~/BusDriver/ValidateTicket.aspx" }
        },
        {
            q: "How do I log fuel?",
            keys: ["fuel", "fill", "diesel", "petrol", "litres", "liters", "refuel", "slip", "receipt", "odometer"],
            a: "Capture the fill from the fuel slip. The bus, date and driver are filled in from your trip. The system checks the fill straight away: a clean fill is Verified, and anything unusual is Flagged for the depot to review. You see the outcome on the same page.",
            steps: [
                "Open Log Fuel.",
                "Choose the trip.",
                "Enter the litres, cost, odometer reading and receipt number.",
                "Select Submit Fuel Fill."
            ],
            link: { text: "Open Log Fuel", url: "~/BusDriver/LogFuel.aspx" }
        },
        {
            q: "Why was my fuel fill flagged?",
            keys: ["flagged", "rejected", "fuel problem", "odometer lower", "wrong", "declined"],
            a: "A fill is flagged when the odometer is not higher than the last reading for the bus, the distance or kilometres per litre is not believable, the price per litre is far from recent prices, or the same receipt or same-day fill was already captured. The System Administrator then approves or rejects it, and a rejection note is shown to you on Log Fuel.",
            link: { text: "Open Log Fuel", url: "~/BusDriver/LogFuel.aspx" }
        },
        {
            q: "How do I report a breakdown or delay?",
            keys: ["report", "issue", "breakdown", "broke", "broken", "delay", "accident", "incident", "problem", "fault"],
            a: "Report Issue sends the problem to the depot. Breakdowns and fuel problems go to Maintenance Staff; delays, accidents and other issues go to the System Administrator.",
            steps: [
                "Open Report Issue.",
                "Choose the trip (optional).",
                "Choose the issue type.",
                "Describe what happened.",
                "Select Submit Report."
            ],
            link: { text: "Open Report Issue", url: "~/BusDriver/ReportIssue.aspx" }
        },
        {
            q: "What happened to my report?",
            keys: ["my reports", "report status", "resolved", "what the depot did", "follow up", "open reports"],
            a: "The list on Report Issue shows each report you filed, its status (Open, In Progress or Resolved) and what the depot did about it.",
            link: { text: "Open Report Issue", url: "~/BusDriver/ReportIssue.aspx" }
        },
        {
            q: "What is on my profile?",
            keys: ["profile", "licence", "license", "address", "details", "expiry", "my profile", "update", "change", "edit"],
            a: "My Profile shows your name, email and phone, and your licence number, licence expiry date, hire date, status and address. The page displays these details; to change your licence details, status or address, ask the System Administrator, who updates them under Manage Drivers.",
            link: { text: "Open My Profile", url: "~/BusDriver/MyProfile.aspx" }
        },
        {
            q: "Why can't I see any trips?",
            keys: ["no trips", "empty", "nothing", "no schedule", "driver record", "missing"],
            a: "Trips only appear once you have a driver record and the System Administrator has assigned you to a trip. If My Profile asks you to complete your details, do that first.",
            link: { text: "Open My Profile", url: "~/BusDriver/MyProfile.aspx" }
        },
        {
            q: "How do I sign out?",
            keys: ["sign out", "signout", "log out", "logout", "exit"],
            a: "Select Sign Out at the bottom of the side menu."
        }
    ],

    /* ------------------------------------------------------------------
     * Maintenance Staff (MaintenanceStaff.Master)
     * ------------------------------------------------------------------ */
    maintenance: [
        {
            q: "How do I inspect a bus?",
            keys: ["inspect", "inspection", "condition", "checklist", "walk around", "walkaround", "roadworthy", "check bus"],
            a: "Bus Condition holds the walk-around inspection. Mark each checklist item Pass, Fail or N/A. The condition rating is worked out from the results, and failed items can open a repair job automatically.",
            steps: [
                "Open Bus Condition.",
                "Select the bus and the inspection date.",
                "Mark every checklist item.",
                "Add general notes if needed.",
                "Select Save Inspection."
            ],
            link: { text: "Open Bus Condition", url: "~/MaintenanceStaffPages/BusCondition.aspx" }
        },
        {
            q: "How do I log a maintenance job?",
            keys: ["maintenance", "job", "repair", "service", "log", "new job", "fix", "work"],
            a: "Bus Maintenance records repair and service jobs. For a routine service, a task checklist is shown, and the description and next service date are filled in for you when left empty.",
            steps: [
                "Open Bus Maintenance.",
                "Select Start a New Job.",
                "Select the bus and the maintenance type.",
                "Enter the description, cost and dates, and set the status.",
                "Select Save Maintenance."
            ],
            link: { text: "Open Bus Maintenance", url: "~/MaintenanceStaffPages/BusMaintenance.aspx" }
        },
        {
            q: "Which services are due?",
            keys: ["due", "overdue", "upcoming", "service schedule", "next service", "late"],
            a: "Service Schedule lists services by due date. Use Showing to filter by upcoming, overdue or completed services.",
            link: { text: "Open Service Schedule", url: "~/MaintenanceStaffPages/ServicesSchedule.aspx" }
        },
        {
            q: "Where is the repair history?",
            keys: ["history", "repair logs", "past", "previous", "records", "log"],
            a: "Repair Logs shows past jobs. Filter by bus and status, then select Filter; Reset clears the filter.",
            link: { text: "Open Repair Logs", url: "~/MaintenanceStaffPages/RepairLogs.aspx" }
        },
        {
            q: "How do I deal with a driver's report?",
            keys: ["driver report", "driver reports", "breakdown", "resolve", "pick up", "reopen", "fault", "reported"],
            a: "Driver Reports lists the mechanical reports (breakdowns and fuel problems) that drivers filed. Select Pick up to mark one In Progress. Select Resolve, write what was done and confirm; the driver reads your note. Select Reopen if the fault comes back.",
            link: { text: "Open Driver Reports", url: "~/MaintenanceStaffPages/DriverReports.aspx" }
        },
        {
            q: "What does the dashboard show?",
            keys: ["dashboard", "overview", "summary", "home", "totals"],
            a: "The Maintenance Dashboard shows the total buses, active maintenance, pending repairs and overdue services, with recent driver reports and upcoming services.",
            link: { text: "Open Dashboard", url: "~/MaintenanceStaffPages/Dashboard.aspx" }
        },
        {
            q: "How do I sign out?",
            keys: ["sign out", "signout", "log out", "logout", "exit"],
            a: "Select Sign Out in the side menu."
        }
    ],

    /* ------------------------------------------------------------------
     * System Administrator (Admin and DepotManager masters)
     * ------------------------------------------------------------------ */
    admin: [
        {
            q: "How do I add a user?",
            keys: ["user", "users", "add user", "create user", "new user", "account", "staff", "role", "deactivate", "password"],
            a: "Manage Users creates staff and passenger accounts. Driver accounts are created under Manage Drivers instead, so the licence details are captured with the account.",
            steps: [
                "Open Manage Users.",
                "Fill in the new user's details and choose the role.",
                "Select Create user."
            ],
            link: { text: "Open Manage Users", url: "~/AdminPages/ManageUsers.aspx" }
        },
        {
            q: "How do I reset a password?",
            keys: ["reset", "reset password", "forgot", "forgotten", "new password", "locked out", "change password"],
            a: "Manage Users can set a new password for any account. The password is saved securely, and the user can sign in with it straight away.",
            steps: [
                "Open Manage Users.",
                "Select Reset password on the user's row.",
                "Type the new password (at least 8 characters) twice.",
                "Select Save new password, then tell the user their new password."
            ],
            link: { text: "Open Manage Users", url: "~/AdminPages/ManageUsers.aspx" }
        },
        {
            q: "How do I add a student?",
            keys: ["student", "students", "add student", "student database", "fort hare", "ufh", "student number", "not a fort hare student", "register student"],
            a: "Only students in the student database can register as passengers. Manage Students adds them, edits their details and deactivates students who have left.",
            steps: [
                "Open Manage Students.",
                "Enter the student number, first name and surname. Leave the email blank to use studentnumber@ufh.ac.za.",
                "Select Add student. The student can now register with that email."
            ],
            link: { text: "Open Manage Students", url: "~/AdminPages/ManageStudents.aspx" }
        },
        {
            q: "How do I add a driver?",
            keys: ["driver", "drivers", "add driver", "register driver", "licence", "license", "complete profile"],
            a: "Manage Drivers creates the driver's account and driver record together. Select EDIT on a driver to change the licence number, expiry date, status or address. Accounts that hold the driver role but have no driver record are listed separately; select Complete Profile to finish them.",
            steps: [
                "Open Manage Drivers.",
                "Enter the account details and the licence number, expiry date, status and address.",
                "Select Register Driver."
            ],
            link: { text: "Open Manage Drivers", url: "~/DepotManager/ManageDrivers.aspx" }
        },
        {
            q: "How do I add a bus?",
            keys: ["bus", "buses", "add bus", "new bus", "fleet", "vehicle", "registration", "capacity", "retire"],
            a: "Manage Buses holds the fleet. A bus that already has trips or records is retired rather than deleted, so its history is kept.",
            steps: [
                "Open Manage Buses.",
                "Select + Add Bus.",
                "Enter the bus number, registration number, capacity, model, year and fuel type.",
                "Select Save Bus."
            ],
            link: { text: "Open Manage Buses", url: "~/DepotManager/ManageBuses.aspx" }
        },
        {
            q: "How do I create a route?",
            keys: ["route", "routes", "new route", "stops", "map", "distance", "location"],
            a: "Manage Routes holds the routes and their stops. You can search for addresses or pick points on the map.",
            steps: [
                "Open Manage Routes.",
                "Select + New Route.",
                "Enter the route name, start and end locations, and any stops.",
                "Select Save Route."
            ],
            link: { text: "Open Manage Routes", url: "~/DepotManager/ManageRoutes.aspx" }
        },
        {
            q: "How do I schedule a trip?",
            keys: ["schedule", "assign", "trip", "trips", "timetable", "repeat", "weekly", "daily", "clash", "double booked", "cancel"],
            a: "Assign Schedules links a bus, a driver and a route to a date and time. The system rejects a trip that clashes with another trip for the same bus or driver, and names the trip it clashes with. A new trip can repeat every day, on weekdays or weekly; clashing dates are skipped and listed.",
            steps: [
                "Open Assign Schedules.",
                "Select + New Schedule.",
                "Choose the bus, driver, route, date, departure and arrival times, and how often it repeats.",
                "Select Save Schedule."
            ],
            link: { text: "Open Assign Schedules", url: "~/DepotManager/AssignSchedules.aspx" }
        },
        {
            q: "How do I sell a ticket at the counter?",
            keys: ["sell", "ticket", "tickets", "counter", "issue ticket", "walk in", "cash"],
            a: "Sell Ticket issues a ticket for a passenger at the counter.",
            steps: [
                "Open Sell Ticket.",
                "Choose the trip and the seat.",
                "Enter the passenger's name and email address (phone is optional).",
                "Choose the payment method.",
                "Select Issue Ticket."
            ],
            link: { text: "Open Sell Ticket", url: "~/TicketingStaffPages/SellTicket.aspx" }
        },
        {
            q: "A passenger booked online and wants to pay cash",
            keys: ["pay cash", "cash", "online booking", "pending", "unpaid", "take payment", "booking reference", "not paid", "cash at depot"],
            a: "Use Take Payment for an Online Booking at the top of Sell Ticket. Type the passenger's ticket reference and select Find booking. If it is not paid yet, collect the fare and select Cash received; the QR code then appears on the passenger's boarding pass.",
            link: { text: "Open Sell Ticket", url: "~/TicketingStaffPages/SellTicket.aspx" }
        },
        {
            q: "Where are the ticket sales?",
            keys: ["sales", "revenue", "sold", "income", "money", "takings", "sales report"],
            a: "Sales Report shows tickets sold, revenue, the average ticket and the best-selling route. Choose a period and select Run Report.",
            link: { text: "Open Sales Report", url: "~/TicketingStaffPages/SalesReport.aspx" }
        },
        {
            q: "Which buses need attention?",
            keys: ["condition", "fleet condition", "inspection", "unroadworthy", "attention", "safety", "checklist"],
            a: "Fleet Condition shows the latest inspection for each bus, worst first. Select View checklist to see the item-by-item results. The Admin Dashboard also has a Needs attention list.",
            link: { text: "Open Fleet Condition", url: "~/AdminPages/FleetCondition.aspx" }
        },
        {
            q: "How do I review fuel fills?",
            keys: ["fuel", "fill", "flagged", "approve", "reject", "efficiency", "km per litre", "diesel"],
            a: "Fuel Reports lists the fills awaiting review. Approve or reject each flagged fill; a rejection needs a note, which the driver sees. The page also shows fuel efficiency by bus and the full fuel history.",
            link: { text: "Open Fuel Reports", url: "~/DepotManager/FuelReports.aspx" }
        },
        {
            q: "How do I run a report?",
            keys: ["report", "reports", "chart", "charts", "export", "csv", "print", "statistics", "utilisation", "performance", "profit", "loss"],
            a: "Reports has eight reports, including fleet utilisation, driver performance, route revenue, fuel efficiency and operating profit. Choose a report and a period; select Export CSV to download the table.",
            link: { text: "Open Reports", url: "~/DepotManager/GenerateReports.aspx" }
        },
        {
            q: "How do I handle driver issue reports?",
            keys: ["issue", "issues", "issue reports", "delay", "accident", "driver report", "resolve", "incident"],
            a: "Issue Reports lists every report drivers filed. You handle delays, accidents and other reports: select Pick up to mark one In Progress, select Resolve and write what was done (the driver reads your note), or select Reopen if it comes back. Breakdowns and fuel problems are shown for information; Maintenance Staff resolve those.",
            link: { text: "Open Issue Reports", url: "~/DepotManager/IssueReports.aspx" }
        },
        {
            q: "Who changed what?",
            keys: ["audit", "log", "logs", "activity", "who changed", "who deleted", "who created", "who did", "deleted", "removed", "changed", "history", "track changes"],
            a: "Audit Logs records system activity: what was done, by whom and when.",
            link: { text: "Open Audit Logs", url: "~/AdminPages/AuditLogs.aspx" }
        },
        {
            q: "How do I change system settings?",
            keys: ["settings", "setting", "configure", "default price", "ticket price", "support email", "system name", "status"],
            a: "Settings holds the system name, support email, contact number, default ticket price and system status. Change the values and select Save Settings.",
            link: { text: "Open Settings", url: "~/MasterPages/Settings.aspx" }
        },
        {
            q: "How do I sign out?",
            keys: ["sign out", "signout", "log out", "logout", "exit"],
            a: "Select the sign-out button at the bottom of the side menu."
        }
    ],

    /* ------------------------------------------------------------------
     * Short replies used by every role
     * ------------------------------------------------------------------ */
    smallTalk: [
        { keys: ["hi", "hello", "hey", "morning", "afternoon", "evening", "molo", "sawubona", "dumela"], a: "Hello! Ask me how to do something in the system, or pick a question below." },
        { keys: ["thanks", "thank you", "thank", "cheers", "enkosi", "ngiyabonga"], a: "You are welcome. Ask again any time." },
        { keys: ["bye", "goodbye", "later"], a: "Goodbye! The help button stays in the corner if you need it." },
        { keys: ["help", "what can you do", "options", "menu", "lost", "confused", "where do i start", "start"], a: "I can explain where things are and how to do them for your role. Pick a question below or type your own." }
    ]
};
