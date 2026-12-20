-- =====================================================================
--  03_demo_data.sql
--  Forte Bus Depot & Transit Management System - demonstration data
--
--  Builds "a day in the life" of the depot: two weeks of history on the
--  eight university routes, ending TODAY with two trips still waiting to
--  depart, so they can be run live from the driver's screen.
--
--  Run after 01_schema.sql and 02_routes.sql, with sqlcmd, because it needs
--  the ticket signing key from Web.secrets.config:
--
--      sqlcmd -S "(localdb)\MSSQLLocalDB" -I -i database\03_demo_data.sql -v SigningKey="<your key>"
--
--  scripts\setup.ps1 does this for you. (In SSMS, turn on Query > SQLCMD Mode
--  and replace $(SigningKey) below with your key.)
--
--  All people, licence numbers, registration numbers and receipts below are
--  FICTIONAL. Every value respects the rules the application enforces (fuel
--  checks, schedule clashes, seat numbering, ticket references), so the
--  screens and the reports agree with each other.
--
--  WHAT IT CREATES
--     8  students in the student database (6 with passenger accounts)
--     7  buses
--    24  trips: 21 over the last nine weekdays, 1 completed this morning
--        and 2 still to depart today
--   ~45  tickets
--   ~14  fuel fills: about 12 verified, 1 rejected, 1 waiting for review
--    14  maintenance jobs and inspections, with their checklist results
--     4  driver issue reports, all resolved with notes
--  plus 2 administrators, 4 drivers and 1 maintenance account.
--
--  Demo sign-ins (all with password Demo@1234)
--    System Administrator   admin@fortebus.local
--    System Administrator   nomvula.jacobs@fortebus.local
--    Bus Driver             sipho.ndlovu@fortebus.local     (demo trip A)
--    Bus Driver             thandeka.mthembu@fortebus.local (demo trip B)
--    Bus Driver             lwazi.dlamini@fortebus.local
--    Bus Driver             ayanda.khumalo@fortebus.local
--    Maintenance Staff      zukile.mpofu@fortebus.local
--    Passengers             202401101@ufh.ac.za ... 202401106@ufh.ac.za
--
--  The demo accounts share one pre-computed PBKDF2 hash of Demo@1234. Real
--  accounts get their own random salt when they register or are created.
--
--  To start over with fresh dates, run scripts\setup.ps1 -Reset.
-- =====================================================================

-- Required for the filtered unique indexes (older sqlcmd turns these off by default).
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
USE ForteBusDepotDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- ---------------------------------------------------------------------
-- HMAC-SHA256 helper, used to write each ticket's ValidationToken exactly
-- as TicketService.BuildToken does. Dropped again at the end.
-- ---------------------------------------------------------------------
IF OBJECT_ID('dbo.tmp_DemoHmacSha256') IS NOT NULL DROP FUNCTION dbo.tmp_DemoHmacSha256;
GO
CREATE FUNCTION dbo.tmp_DemoHmacSha256 (@Key VARBINARY(64), @Message VARBINARY(200))
RETURNS VARBINARY(32)
AS
BEGIN
    DECLARE @Padded BINARY(64) = CAST(@Key AS BINARY(64));   -- right-padded with 0x00
    DECLARE @Inner VARBINARY(64) = 0x, @Outer VARBINARY(64) = 0x;
    DECLARE @i INT = 1, @b INT;

    WHILE @i <= 64
    BEGIN
        SET @b = CAST(SUBSTRING(@Padded, @i, 1) AS INT);
        SET @Inner = @Inner + CAST((@b ^ 54) AS BINARY(1));   -- 0x36
        SET @Outer = @Outer + CAST((@b ^ 92) AS BINARY(1));   -- 0x5C
        SET @i = @i + 1;
    END

    RETURN HASHBYTES('SHA2_256', @Outer + HASHBYTES('SHA2_256', @Inner + @Message));
END
GO

-- =====================================================================
--  SETTINGS
-- =====================================================================
DECLARE @SigningKey VARCHAR(64) = '$(SigningKey)';
    -- Must equal TicketSigningKey in Web.secrets.config (at most 64 characters).

DECLARE @DemoPasswordHash VARCHAR(255) = 'PBKDF2$100000$0t6pg/xhD7bU5E86Kk/l0A==$E6YOcVbylVohh61xvUNor+V/r46r09vBBghaDakLr+0=';
    -- PBKDF2 hash of Demo@1234.

DECLARE @FirstDemoDeparture TIME(0) = NULL;
    -- Departure of today's demonstration trip A. NULL = 20 minutes after the
    -- script runs, rounded up to the next 5 minutes. Trip B leaves 20
    -- minutes after trip A. Example: '10:30'.
-- =====================================================================

DECLARE @Now DATETIME = GETDATE();
DECLARE @Today DATE = CAST(@Now AS DATE);

-- ---------------------------------------------------------------------
--  PRE-FLIGHT - nothing is written until all of these pass
-- ---------------------------------------------------------------------
IF EXISTS (SELECT 1 FROM dbo.Buses) OR EXISTS (SELECT 1 FROM dbo.Schedules)
   OR EXISTS (SELECT 1 FROM dbo.Tickets) OR EXISTS (SELECT 1 FROM dbo.Drivers)
BEGIN
    PRINT 'STOPPED - nothing was written.';
    PRINT 'The database already holds buses, drivers, trips or tickets.';
    PRINT 'Run scripts\setup.ps1 -Reset to rebuild the database with fresh demo data.';
    RETURN;
END

IF (SELECT COUNT(*) FROM dbo.Routes
    WHERE RouteName IN ('Amalinda & Duncan Village to UFH', 'Beacon Bay & Nahoon to UFH',
                        'Southernwood & Quigney to UFH', 'Vincent to UFH',
                        'UFH to Amalinda & Duncan Village', 'UFH to Beacon Bay & Nahoon',
                        'UFH to Southernwood & Quigney', 'UFH to Vincent')
      AND ISNULL(IsActive, 1) = 1) < 8
BEGIN
    PRINT 'STOPPED - nothing was written.';
    PRINT 'The eight university routes are missing. Run database\02_routes.sql first.';
    RETURN;
END

DECLARE @AdminRoleID INT = (SELECT TOP (1) RoleID FROM dbo.Roles WHERE RoleName LIKE '%Administrator%' ORDER BY RoleID);
DECLARE @DriverRoleID INT = (SELECT RoleID FROM dbo.Roles WHERE RoleName = 'BusDriver');
DECLARE @MaintRoleID INT = (SELECT RoleID FROM dbo.Roles WHERE RoleName = 'Maintenance');
DECLARE @PassengerRoleID INT = (SELECT RoleID FROM dbo.Roles WHERE RoleName = 'Passenger');

