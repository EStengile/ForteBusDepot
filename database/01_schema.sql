/*
    Forte Bus Depot & Transit Management System - database schema
    SQL Server 2016+ / LocalDB

    Run this first, then 02_routes.sql and 03_demo_data.sql (scripts\setup.ps1 runs all three).
    It is safe to re-run: it drops and recreates the ForteBusDepotDB database.
*/
-- Required for the filtered unique indexes (older sqlcmd turns these off by default).
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

USE master;
GO

IF DB_ID(N'ForteBusDepotDB') IS NOT NULL
BEGIN
    ALTER DATABASE ForteBusDepotDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE ForteBusDepotDB;
END
GO

CREATE DATABASE ForteBusDepotDB;
GO

-- New databases on Express and LocalDB start with AUTO_CLOSE on; keep the database open between requests.
ALTER DATABASE ForteBusDepotDB SET AUTO_CLOSE OFF;
GO

USE ForteBusDepotDB;
GO

-- =========================================
-- TABLE: Roles
-- =========================================
CREATE TABLE Roles (
    RoleID INT IDENTITY(1,1) PRIMARY KEY,
    RoleName VARCHAR(50) NOT NULL
);

-- =========================================
-- TABLE: StudentRegistry
-- Stand-in for the University of Fort Hare student database. Self-registration is accepted only for an active
-- student email listed here. Read-only to passengers.
-- =========================================
CREATE TABLE StudentRegistry (
    StudentNumber VARCHAR(20) NOT NULL PRIMARY KEY,
    FirstName VARCHAR(50) NOT NULL,
    LastName VARCHAR(50) NOT NULL,
    StudentEmail VARCHAR(100) NOT NULL UNIQUE,   -- stored in lower case
    IsActive BIT NOT NULL DEFAULT 1
);

-- =========================================
-- TABLE: Users
-- =========================================
CREATE TABLE Users (
    UserID INT IDENTITY(1,1) PRIMARY KEY,
    FullName VARCHAR(100) NOT NULL,
    Email VARCHAR(100) NOT NULL UNIQUE,
    PhoneNumber VARCHAR(20),
    -- Username always holds the same value as Email (sign-in is by email). It is
    -- kept because older pages still write it; removing it is on the roadmap.
    Username VARCHAR(50) NOT NULL UNIQUE,
    PasswordHash VARCHAR(255) NOT NULL,
    RoleID INT NOT NULL,
    IsActive BIT DEFAULT 1,
    DateCreated DATETIME DEFAULT GETDATE(),
    -- The verified student behind a passenger account. NULL for staff and driver accounts.
    StudentNumber VARCHAR(20) NULL,
    FOREIGN KEY (RoleID) REFERENCES Roles(RoleID),
    FOREIGN KEY (StudentNumber) REFERENCES StudentRegistry(StudentNumber)
);

-- =========================================
-- TABLE: Drivers
-- =========================================
CREATE TABLE Drivers (
    DriverID INT IDENTITY(1,1) PRIMARY KEY,
    UserID INT UNIQUE,
    LicenseNumber VARCHAR(50) NOT NULL,
    LicenseExpiryDate DATE,
    Address VARCHAR(255),
    HireDate DATE,
    Status VARCHAR(50) DEFAULT 'Available',
    FOREIGN KEY (UserID) REFERENCES Users(UserID)
);

-- =========================================
-- TABLE: Buses
-- =========================================
CREATE TABLE Buses (
    BusID INT IDENTITY(1,1) PRIMARY KEY,
    BusNumber VARCHAR(50) NOT NULL UNIQUE,
    RegistrationNumber VARCHAR(50) NOT NULL UNIQUE,
    Capacity INT NOT NULL,
    Model VARCHAR(100),
    YearManufactured INT,
    FuelType VARCHAR(50),
    Status VARCHAR(50) DEFAULT 'Active',
    DateAdded DATETIME DEFAULT GETDATE()
);

