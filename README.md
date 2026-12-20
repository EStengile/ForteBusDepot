# Forte Bus Depot & Transit Management System

[![CI](https://github.com/EStengile/ForteBusDepot/actions/workflows/ci.yml/badge.svg)](https://github.com/EStengile/ForteBusDepot/actions/workflows/ci.yml)

Forte Bus Depot is a web application for running a small bus depot that carries university students between
their residential areas and campus. It covers the whole day of the depot: an administrator plans trips and
assigns buses and drivers, students book seats and get a QR boarding pass, drivers run their trips and scan
passes at the door, and maintenance staff keep the fleet roadworthy.

It started as a university group project and has since been refactored into a cleaner, more secure, tested
codebase (see [Project history](#project-history)).

![Administrator dashboard](docs/screenshots/admin-dashboard.jpg)

## Features

The system has four roles, and each one gets its own portal.

**Passengers** (students)
- Register with a student email, which is checked against the university's student register
- Search the timetable and book a seat; only free seats are ever offered
- Pay by card (simulated gateway) or cash at the depot, then get a QR boarding pass
- Track their bus live on a map, with GPS from the driver's phone or a timetable-based estimate
- See service alerts raised from drivers' issue reports

**Bus drivers**
- Dashboard with the next trip and today's schedule
- Start and complete trips; a trip cannot be started before its departure time
- Scan boarding passes with the phone camera; each pass can be used once
- Log fuel fills against a trip; the system checks every fill and flags anything unusual
- Report breakdowns, delays and accidents, and see how each report was resolved

**Maintenance staff**
- 12-point walk-around inspection; the bus's condition rating is worked out from the results
- A failed inspection can open a repair job automatically
- Routine service checklist that sets the next service date
- Repair logs, service schedule (upcoming and overdue) and driver reports

**System administrator**
- Manage users, drivers, buses, routes (drawn on a map) and the student register
- Assign schedules with clash detection for buses and drivers, including repeating trips
- Sell tickets at the counter, sales report, fuel review, fleet condition and issue reports
- Seven reports with charts, CSV export and print
- Audit log, and a system status switch (Active, Maintenance or Offline)

A built-in help assistant on every page answers "how do I..." questions for the signed-in role.

## Tech stack

| Layer | Technology |
| --- | --- |
| Web front end | ASP.NET Web Forms (.NET Framework 4.7.2), Chart.js, Leaflet with OpenStreetMap |
| Business rules | C# class library (`ForteBusDepot.Core`) targeting .NET Framework 4.7.2 and .NET 8 |
| Data | SQL Server / LocalDB with ADO.NET (parameterised queries) |
| Other | QRCoder for boarding-pass QR codes |
| Tests | xUnit (145 tests) |
| CI | GitHub Actions: unit tests and database scripts on Linux, full solution build on Windows |

## Architecture

```
ForteBusDepot.sln
├── src/
│   ├── ForteBusDepot.Core/          Business rules, with no web or database code
│   │   ├── Access/                  Roles, folder permissions, system status
│   │   ├── Security/                PBKDF2 passwords, login throttling, ticket signing
│   │   ├── Scheduling/              Trip clash rule and repeating trips
│   │   ├── Tickets/                 Seat labels and ticket references
│   │   ├── Payments/                Card checks for the simulated gateway
│   │   ├── Maintenance/             Inspection and service checklists, condition rating
│   │   └── Fuel/                    Fuel-fill checks
│   └── ForteBusDepot.Web/           ASP.NET Web Forms site
│       ├── AdminPages/, DepotManager/, TicketingStaffPages/   System administrator
│       ├── BusDriver/                Driver portal
│       ├── MaintenanceStaffPages/    Maintenance portal
│       ├── PassengerPages/           Passenger portal
│       ├── MasterPages/              One layout per portal
│       ├── Handlers/TripTracking.ashx   JSON endpoint for the live map
│       ├── AppAuth.cs, Global.asax.cs   Sign-in and authorisation
│       └── *Service.cs               Shared database helpers (tickets, settings, reports)
├── tests/ForteBusDepot.Core.Tests/  Unit tests for the core library
├── database/                        Schema, routes and demo data scripts
└── scripts/setup.ps1                One-step local setup
```

Every page request goes through `Global.asax`, which checks the sign-in cookie, the system status and
the role's access to the page's folder before the page runs. The rules that decide these things, and
other business rules such as the trip clash test, the condition rating and the fuel checks, live in
`ForteBusDepot.Core`, where they are unit tested without a web server or database.

### Security

- Passwords are stored as salted PBKDF2-HMAC-SHA256 hashes (100,000 iterations); plain-text passwords are never accepted
- Five wrong passwords lock an email out for 15 minutes, and unknown emails take as long to check as real ones
- Every SQL statement is parameterised
- Each folder of the site is limited to one role, checked on every request; pages that change a record also check that it belongs to the signed-in user
- View state is tied to the signed-in user, which protects every form against cross-site request forgery
- The session must belong to the same user as the sign-in cookie, so a lost or planted session never runs as someone else
- Boarding passes carry an HMAC signature, so a made-up ticket reference cannot pass, and each pass can be used once
- A unique index stops two people booking the same seat at the same moment
- Card numbers and CVVs are never stored; only the brand and last four digits are kept
- Output is HTML-encoded, cookies are HttpOnly and SameSite, and responses send security headers
- The ticket signing key lives in a git-ignored `Web.secrets.config`

## Getting started

### Prerequisites
- Windows with **Visual Studio 2022** and the *ASP.NET and web development* workload
- **SQL Server LocalDB** (installed with Visual Studio) or SQL Server Express
- The **sqlcmd** command-line tool, which comes with SQL Server and recent versions of Visual Studio

### 1. Run the setup script
From the repository folder, in PowerShell:

```powershell
.\scripts\setup.ps1
```

It creates `src/ForteBusDepot.Web/Web.secrets.config` with a random ticket signing key, then builds the
`ForteBusDepotDB` database with the eight routes and two weeks of demo data. For SQL Server Express, run
`.\scripts\setup.ps1 -Server ".\SQLEXPRESS"`. The demo data is dated relative to today, so run the script
again whenever you want fresh trips (it asks before it replaces the database).

<details>
<summary>Setting up by hand instead</summary>

1. Copy `src/ForteBusDepot.Web/Web.secrets.config.example` to `Web.secrets.config` in the same folder and
   set `TicketSigningKey` to a random value of 32 to 64 characters.
2. Run the scripts in order:

   ```powershell
   sqlcmd -S "(localdb)\MSSQLLocalDB" -I -i database\01_schema.sql
   sqlcmd -S "(localdb)\MSSQLLocalDB" -I -i database\02_routes.sql
   sqlcmd -S "(localdb)\MSSQLLocalDB" -I -i database\03_demo_data.sql -v SigningKey="<the same key>"
   ```
</details>

### 2. Run the site
Open `ForteBusDepot.sln` and press **F5**. If Visual Studio says a class library cannot be started,
right-click **ForteBusDepot.Web** in Solution Explorer and choose **Set as Startup Project**.

### 3. Sign in with the demo accounts

| Role | Email | Password |
| --- | --- | --- |
| System administrator | `admin@fortebus.local` | `Demo@1234` |
| Bus driver (has a trip starting soon) | `sipho.ndlovu@fortebus.local` | `Demo@1234` |
| Maintenance staff | `zukile.mpofu@fortebus.local` | `Demo@1234` |
| Passenger | `202401101@ufh.ac.za` | `Demo@1234` |

All demo people, buses and receipts are fictional. To try registration, use one of the student emails that
has no account yet: `202401107@ufh.ac.za` or `202401108@ufh.ac.za`.

To try card payment, use the test card `4111 1111 1111 1111` with any future expiry date and CVV.
`4000 0000 0000 0002` is always declined.

### Running the tests
The core library and its tests are cross-platform:

```bash
dotnet test tests/ForteBusDepot.Core.Tests
```

## Screenshots

| Sign in | Live bus tracking |
| --- | --- |
| ![Sign in](docs/screenshots/sign-in.jpg) | ![Live tracking](docs/screenshots/live-tracking.jpg) |

| Assign schedules | Reports |
| --- | --- |
| ![Assign schedules](docs/screenshots/assign-schedules.jpg) | ![Reports](docs/screenshots/reports.jpg) |

| Driver dashboard | Bus inspection checklist |
| --- | --- |
| ![Driver dashboard](docs/screenshots/driver-dashboard.jpg) | ![Bus inspection](docs/screenshots/bus-inspection.jpg) |

## Project history

Forte Bus Depot was built in 2026 as a group project for the IFS303E module at university, over three
sprints. After the module, I refactored it for my portfolio with the help of an AI coding assistant
(Claude). The refactor:

- Restructured the solution into `src/`, `tests/` and `database/`, fixed misspelled folder, file and namespace names ("Deport", "Maintanance"), and removed nine retired pages, an unused layout and build output
- Moved the business rules into a new `ForteBusDepot.Core` library and added 145 unit tests and CI
- Removed the plain-text password fallback, and seeded demo accounts with real PBKDF2 hashes
- Moved the ticket signing key out of source control into a git-ignored secrets file, with no built-in fallback key
- Added login throttling, protection against cross-site request forgery, a session-to-cookie identity check and security headers
- Fixed HTML-encoding gaps (including map tooltips that showed stop names from an outside geocoding service)
- Added a unique index so the same seat cannot be sold twice at once
- Stopped the registration page from revealing a student's name and number to anyone who typed their email
- Fixed smaller bugs: a trip could be scheduled for earlier the same day, and an administrator could deactivate their own account
- Replaced 16 SQL files (a schema plus sprint-by-sprint patch scripts) with three scripts, tested on SQL Server 2022, and added a one-step setup script

### Team
This was a group project, built by a team of students (the **C# Gems** group) as part of the module.
This repository and the 2026 refactor are maintained by Elethu Stengile ([@EStengile](https://github.com/EStengile)).

## Known limitations

- Card payments are simulated; no payment provider is connected
- Registration does not send a confirmation email, so it trusts that the person typing a student email owns it
- Login throttling is kept in memory, so it resets when the site restarts
- A deactivated user stays signed in until their current sign-in expires (at most an hour of inactivity)

## Roadmap
- Email confirmation for new passenger accounts and self-service password resets
- A real payment provider (card details would still never be stored)
- Remove the `Users.Username` column, which always repeats the email
- Migrate the front end to ASP.NET Core

## Credits
- [Chart.js](https://www.chartjs.org/) (MIT) and [Leaflet](https://leafletjs.com/) (BSD-2-Clause) are included in `Scripts/`
- Map data © [OpenStreetMap](https://www.openstreetmap.org/copyright) contributors