IF @AdminRoleID IS NULL OR @DriverRoleID IS NULL OR @MaintRoleID IS NULL OR @PassengerRoleID IS NULL
BEGIN
    PRINT 'STOPPED - nothing was written. One of the four roles is missing from dbo.Roles.';
    RETURN;
END

IF LEN(@SigningKey) < 32
BEGIN
    PRINT 'STOPPED - nothing was written. Pass the ticket signing key: -v SigningKey="<key from Web.secrets.config>".';
    RETURN;
END

-- The main administrator account.
IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Email = 'admin@fortebus.local')
    INSERT INTO dbo.Users (FullName, Email, PhoneNumber, Username, PasswordHash, RoleID, IsActive, DateCreated)
    VALUES ('Depot Administrator', 'admin@fortebus.local', '043 700 2200', 'admin@fortebus.local',
            @DemoPasswordHash, @AdminRoleID, 1, DATEADD(DAY, -90, @Now));

DECLARE @MainAdminID INT = (SELECT UserID FROM dbo.Users WHERE Email = 'admin@fortebus.local');

-- Departure of today's demonstration trips
DECLARE @DemoA TIME(0), @DemoB TIME(0);
IF @FirstDemoDeparture IS NULL
BEGIN
    DECLARE @Lead DATETIME = DATEADD(MINUTE, 20, @Now);
    DECLARE @Mins INT = DATEPART(HOUR, @Lead) * 60 + DATEPART(MINUTE, @Lead);
    SET @Mins = ((@Mins + 4) / 5) * 5;
    IF @Mins > 22 * 60 SET @Mins = 22 * 60;     -- keep both trips inside today
    SET @DemoA = CAST(DATEADD(MINUTE, @Mins, 0) AS TIME(0));
END
ELSE
    SET @DemoA = @FirstDemoDeparture;
SET @DemoB = DATEADD(MINUTE, 20, @DemoA);

BEGIN TRY
BEGIN TRANSACTION;

-- =====================================================================
--  1. SETTINGS
-- =====================================================================
IF NOT EXISTS (SELECT 1 FROM dbo.SystemSettings)
    INSERT INTO dbo.SystemSettings (SystemName, SupportEmail, ContactNumber, DefaultTicketPrice, SystemStatus)
    VALUES ('Forte Bus Depot', 'support@fortedepot.co.za', '043 700 2200', 10.00, 'Active');
ELSE
    UPDATE dbo.SystemSettings SET SystemStatus = 'Active';

DECLARE @Fare DECIMAL(10,2) = (SELECT TOP (1) DefaultTicketPrice FROM dbo.SystemSettings ORDER BY SettingID);
IF @Fare IS NULL OR @Fare <= 0 SET @Fare = 10.00;

-- =====================================================================
--  2. STUDENT DATABASE
-- =====================================================================
DECLARE @Students TABLE (StudentNumber VARCHAR(20), FirstName VARCHAR(50), LastName VARCHAR(50),
                         Phone VARCHAR(20), HasAccount BIT, Seq INT);
INSERT INTO @Students VALUES
    ('202401101', 'Lindiwe',   'Ngcobo',     '071 482 3310', 1, 1),
    ('202401102', 'Kamva',     'Booi',       '072 915 2047', 1, 2),
    ('202401103', 'Asanda',    'Nqoro',      '073 260 8841', 1, 3),
    ('202401104', 'Lithemba',  'Mzimba',     '074 638 1195', 1, 4),
    ('202401105', 'Onke',      'Tshabalala', '076 301 5528', 1, 5),
    ('202401106', 'Yonela',    'Gxasheka',   '078 447 9062', 1, 6),
    ('202401107', 'Siyabonga', 'Mvelase',    NULL,           0, 7),
    ('202401108', 'Anele',     'Dyantyi',    NULL,           0, 8);

INSERT INTO dbo.StudentRegistry (StudentNumber, FirstName, LastName, StudentEmail, IsActive)
SELECT s.StudentNumber, s.FirstName, s.LastName, LOWER(s.StudentNumber + '@ufh.ac.za'), 1
FROM   @Students s
WHERE  NOT EXISTS (SELECT 1 FROM dbo.StudentRegistry r WHERE r.StudentNumber = s.StudentNumber);

-- =====================================================================
--  3. USER ACCOUNTS
-- =====================================================================

IF OBJECT_ID('tempdb..#NewUsers') IS NOT NULL DROP TABLE #NewUsers;
CREATE TABLE #NewUsers (FullName VARCHAR(100), Email VARCHAR(100), Phone VARCHAR(20),
                        RoleID INT, StudentNumber VARCHAR(20) NULL, Created DATETIME);

INSERT INTO #NewUsers VALUES
    ('Nomvula Jacobs',   'nomvula.jacobs@fortebus.local',   '043 700 2211', @AdminRoleID, NULL, DATEADD(DAY, -60, @Now)),
    ('Sipho Ndlovu',     'sipho.ndlovu@fortebus.local',     '082 314 7720', @DriverRoleID, NULL, DATEADD(DAY, -58, @Now)),
    ('Thandeka Mthembu', 'thandeka.mthembu@fortebus.local', '083 552 1094', @DriverRoleID, NULL, DATEADD(DAY, -58, @Now)),
    ('Lwazi Dlamini',    'lwazi.dlamini@fortebus.local',    '084 790 3368', @DriverRoleID, NULL, DATEADD(DAY, -45, @Now)),
    ('Ayanda Khumalo',   'ayanda.khumalo@fortebus.local',   '081 226 4859', @DriverRoleID, NULL, DATEADD(DAY, -40, @Now)),
    ('Zukile Mpofu',     'zukile.mpofu@fortebus.local',     '079 641 2203', @MaintRoleID, NULL, DATEADD(DAY, -57, @Now));

INSERT INTO #NewUsers
SELECT s.FirstName + ' ' + s.LastName, s.StudentNumber + '@ufh.ac.za', s.Phone, @PassengerRoleID,
       s.StudentNumber, DATEADD(DAY, -30 + s.Seq * 2, @Now)
FROM   @Students s
WHERE  s.HasAccount = 1;

DELETE n FROM #NewUsers n WHERE EXISTS (SELECT 1 FROM dbo.Users u WHERE u.Email = n.Email);