-- =========================================
-- TABLE: Routes
-- =========================================
CREATE TABLE Routes (
    RouteID INT IDENTITY(1,1) PRIMARY KEY,
    RouteName VARCHAR(100) NOT NULL,
    StartLocation VARCHAR(100) NOT NULL,
    EndLocation VARCHAR(100) NOT NULL,
    EstimatedDuration VARCHAR(50),   -- free text, for display only
    DistanceKM DECIMAL(10,2),
    -- Lets the scheduler estimate an arrival time from
    -- DistanceKM instead of asking the administrator to work it out.
    AverageSpeedKph DECIMAL(5,2) NULL DEFAULT (45.00),
    IsActive BIT DEFAULT 1,
    HiddenAt DATETIME NULL              -- cleared from the working list, not deleted
);

-- =========================================
-- TABLE: RouteStops
-- Ordered stops with coordinates, so a route can be
-- drawn on a map and a passenger can pick a destination along it. Coordinates
-- are stored rather than geocoded at run time: no external call in the request
-- path and nothing to rate-limit on demo day.
-- =========================================
CREATE TABLE RouteStops (
    StopID INT IDENTITY(1,1) PRIMARY KEY,
    RouteID INT NOT NULL,
    StopName VARCHAR(100) NOT NULL,
    Latitude DECIMAL(9,6) NOT NULL,     -- -33.012345
    Longitude DECIMAL(9,6) NOT NULL,    --  27.891234
    StopOrder INT NOT NULL,
    FOREIGN KEY (RouteID) REFERENCES Routes(RouteID),
    CONSTRAINT UQ_RouteStops_RouteOrder UNIQUE (RouteID, StopOrder)
);

-- =========================================
-- TABLE: Schedules
-- =========================================
CREATE TABLE Schedules (
    ScheduleID INT IDENTITY(1,1) PRIMARY KEY,
    BusID INT NOT NULL,
    DriverID INT NOT NULL,
    RouteID INT NOT NULL,
    DepartureDate DATE NOT NULL,
    DepartureTime TIME NOT NULL,
    ArrivalTime TIME,
    Status VARCHAR(50) DEFAULT 'Scheduled',
    HiddenAt DATETIME NULL,             -- cleared from the working list, not deleted
    -- When the driver actually pressed Start trip and
    -- Complete trip. Start is refused before DepartureDate + DepartureTime.
    StartedAt DATETIME NULL,
    CompletedAt DATETIME NULL,
    FOREIGN KEY (BusID) REFERENCES Buses(BusID),
    FOREIGN KEY (DriverID) REFERENCES Drivers(DriverID),
    FOREIGN KEY (RouteID) REFERENCES Routes(RouteID)
);

-- =========================================
-- TABLE: BusLocations
-- Position history for a trip. Source distinguishes
-- a real GPS fix posted by the driver's phone from a position interpolated
-- along the route line, so the passenger map can label an estimate honestly
-- instead of pretending it is live.
-- =========================================
CREATE TABLE BusLocations (
    LocationID INT IDENTITY(1,1) PRIMARY KEY,
    ScheduleID INT NOT NULL,
    Latitude DECIMAL(9,6) NOT NULL,
    Longitude DECIMAL(9,6) NOT NULL,
    RecordedAt DATETIME NOT NULL DEFAULT GETDATE(),
    Source VARCHAR(20) NOT NULL DEFAULT 'GPS',   -- 'GPS' | 'Estimated'
    FOREIGN KEY (ScheduleID) REFERENCES Schedules(ScheduleID)
);

-- =========================================
-- TABLE: Passengers
-- =========================================
CREATE TABLE Passengers (
    PassengerID INT IDENTITY(1,1) PRIMARY KEY,
    FullName VARCHAR(100),
    PhoneNumber VARCHAR(20),
    Email VARCHAR(100)
);