INSERT INTO dbo.Users (FullName, Email, PhoneNumber, Username, PasswordHash, RoleID, IsActive, DateCreated, StudentNumber)
SELECT FullName, Email, Phone, Email, @DemoPasswordHash, RoleID, 1, Created, StudentNumber FROM #NewUsers;

DECLARE @ClerkID INT = (SELECT UserID FROM dbo.Users WHERE Email = 'nomvula.jacobs@fortebus.local');
DECLARE @MechanicID INT = (SELECT UserID FROM dbo.Users WHERE Email = 'zukile.mpofu@fortebus.local');

-- =====================================================================
--  4. DRIVERS
-- =====================================================================
DECLARE @DriverList TABLE (Seq INT, Email VARCHAR(100), Licence VARCHAR(50), Expiry DATE, Address VARCHAR(255), Hired DATE);
INSERT INTO @DriverList VALUES
    (1, 'sipho.ndlovu@fortebus.local',     '4021 0001 87KL', '2028-03-14', '14 Oxford Street, Quigney, East London',   '2019-02-01'),
    (2, 'thandeka.mthembu@fortebus.local', '4021 0003 52MN', '2027-09-30', '27 Gately Street, Southernwood, East London', '2020-07-15'),
    (3, 'lwazi.dlamini@fortebus.local',    '4021 0005 19PQ', '2029-01-22', 'NU 5, Mdantsane, East London',              '2022-03-01'),
    (4, 'ayanda.khumalo@fortebus.local',   '4021 0007 64RS', '2027-05-08', '9 Pearce Street, Berea, East London',       '2023-10-02');

INSERT INTO dbo.Drivers (UserID, LicenseNumber, LicenseExpiryDate, Address, HireDate, Status)
SELECT u.UserID, d.Licence, d.Expiry, d.Address, d.Hired, 'Available'
FROM   @DriverList d INNER JOIN dbo.Users u ON u.Email = d.Email;

DECLARE @Drv TABLE (Seq INT PRIMARY KEY, DriverID INT, UserID INT);
INSERT INTO @Drv
SELECT d.Seq, dr.DriverID, u.UserID
FROM   @DriverList d
       INNER JOIN dbo.Users u ON u.Email = d.Email
       INNER JOIN dbo.Drivers dr ON dr.UserID = u.UserID;

-- =====================================================================
--  5. BUSES
-- =====================================================================
DECLARE @BusList TABLE (Seq INT, BusNumber VARCHAR(50), Reg VARCHAR(50), Capacity INT, Model VARCHAR(100), YearMade INT, Status VARCHAR(50), Added DATETIME);
INSERT INTO @BusList VALUES
    (1, 'FB-101', 'HCM 218 EC', 65, 'Mercedes-Benz OC 500 RF', 2019, 'Active',      DATEADD(DAY, -62, @Now)),
    (2, 'FB-102', 'JFT 541 EC', 60, 'Volvo B8R',               2020, 'Active',      DATEADD(DAY, -62, @Now)),
    (3, 'FB-103', 'KDW 377 EC', 57, 'MAN Lion''s Coach',        2018, 'Active',      DATEADD(DAY, -62, @Now)),
    (4, 'FB-104', 'HXR 902 EC', 61, 'Scania K360',             2021, 'Active',      DATEADD(DAY, -50, @Now)),
    (5, 'FB-105', 'JPL 126 EC', 22, 'Mercedes-Benz Sprinter 516', 2022, 'Active',   DATEADD(DAY, -50, @Now)),
    (6, 'FB-106', 'KBN 683 EC', 60, 'Volvo B8R',               2017, 'Active',      DATEADD(DAY, -45, @Now)),
    (7, 'FB-107', 'HTV 459 EC', 15, 'Toyota Quantum',          2016, 'Maintenance', DATEADD(DAY, -45, @Now));

INSERT INTO dbo.Buses (BusNumber, RegistrationNumber, Capacity, Model, YearManufactured, FuelType, Status, DateAdded)
SELECT BusNumber, Reg, Capacity, Model, YearMade, 'Diesel', Status, Added FROM @BusList;

DECLARE @Bus TABLE (Seq INT PRIMARY KEY, BusID INT);
INSERT INTO @Bus SELECT b.Seq, x.BusID FROM @BusList b INNER JOIN dbo.Buses x ON x.BusNumber = b.BusNumber;

-- =====================================================================
--  6. ROUTES (from 02_routes.sql) and their trip length
--     Seq 1-4 go TO campus (morning); Seq 5-8 come FROM campus (afternoon).
--     Arrival = distance / average speed, rounded up to 5 minutes - the
--     same estimate Assign Schedules makes.
-- =====================================================================
DECLARE @Rte TABLE (Seq INT PRIMARY KEY, RouteID INT, Minutes INT);
INSERT INTO @Rte
SELECT v.Seq, r.RouteID,
       CEILING((r.DistanceKM / ISNULL(NULLIF(r.AverageSpeedKph, 0), 45.0)) * 60.0 / 5.0) * 5
FROM   (VALUES (1, 'Amalinda & Duncan Village to UFH'), (2, 'Beacon Bay & Nahoon to UFH'),
               (3, 'Southernwood & Quigney to UFH'),    (4, 'Vincent to UFH'),
               (5, 'UFH to Amalinda & Duncan Village'), (6, 'UFH to Beacon Bay & Nahoon'),
               (7, 'UFH to Southernwood & Quigney'),    (8, 'UFH to Vincent')) v (Seq, RouteName)
       INNER JOIN dbo.Routes r ON r.RouteName = v.RouteName;

-- =====================================================================
--  7. TRIPS
--     The nine weekdays before today, two morning trips to campus each and
--     an afternoon trip home from campus every third day; one trip this morning; and the two
--     demonstration trips still to depart. Each trip has its own bus and
--     driver at the same time of day, so nothing clashes.
-- =====================================================================
IF OBJECT_ID('tempdb..#Trips') IS NOT NULL DROP TABLE #Trips;
CREATE TABLE #Trips (TripNo INT IDENTITY(1,1) PRIMARY KEY, TripDate DATE, Departs TIME(0),
                     RouteSeq INT, BusSeq INT, DriverSeq INT, Status VARCHAR(20),
                     StartDelay INT NULL, FinishDelta INT NULL, ScheduleID INT NULL, Tag VARCHAR(10) NULL);

DECLARE @Days TABLE (DayNo INT IDENTITY(1,1), TheDate DATE);
DECLARE @d INT = 14;
WHILE @d >= 1
BEGIN
    DECLARE @Candidate DATE = DATEADD(DAY, -@d, @Today);
    -- DATEDIFF from a known Monday avoids depending on the server's DATEFIRST setting.
    IF DATEDIFF(DAY, '19000101', @Candidate) % 7 < 5
        INSERT INTO @Days (TheDate) VALUES (@Candidate);
    SET @d = @d - 1;
END
DELETE FROM @Days WHERE DayNo <= (SELECT COUNT(*) FROM @Days) - 9;   -- keep the latest nine weekdays

DECLARE @StartDelays TABLE (n INT PRIMARY KEY, Mins INT);
INSERT INTO @StartDelays VALUES (0,2),(1,0),(2,5),(3,1),(4,14),(5,3),(6,0),(7,7),(8,4),(9,12),(10,1),(11,6);

INSERT INTO #Trips (TripDate, Departs, RouteSeq, BusSeq, DriverSeq, Status)
SELECT d.TheDate, '06:30', (d.DayNo % 4) + 1, (d.DayNo % 6) + 1, (d.DayNo % 4) + 1, 'Completed'
FROM   @Days d
UNION ALL
SELECT d.TheDate, '07:15', ((d.DayNo + 2) % 4) + 1, ((d.DayNo + 3) % 6) + 1, ((d.DayNo + 2) % 4) + 1, 'Completed'
FROM   @Days d
UNION ALL
SELECT d.TheDate, '16:30', ((d.DayNo + 1) % 4) + 5, ((d.DayNo + 1) % 6) + 1, ((d.DayNo + 1) % 4) + 1, 'Completed'
FROM   @Days d WHERE d.DayNo % 3 = 0
ORDER BY 1, 2;

-- This morning's completed trip
INSERT INTO #Trips (TripDate, Departs, RouteSeq, BusSeq, DriverSeq, Status)
VALUES (@Today, '06:15', 3, 5, 3, 'Completed');

UPDATE t SET t.StartDelay = s.Mins,
             t.FinishDelta = ((t.TripNo * 7) % 9) - 3          -- -3 to +5 minutes
FROM   #Trips t INNER JOIN @StartDelays s ON s.n = t.TripNo % 12;

-- Today's two demonstration trips: A goes to campus, B takes students home
INSERT INTO #Trips (TripDate, Departs, RouteSeq, BusSeq, DriverSeq, Status, Tag)
VALUES (@Today, @DemoA, 2, 1, 1, 'Scheduled', 'DEMO-A'),
       (@Today, @DemoB, 7, 2, 2, 'Scheduled', 'DEMO-B');

DECLARE @TripNo INT = 1, @MaxTrip INT = (SELECT MAX(TripNo) FROM #Trips);
WHILE @TripNo <= @MaxTrip
BEGIN
    DECLARE @Dep DATETIME, @Mn INT;
    SELECT @Dep = CAST(t.TripDate AS DATETIME) + CAST(t.Departs AS DATETIME), @Mn = r.Minutes
    FROM   #Trips t INNER JOIN @Rte r ON r.Seq = t.RouteSeq
    WHERE  t.TripNo = @TripNo;

    INSERT INTO dbo.Schedules (BusID, DriverID, RouteID, DepartureDate, DepartureTime, ArrivalTime,
                               Status, StartedAt, CompletedAt)
    SELECT b.BusID, dr.DriverID, r.RouteID, t.TripDate, t.Departs,
           CAST(DATEADD(MINUTE, r.Minutes, @Dep) AS TIME(0)),
           t.Status,
           CASE WHEN t.Status = 'Completed' THEN DATEADD(MINUTE, t.StartDelay, @Dep) END,
           CASE WHEN t.Status = 'Completed' THEN DATEADD(MINUTE, t.StartDelay + r.Minutes + t.FinishDelta, @Dep) END
    FROM   #Trips t
           INNER JOIN @Bus b ON b.Seq = t.BusSeq
           INNER JOIN @Drv dr ON dr.Seq = t.DriverSeq
           INNER JOIN @Rte r ON r.Seq = t.RouteSeq
    WHERE  t.TripNo = @TripNo;

    UPDATE #Trips SET ScheduleID = SCOPE_IDENTITY() WHERE TripNo = @TripNo;
    SET @TripNo = @TripNo + 1;
END

-- =====================================================================
--  8. PASSENGERS AND TICKETS
--     One to three tickets on each completed trip, mixing online card
--     payments, online bookings paid in cash at the counter, and counter
--     sales. One passenger missed a trip (NotBoarded). The demonstration
--     trips already carry three paid tickets that have not been used.
-- =====================================================================
INSERT INTO dbo.Passengers (FullName, PhoneNumber, Email)
SELECT s.FirstName + ' ' + s.LastName, s.Phone, s.StudentNumber + '@ufh.ac.za'
FROM   @Students s
WHERE  s.HasAccount = 1
  AND  NOT EXISTS (SELECT 1 FROM dbo.Passengers p WHERE p.Email = s.StudentNumber + '@ufh.ac.za');

DECLARE @Pax TABLE (Seq INT PRIMARY KEY, PassengerID INT);
INSERT INTO @Pax
SELECT s.Seq, MIN(p.PassengerID)
FROM   @Students s INNER JOIN dbo.Passengers p ON p.Email = s.StudentNumber + '@ufh.ac.za'
WHERE  s.HasAccount = 1
GROUP BY s.Seq;

IF OBJECT_ID('tempdb..#Tix') IS NOT NULL DROP TABLE #Tix;
CREATE TABLE #Tix (TixNo INT IDENTITY(1,1) PRIMARY KEY, TripNo INT, SeatIndex INT, PaxSeq INT,
                   Kind INT, Boarded BIT, TicketID INT NULL);
    -- Kind: 0 = online, card   1 = online, cash paid at the counter   2 = counter sale

DECLARE @SeatsWanted TABLE (k INT);
INSERT INTO @SeatsWanted VALUES (0), (1), (2);

INSERT INTO #Tix (TripNo, SeatIndex, PaxSeq, Kind, Boarded)
SELECT t.TripNo, w.k, ((t.TripNo + w.k * 2) % 6) + 1, (t.TripNo + w.k) % 3,
       CASE WHEN t.TripNo = 5 AND w.k = 1 THEN 0 ELSE 1 END
FROM   #Trips t CROSS JOIN @SeatsWanted w
WHERE  t.Status = 'Completed' AND w.k < (t.TripNo % 3) + 1
ORDER BY t.TripNo, w.k;