-- =========================================
-- TABLE: Tickets
-- =========================================
CREATE TABLE Tickets (
    TicketID INT IDENTITY(1,1) PRIMARY KEY,
    PassengerID INT NOT NULL,
    ScheduleID INT NOT NULL,
    SeatNumber VARCHAR(10),
    TicketPrice DECIMAL(10,2),
    BookingDate DATETIME DEFAULT GETDATE(),
    PaymentStatus VARCHAR(50) DEFAULT 'Paid',

    -- Boarding pass and payment. Both are one-to-one with a ticket, so they are
    -- columns here rather than two extra tables. No card number is ever stored:
    -- PaymentReference holds only the card brand and last four digits.
    TicketReference VARCHAR(20) NULL,      -- FBD-260826-0417, shown to humans; never typed
    ValidationToken VARCHAR(64) NULL,      -- truncated HMAC carried in the QR code
    BoardingStatus VARCHAR(20) NOT NULL DEFAULT 'NotBoarded',
    BoardedAt DATETIME NULL,
    BoardedByUserID INT NULL,
    PaymentMethod VARCHAR(30) NULL,        -- 'Cash' | 'Card (simulated)'
    PaymentReference VARCHAR(50) NULL,
    PaidAt DATETIME NULL,

    FOREIGN KEY (PassengerID) REFERENCES Passengers(PassengerID),
    FOREIGN KEY (ScheduleID) REFERENCES Schedules(ScheduleID),
    FOREIGN KEY (BoardedByUserID) REFERENCES Users(UserID)
);

-- =========================================
-- TABLE: Maintenance
-- =========================================
CREATE TABLE Maintenance (
    MaintenanceID INT IDENTITY(1,1) PRIMARY KEY,
    BusID INT NOT NULL,
    MaintenanceType VARCHAR(100),
    Description VARCHAR(255),
    MaintenanceDate DATE NOT NULL,
    NextServiceDate DATE,
    Cost DECIMAL(10,2),
    Status VARCHAR(50) DEFAULT 'Pending',
    -- An inspection is a
    -- Maintenance row with MaintenanceType = 'Inspection' and a rating.
    ConditionRating VARCHAR(50) NULL,   -- Good/Fair/Poor/Unroadworthy
    FOREIGN KEY (BusID) REFERENCES Buses(BusID)
);

-- =========================================
-- TABLE: FuelLogs
-- =========================================
CREATE TABLE FuelLogs (
    FuelLogID INT IDENTITY(1,1) PRIMARY KEY,
    BusID INT NOT NULL,
    LitresFilled DECIMAL(10,2),
    FuelCost DECIMAL(10,2),
    FuelDate DATE,
    RecordedBy INT,
    -- Needed for the km per litre checks and the fuel-efficiency report.
    OdometerReading DECIMAL(10,2) NULL,
    -- The driver captures the fill against a trip and
    -- the system checks it. A clean fill is 'Verified'; anything unusual is
    -- 'Flagged' with the reasons in VerificationNotes until an administrator
    -- approves it ('Verified') or rejects it ('Rejected').
    ScheduleID INT NULL,
    ReceiptNumber VARCHAR(30) NULL,
    VerificationStatus VARCHAR(20) NOT NULL DEFAULT 'Verified',
    VerificationNotes VARCHAR(500) NULL,
    ReviewedByUserID INT NULL,
    ReviewedAt DATETIME NULL,
    ReviewNote VARCHAR(255) NULL,
    FOREIGN KEY (BusID) REFERENCES Buses(BusID),
    FOREIGN KEY (RecordedBy) REFERENCES Users(UserID),
    FOREIGN KEY (ScheduleID) REFERENCES Schedules(ScheduleID),
    FOREIGN KEY (ReviewedByUserID) REFERENCES Users(UserID),
    CONSTRAINT CK_FuelLogs_VerificationStatus
        CHECK (VerificationStatus IN ('Verified', 'Flagged', 'Rejected'))
);

-- =========================================
-- TABLE: ChecklistResults
-- One row per checklist item on an inspection or a routine service. An inspection is a Maintenance row with MaintenanceType = 'Inspection', a
-- ConditionRating derived from these results, and Status = 'Completed'.
-- =========================================
CREATE TABLE ChecklistResults (
    ResultID INT IDENTITY(1,1) PRIMARY KEY,
    MaintenanceID INT NOT NULL,
    ItemName VARCHAR(100) NOT NULL,
    Result VARCHAR(10) NOT NULL,          -- Pass | Fail | N/A
    Note VARCHAR(255) NULL,
    FOREIGN KEY (MaintenanceID) REFERENCES Maintenance(MaintenanceID),
    CONSTRAINT CK_ChecklistResults_Result CHECK (Result IN ('Pass', 'Fail', 'N/A'))
);