INSERT INTO #Tix (TripNo, SeatIndex, PaxSeq, Kind, Boarded)
SELECT t.TripNo, v.k, v.pax, v.kind, 0
FROM   #Trips t
       INNER JOIN (VALUES ('DEMO-A', 0, 2, 0), ('DEMO-A', 1, 4, 2), ('DEMO-B', 0, 6, 1)) v (Tag, k, pax, kind)
               ON v.Tag = t.Tag;

DECLARE @TixNo INT = 1, @MaxTix INT = (SELECT MAX(TixNo) FROM #Tix);
WHILE @TixNo <= @MaxTix
BEGIN
    DECLARE @SchedID INT, @TDep DATETIME, @Kind INT, @Boarded BIT, @SeatIdx INT, @PaxID INT,
            @Booked DATETIME, @Paid DATETIME, @Started DATETIME, @DrvUser INT, @Status VARCHAR(20);

    SELECT @SchedID = t.ScheduleID,
           @TDep = CAST(t.TripDate AS DATETIME) + CAST(t.Departs AS DATETIME),
           @Kind = x.Kind, @Boarded = x.Boarded, @SeatIdx = x.SeatIndex,
           @PaxID = p.PassengerID, @Status = t.Status, @DrvUser = d.UserID
    FROM   #Tix x
           INNER JOIN #Trips t ON t.TripNo = x.TripNo
           INNER JOIN @Pax p ON p.Seq = x.PaxSeq
           INNER JOIN @Drv d ON d.Seq = t.DriverSeq
    WHERE  x.TixNo = @TixNo;

    SELECT @Started = StartedAt FROM dbo.Schedules WHERE ScheduleID = @SchedID;

    -- Booked one to three days ahead (counter sales on the morning itself);
    -- never later than now, so today's demonstration tickets look real.
    SET @Booked = CASE WHEN @Kind = 2 THEN DATEADD(MINUTE, -25 - (@TixNo % 4) * 5, @TDep)
                       ELSE DATEADD(HOUR, -(20 + (@TixNo % 3) * 24) - (@TixNo % 5), @TDep) END;
    IF @Booked > @Now SET @Booked = DATEADD(MINUTE, -90 - (@TixNo % 4) * 10, @Now);
    SET @Paid = CASE WHEN @Kind = 1 THEN DATEADD(HOUR, 3, @Booked) ELSE DATEADD(MINUTE, 2, @Booked) END;
    IF @Paid > @Now SET @Paid = DATEADD(MINUTE, -30, @Now);

    INSERT INTO dbo.Tickets (PassengerID, ScheduleID, SeatNumber, TicketPrice, BookingDate, PaymentStatus,
                             BoardingStatus, BoardedAt, BoardedByUserID, PaymentMethod, PaymentReference, PaidAt)
    VALUES (@PaxID, @SchedID,
            CHAR(65 + @SeatIdx / 4) + CAST(@SeatIdx % 4 + 1 AS VARCHAR(2)),
            @Fare, @Booked, 'Paid',
            CASE WHEN @Boarded = 1 AND @Status = 'Completed' THEN 'Boarded' ELSE 'NotBoarded' END,
            CASE WHEN @Boarded = 1 AND @Status = 'Completed' THEN DATEADD(MINUTE, -1, @Started) END,
            CASE WHEN @Boarded = 1 AND @Status = 'Completed' THEN @DrvUser END,
            CASE @Kind WHEN 0 THEN 'Card (simulated)' ELSE 'Cash at counter' END,
            CASE @Kind
                 WHEN 0 THEN 'SIM-' + FORMAT(@Paid, 'yyMMddHHmmss') + '-'
                             + CASE WHEN @TixNo % 2 = 0 THEN 'VISA-' + RIGHT('000' + CAST(1000 + (@TixNo * 37) % 9000 AS VARCHAR(4)), 4)
                                    ELSE 'MASTERCARD-' + RIGHT('000' + CAST(1000 + (@TixNo * 53) % 9000 AS VARCHAR(4)), 4) END
                 WHEN 1 THEN 'CASH-' + FORMAT(@Paid, 'yyMMddHHmmss') + '-U' + CAST(@ClerkID AS VARCHAR(10))
                 ELSE NULL END,
            @Paid);

    DECLARE @NewTicket INT = SCOPE_IDENTITY();

    UPDATE dbo.Tickets
       SET TicketReference = 'FBD-' + FORMAT(@Booked, 'yyMMdd') + '-' + RIGHT('0000' + CAST(@NewTicket AS VARCHAR(10)), 4),
           ValidationToken = LOWER(CONVERT(VARCHAR(12), SUBSTRING(
                                 dbo.tmp_DemoHmacSha256(CAST(@SigningKey AS VARBINARY(64)),
                                     CAST(CAST(@NewTicket AS VARCHAR(10)) + ':' + CAST(@SchedID AS VARCHAR(10)) AS VARBINARY(200))),
                                 1, 6), 2))
     WHERE TicketID = @NewTicket;

    UPDATE #Tix SET TicketID = @NewTicket WHERE TixNo = @TixNo;
    SET @TixNo = @TixNo + 1;
END

-- =====================================================================
--  9. FUEL
--     Three fills each for FB-101 to FB-104 against their own trips. The
--     odometer climbs 170 to 260 km between fills at 3.0 to 3.6 km per
--     litre, and diesel costs R 22.85 to R 23.40 a litre, so every check in
--     FuelVerification passes. Then: one fill rejected by the
--     administrator (captured twice), and FB-103's latest fill waiting
--     for review because its odometer is lower than the previous one.
-- =====================================================================
IF OBJECT_ID('tempdb..#Fills') IS NOT NULL DROP TABLE #Fills;
CREATE TABLE #Fills (FillNo INT IDENTITY(1,1) PRIMARY KEY, BusSeq INT, rn INT, ScheduleID INT,
                     FuelDate DATE, DriverUserID INT);

INSERT INTO #Fills (BusSeq, rn, ScheduleID, FuelDate, DriverUserID)
SELECT x.BusSeq, x.rn, x.ScheduleID, x.TripDate, x.UserID
FROM  (SELECT t.BusSeq, t.ScheduleID, t.TripDate, d.UserID,
              ROW_NUMBER() OVER (PARTITION BY t.BusSeq ORDER BY t.TripDate, t.Departs) AS rn
       FROM   #Trips t INNER JOIN @Drv d ON d.Seq = t.DriverSeq
       WHERE  t.Status = 'Completed' AND t.TripDate < @Today AND t.BusSeq <= 4) x
WHERE x.rn <= 3
ORDER BY x.BusSeq, x.rn;

DECLARE @OdoStart TABLE (BusSeq INT PRIMARY KEY, Odo DECIMAL(10,2));
INSERT INTO @OdoStart VALUES (1, 182340), (2, 154870), (3, 210115), (4, 98760);