CREATE INDEX IX_ChecklistResults_Maintenance ON ChecklistResults (MaintenanceID);

-- =========================================
-- TABLE: DriverReports
-- =========================================
CREATE TABLE DriverReports (
    ReportID INT IDENTITY(1,1) PRIMARY KEY,
    DriverID INT NOT NULL,
    ScheduleID INT,                        -- nullable: a fault noticed in the yard
                                           -- belongs to no trip
    ReportType VARCHAR(100),               -- Breakdown | Fuel Problem | Delay
                                           -- | Accident | Other
    Description VARCHAR(500),
    ReportDate DATETIME DEFAULT GETDATE(),
    Status VARCHAR(50) DEFAULT 'Open',     -- Open -> In Progress -> Resolved
    -- Status alone cannot answer the driver's question, "how was my issue sorted
    -- out". These three carry the answer back. All NULL while the report is open.
    ResolvedByUserID INT NULL,
    ResolvedAt DATETIME NULL,
    ResolutionNotes VARCHAR(500) NULL,
    FOREIGN KEY (DriverID) REFERENCES Drivers(DriverID),
    FOREIGN KEY (ScheduleID) REFERENCES Schedules(ScheduleID),
    FOREIGN KEY (ResolvedByUserID) REFERENCES Users(UserID)
);

CREATE INDEX IX_DriverReports_Status ON DriverReports (Status, ReportDate DESC);

-- =========================================
-- TABLE: AuditLogs
-- Who did what, written by the pages through AuditLog.Write.
-- =========================================
CREATE TABLE AuditLogs (
    LogID INT IDENTITY(1,1) PRIMARY KEY,
    UserID INT,
    ActionPerformed VARCHAR(255),
    ActionDate DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (UserID) REFERENCES Users(UserID)
);

-- =========================================
-- TABLE: SystemSettings
-- =========================================
CREATE TABLE SystemSettings (
    SettingID INT IDENTITY(1,1) PRIMARY KEY,
    SystemName VARCHAR(100),
    SupportEmail VARCHAR(100),
    ContactNumber VARCHAR(20),
    DefaultTicketPrice DECIMAL(10,2),
    SystemStatus VARCHAR(50)
);
GO

-- =========================================
-- THE FOUR ROLES
-- Registration, Manage Users and Manage Drivers look these up by name.
-- =========================================
INSERT INTO Roles (RoleName)
VALUES ('System Administrator'), ('BusDriver'), ('Maintenance'), ('Passenger');
GO

-- =========================================
-- INDEXES
-- Ticket references are unique. A FILTERED unique index, not a UNIQUE constraint: SQL Server permits only a
-- single NULL in a plain unique index, which would block a second ticket that
-- has not been given a reference yet.
-- =========================================
GO
CREATE UNIQUE INDEX UX_Tickets_TicketReference
    ON Tickets (TicketReference)
    WHERE TicketReference IS NOT NULL;
GO

-- One account per student. Filtered, because staff accounts have no student number.
CREATE UNIQUE INDEX UX_Users_StudentNumber
    ON Users (StudentNumber)
    WHERE StudentNumber IS NOT NULL;
GO

-- The passenger map only ever asks for the newest position per trip.
CREATE INDEX IX_BusLocations_Schedule_Recorded
    ON BusLocations (ScheduleID, RecordedAt DESC);
GO

-- A seat can be sold only once per trip. The booking pages also check first,
-- but this index is what stops two people who book the same seat at the same
-- moment from both getting it.
CREATE UNIQUE INDEX UX_Tickets_Schedule_Seat
    ON Tickets (ScheduleID, SeatNumber)
    WHERE SeatNumber IS NOT NULL;
GO

-- Lists hide "cleared" trips and routes, so index the visible rows.
CREATE INDEX IX_Schedules_Visible
    ON Schedules (DepartureDate DESC)
    WHERE HiddenAt IS NULL;
GO

CREATE INDEX IX_Routes_Visible
    ON Routes (RouteID DESC)
    WHERE HiddenAt IS NULL;
GO

-- Fuel checks look up a bus's previous fills by date.
CREATE INDEX IX_FuelLogs_Bus_Date ON FuelLogs (BusID, FuelDate, FuelLogID);
GO