DECLARE @FillNo INT = 1, @MaxFill INT = (SELECT MAX(FillNo) FROM #Fills);
DECLARE @LastOdo TABLE (BusSeq INT PRIMARY KEY, Odo DECIMAL(10,2));
INSERT INTO @LastOdo SELECT BusSeq, Odo FROM @OdoStart;

WHILE @FillNo <= @MaxFill
BEGIN
    DECLARE @FBus INT, @FSched INT, @FDate DATE, @FUser INT, @Dist DECIMAL(10,2), @KmL DECIMAL(5,2),
            @Litres DECIMAL(10,2), @Price DECIMAL(10,2), @Odo DECIMAL(10,2);

    SELECT @FBus = BusSeq, @FSched = ScheduleID, @FDate = FuelDate, @FUser = DriverUserID
    FROM   #Fills WHERE FillNo = @FillNo;

    SET @Dist = 170 + (@FillNo * 29) % 91;                       -- 170 to 260 km
    SET @KmL = 3.0 + ((@FillNo * 13) % 7) / 10.0;                -- 3.0 to 3.6 km/l
    SET @Litres = ROUND(@Dist / @KmL, 1);
    SET @Price = 22.85 + ((@FillNo * 11) % 12) * 0.05;           -- R 22.85 to R 23.40
    SELECT @Odo = Odo + @Dist FROM @LastOdo WHERE BusSeq = @FBus;

    INSERT INTO dbo.FuelLogs (BusID, LitresFilled, FuelCost, FuelDate, RecordedBy, OdometerReading,
                              ScheduleID, ReceiptNumber, VerificationStatus)
    SELECT b.BusID, @Litres, ROUND(@Litres * @Price, 2), @FDate, @FUser, @Odo,
           @FSched, 'ENG-' + CAST(48100 + @FillNo * 17 AS VARCHAR(10)), 'Verified'
    FROM   @Bus b WHERE b.Seq = @FBus;

    UPDATE @LastOdo SET Odo = @Odo WHERE BusSeq = @FBus;
    SET @FillNo = @FillNo + 1;
END

-- A fill captured twice by mistake and rejected by the administrator
DECLARE @DupID INT = (SELECT TOP (1) f.FuelLogID FROM dbo.FuelLogs f
                      INNER JOIN @Bus b ON b.BusID = f.BusID WHERE b.Seq = 4 ORDER BY f.FuelLogID DESC);
INSERT INTO dbo.FuelLogs (BusID, LitresFilled, FuelCost, FuelDate, RecordedBy, OdometerReading, ScheduleID,
                          ReceiptNumber, VerificationStatus, VerificationNotes, ReviewedByUserID, ReviewedAt, ReviewNote)
SELECT f.BusID, f.LitresFilled, f.FuelCost, f.FuelDate, f.RecordedBy, f.OdometerReading, f.ScheduleID,
       f.ReceiptNumber, 'Rejected',
       'This bus already has a fill recorded today.; Receipt number ' + f.ReceiptNumber + ' has already been used on another fill.; '
       + 'The odometer reading (' + FORMAT(f.OdometerReading, 'N0') + ' km) is not higher than the last one recorded for this bus ('
       + FORMAT(f.OdometerReading, 'N0') + ' km).',
       @MainAdminID, DATEADD(HOUR, 20, CAST(f.FuelDate AS DATETIME)),
       'Same slip captured twice; the first entry is correct.'
FROM   dbo.FuelLogs f WHERE f.FuelLogID = @DupID;

-- FB-103: the latest fill is waiting for review (odometer typed 70 km too low)
DECLARE @B3Last DECIMAL(10,2) = (SELECT Odo FROM @LastOdo WHERE BusSeq = 3);
DECLARE @B3Sched INT, @B3Date DATE, @B3User INT;
SELECT TOP (1) @B3Sched = t.ScheduleID, @B3Date = t.TripDate, @B3User = d.UserID
FROM   #Trips t INNER JOIN @Drv d ON d.Seq = t.DriverSeq
WHERE  t.BusSeq = 3 AND t.Status = 'Completed'
ORDER BY t.TripDate DESC, t.Departs DESC;

IF @B3Date = (SELECT MAX(FuelDate) FROM dbo.FuelLogs f INNER JOIN @Bus b ON b.BusID = f.BusID WHERE b.Seq = 3)
    SET @B3Date = DATEADD(DAY, 1, @B3Date);
IF @B3Date > @Today SET @B3Date = @Today;

INSERT INTO dbo.FuelLogs (BusID, LitresFilled, FuelCost, FuelDate, RecordedBy, OdometerReading, ScheduleID,
                          ReceiptNumber, VerificationStatus, VerificationNotes)
SELECT b.BusID, 64.0, ROUND(64.0 * 23.10, 2), @B3Date, @B3User, @B3Last - 70, @B3Sched,
       'ENG-48390', 'Flagged',
       'The odometer reading (' + FORMAT(@B3Last - 70, 'N0') + ' km) is not higher than the last one recorded for this bus ('
       + FORMAT(@B3Last, 'N0') + ' km).'
FROM   @Bus b WHERE b.Seq = 3;

-- =====================================================================
--  10. MAINTENANCE, INSPECTIONS AND CHECKLISTS
--      Inspections use the exact items of MaintenanceChecklist, and the
--      rating follows its rule (critical failure = Unroadworthy, three or
--      more = Poor, one or two = Fair, none = Good).
--      FB-102's routine service is overdue; FB-107 has not been inspected
--      for 40 days and is in the workshop for tyres.
-- =====================================================================
DECLARE @InspItems TABLE (ItemName VARCHAR(100), Ord INT);
INSERT INTO @InspItems VALUES
    ('Brakes (service and parking)', 1), ('Steering', 2), ('Tyres and wheel nuts', 3),
    ('Headlights, brake lights, indicators', 4), ('Doors and emergency exits', 5),
    ('Seats and seatbelts', 6), ('Mirrors', 7), ('Windscreen and wipers', 8), ('Horn', 9),
    ('Fluid levels and leaks', 10), ('Fire extinguisher and first-aid kit', 11), ('Bodywork and interior', 12);

DECLARE @SvcItems TABLE (ItemName VARCHAR(100));
INSERT INTO @SvcItems VALUES
    ('Engine oil and filter changed'), ('Air filter checked or replaced'), ('Fuel filter checked'),
    ('Brake pads and discs checked'), ('Tyre pressure and tread checked'), ('Coolant level checked'),
    ('Battery and terminals checked'), ('Belts and hoses checked'), ('Lights checked'), ('Road test completed');

DECLARE @Jobs TABLE (JobNo INT IDENTITY(1,1), BusSeq INT, JobType VARCHAR(100), Descr VARCHAR(255), DaysAgo INT,
                     NextDays INT NULL, Cost DECIMAL(10,2) NULL, Status VARCHAR(50), Rating VARCHAR(50) NULL,
                     FailedItems VARCHAR(255) NULL);
INSERT INTO @Jobs (BusSeq, JobType, Descr, DaysAgo, NextDays, Cost, Status, Rating, FailedItems) VALUES
    -- inspections (Status Completed, no cost)
    (1, 'Inspection', 'Walk-around inspection: all items passed.', 6,  NULL, NULL, 'Completed', 'Good', NULL),
    (2, 'Inspection', 'Walk-around inspection: all items passed.', 9,  NULL, NULL, 'Completed', 'Good', NULL),
    (3, 'Inspection', 'Walk-around inspection: all items passed.', 4,  NULL, NULL, 'Completed', 'Good', NULL),
    (4, 'Inspection', 'Walk-around inspection. Failed: Horn: weak and intermittent', 8, NULL, NULL, 'Completed', 'Fair', 'Horn'),
    (5, 'Inspection', 'Walk-around inspection: all items passed.', 3,  NULL, NULL, 'Completed', 'Good', NULL),
    (6, 'Inspection', 'Walk-around inspection. Failed: Mirrors: nearside cracked; Windscreen and wipers: wiper blades worn; Seats and seatbelts: two seatbelt buckles loose', 5, NULL, NULL, 'Completed', 'Poor', 'Mirrors|Windscreen and wipers|Seats and seatbelts'),
    (7, 'Inspection', 'Walk-around inspection: all items passed.', 40, NULL, NULL, 'Completed', 'Good', NULL),
    -- workshop jobs
    (1, 'Routine service', 'Routine service - 10 of 10 tasks done.', 50, 40,  3850.00, 'Completed', NULL, NULL),
    (2, 'Routine service', 'Routine service - 10 of 10 tasks done.', 95, -5,  3720.00, 'Completed', NULL, NULL),
    (3, 'Brake repair',    'Front brake pads and discs replaced; road-tested.', 20, NULL, 4850.00, 'Completed', NULL, NULL),
    (4, 'Repair (from inspection)', 'Horn: weak and intermittent', 8, NULL, NULL, 'Pending', NULL, NULL),
    (6, 'Repair (from inspection)', 'Mirrors: nearside cracked; Windscreen and wipers: wiper blades worn; Seats and seatbelts: two seatbelt buckles loose', 5, NULL, 1240.00, 'In Progress', NULL, NULL),
    (7, 'Tyre replacement', 'Two rear tyres replaced after uneven wear; wheel alignment booked.', 1, NULL, 5600.00, 'In Progress', NULL, NULL),
    (5, 'Routine service', 'Routine service - 10 of 10 tasks done.', 30, 60,  2480.00, 'Completed', NULL, NULL);

DECLARE @JobNo INT = 1, @MaxJob INT = (SELECT MAX(JobNo) FROM @Jobs);
WHILE @JobNo <= @MaxJob
BEGIN
    INSERT INTO dbo.Maintenance (BusID, MaintenanceType, Description, MaintenanceDate, NextServiceDate, Cost, Status, ConditionRating)
    SELECT b.BusID, j.JobType, j.Descr, DATEADD(DAY, -j.DaysAgo, @Today),
           CASE WHEN j.NextDays IS NULL THEN NULL ELSE DATEADD(DAY, j.NextDays, @Today) END,
           j.Cost, j.Status, j.Rating
    FROM   @Jobs j INNER JOIN @Bus b ON b.Seq = j.BusSeq
    WHERE  j.JobNo = @JobNo;

    DECLARE @MaintID INT = SCOPE_IDENTITY();

    IF (SELECT JobType FROM @Jobs WHERE JobNo = @JobNo) = 'Inspection'
        INSERT INTO dbo.ChecklistResults (MaintenanceID, ItemName, Result, Note)
        SELECT @MaintID, i.ItemName,
               CASE WHEN '|' + ISNULL(j.FailedItems, '') + '|' LIKE '%|' + i.ItemName + '|%' THEN 'Fail' ELSE 'Pass' END,
               CASE i.ItemName
                    WHEN 'Horn' THEN CASE WHEN j.FailedItems LIKE '%Horn%' THEN 'weak and intermittent' END
                    WHEN 'Mirrors' THEN CASE WHEN j.FailedItems LIKE '%Mirrors%' THEN 'nearside cracked' END
                    WHEN 'Windscreen and wipers' THEN CASE WHEN j.FailedItems LIKE '%Windscreen%' THEN 'wiper blades worn' END
                    WHEN 'Seats and seatbelts' THEN CASE WHEN j.FailedItems LIKE '%Seats%' THEN 'two seatbelt buckles loose' END
               END
        FROM   @InspItems i CROSS JOIN @Jobs j
        WHERE  j.JobNo = @JobNo
        ORDER BY i.Ord;

    IF (SELECT JobType FROM @Jobs WHERE JobNo = @JobNo) = 'Routine service'
        INSERT INTO dbo.ChecklistResults (MaintenanceID, ItemName, Result, Note)
        SELECT @MaintID, s.ItemName, 'Pass', NULL FROM @SvcItems s;

    SET @JobNo = @JobNo + 1;
END

-- =====================================================================
--  11. DRIVER ISSUE REPORTS (all resolved, so the passenger alerts start
--      empty and the live reports in the demonstration stand out)
-- =====================================================================
DECLARE @Reports TABLE (TripNo INT, RType VARCHAR(100), Descr VARCHAR(500), ResolverID INT, Notes VARCHAR(500), HoursToResolve INT);

INSERT INTO @Reports
SELECT TOP (1) t.TripNo, 'Breakdown', 'Engine warning light came on near Amalinda; the bus lost power on the hill.',
       @MechanicID, 'Faulty coolant temperature sensor replaced and the bus road-tested. Back in service.', 26
FROM   #Trips t WHERE t.Status = 'Completed' AND t.TripDate < @Today AND t.RouteSeq = 1
ORDER BY t.TripDate;

INSERT INTO @Reports
SELECT TOP (1) t.TripNo, 'Delay', 'Roadworks on Fleet Street held the bus for about 15 minutes; passengers were informed.',
       @MainAdminID, 'Roadworks confirmed with the municipality; the morning departure time is under review for next week.', 5
FROM   #Trips t WHERE t.Status = 'Completed' AND t.TripDate < @Today AND t.RouteSeq = 2
ORDER BY t.TripDate DESC;

INSERT INTO @Reports
SELECT TOP (1) t.TripNo, 'Fuel Problem', 'Fuel gauge stays on a quarter tank even after a full fill.',
       @MechanicID, 'Fuel level sender unit replaced; the gauge now reads correctly.', 30
FROM   #Trips t WHERE t.Status = 'Completed' AND t.TripDate < @Today AND t.RouteSeq = 3
ORDER BY t.TripDate;

INSERT INTO @Reports
SELECT TOP (1) t.TripNo, 'Other', 'A student left a backpack on the bus on the afternoon run home from campus.',
       @ClerkID, 'Backpack handed in at the depot counter and collected by the student the next morning.', 18
FROM   #Trips t WHERE t.Status = 'Completed' AND t.TripDate < @Today AND t.RouteSeq >= 5
ORDER BY t.TripDate;

INSERT INTO dbo.DriverReports (DriverID, ScheduleID, ReportType, Description, ReportDate, Status,
                               ResolvedByUserID, ResolvedAt, ResolutionNotes)
SELECT d.DriverID, t.ScheduleID, r.RType, r.Descr, s.CompletedAt, 'Resolved',
       r.ResolverID,
       CASE WHEN DATEADD(HOUR, r.HoursToResolve, s.CompletedAt) > @Now
            THEN DATEADD(MINUTE, -30, @Now)
            ELSE DATEADD(HOUR, r.HoursToResolve, s.CompletedAt) END,
       r.Notes
FROM   @Reports r
       INNER JOIN #Trips t ON t.TripNo = r.TripNo
       INNER JOIN @Drv d ON d.Seq = t.DriverSeq
       INNER JOIN dbo.Schedules s ON s.ScheduleID = t.ScheduleID;

-- =====================================================================
--  12. AUDIT LOG - the set-up the administrators did, in their own words
--      (the same wording the pages write)
-- =====================================================================
INSERT INTO dbo.AuditLogs (UserID, ActionPerformed, ActionDate)
SELECT @MainAdminID, 'Registered driver: ' + u.FullName + ' (' + u.Email + ')', u.DateCreated
FROM   dbo.Users u INNER JOIN @Drv d ON d.UserID = u.UserID
UNION ALL
SELECT @MainAdminID, 'Created user: zukile.mpofu@fortebus.local (Maintenance)', DATEADD(DAY, -57, @Now)
UNION ALL
SELECT @MainAdminID, 'Created user: nomvula.jacobs@fortebus.local (System Administrator)', DATEADD(DAY, -60, @Now)
UNION ALL
SELECT @MechanicID, 'Inspection recorded for bus FB-104 - Fair', DATEADD(DAY, -8, @Now)
UNION ALL
SELECT @MechanicID, 'Inspection recorded for bus FB-106 - Poor', DATEADD(DAY, -5, @Now)
UNION ALL
SELECT r.ResolvedByUserID, 'Resolved driver report #' + CAST(r.ReportID AS VARCHAR(10)) + ': ' + r.ResolutionNotes, r.ResolvedAt
FROM   dbo.DriverReports r
UNION ALL
SELECT @ClerkID, 'Counter sale: ticket ' + tk.TicketReference + ' on schedule ' + CAST(tk.ScheduleID AS VARCHAR(10)), tk.PaidAt
FROM   dbo.Tickets tk
WHERE  tk.PaymentMethod = 'Cash at counter' AND tk.PaymentReference IS NULL;

COMMIT TRANSACTION;
PRINT 'Demonstration data committed.';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    PRINT '======================================================================';
    PRINT ' FAILED - everything was rolled back. The database is unchanged.';
    PRINT ' ' + ERROR_MESSAGE();
    PRINT '======================================================================';
END CATCH
GO

IF OBJECT_ID('dbo.tmp_DemoHmacSha256') IS NOT NULL DROP FUNCTION dbo.tmp_DemoHmacSha256;
GO

-- ---------------------------------------------------------------------
--  WHAT THE DEPOT NOW HOLDS
-- ---------------------------------------------------------------------
SELECT 'Students'       AS Records, COUNT(*) AS Total FROM dbo.StudentRegistry
UNION ALL SELECT 'Buses',          COUNT(*) FROM dbo.Buses
UNION ALL SELECT 'Routes',         COUNT(*) FROM dbo.Routes WHERE ISNULL(IsActive, 1) = 1
UNION ALL SELECT 'Trips',          COUNT(*) FROM dbo.Schedules
UNION ALL SELECT 'Tickets',        COUNT(*) FROM dbo.Tickets
UNION ALL SELECT 'Fuel fills',     COUNT(*) FROM dbo.FuelLogs
UNION ALL SELECT 'Maintenance',    COUNT(*) FROM dbo.Maintenance
UNION ALL SELECT 'Driver reports', COUNT(*) FROM dbo.DriverReports
UNION ALL SELECT 'User accounts',  COUNT(*) FROM dbo.Users;

-- Last accepted odometer reading per bus: a live fuel entry must be higher
-- than this to be Verified (use it when preparing the fuel slips).
SELECT b.BusNumber, MAX(f.OdometerReading) AS LastOdometerKm
FROM   dbo.Buses b
       LEFT JOIN dbo.FuelLogs f ON f.BusID = b.BusID AND f.VerificationStatus <> 'Rejected'
GROUP BY b.BusNumber
ORDER BY b.BusNumber;

-- Today's demonstration trips
SELECT CASE WHEN s.DepartureTime = (SELECT MIN(DepartureTime) FROM dbo.Schedules
                                    WHERE DepartureDate = CAST(GETDATE() AS DATE) AND Status = 'Scheduled')
            THEN 'Demo trip A' ELSE 'Demo trip B' END AS Trip,
       r.RouteName, b.BusNumber, u.FullName AS Driver, u.Email AS DriverLogin,
       s.DepartureTime, s.ArrivalTime
FROM   dbo.Schedules s
       INNER JOIN dbo.Routes r ON r.RouteID = s.RouteID
       INNER JOIN dbo.Buses b ON b.BusID = s.BusID
       INNER JOIN dbo.Drivers d ON d.DriverID = s.DriverID
       INNER JOIN dbo.Users u ON u.UserID = d.UserID
WHERE  s.DepartureDate = CAST(GETDATE() AS DATE) AND s.Status = 'Scheduled'
ORDER BY s.DepartureTime;
GO
