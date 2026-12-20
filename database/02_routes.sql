-- =====================================================================
--  02_routes.sql
--  Forte Bus Depot & Transit Management System - the eight university routes
--
--  Run after 01_schema.sql. The depot serves University of Fort Hare students
--  in East London, so every route runs between the depot, a residential area
--  and the UFH East London campus:
--
--    TO CAMPUS (morning)      Depot -> residential area -> UFH
--    FROM CAMPUS (afternoon)  Depot -> UFH -> residential area
--
--  Each route gets its ordered stops in RouteStops, so it can be drawn on the
--  driver and passenger maps straight away. Safe to run more than once.
--
--  ABOUT THESE COORDINATES
--    Approximate positions for real East London places - good enough for
--    the map to look right, but not surveyed. The UFH East London campus
--    point is placed in the CBD near Fleet Street and Oxford Street. To
--    correct any point: right-click the spot in Google Maps, copy the
--    lat/long, and UPDATE the row in RouteStops.
--
--  ABOUT THE DISTANCES
--    Straight-line distance along the listed stops, plus 25% for road
--    distance. That is exactly what the Manage Routes map picker computes,
--    so a route edited in the UI and a route seeded here agree. Durations
--    are that distance at 45 km/h, rounded up to 5 minutes.
-- =====================================================================

-- Required for the filtered unique indexes (older sqlcmd turns these off by default).
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

USE ForteBusDepotDB;
GO

SET NOCOUNT ON;
GO

-- ---------------------------------------------------------------------
-- 1. The university network
-- ---------------------------------------------------------------------
DECLARE @LocalRoutes TABLE (
    RouteName   VARCHAR(100),
    StartName   VARCHAR(100),
    EndName     VARCHAR(100),
    Duration    VARCHAR(50),
    DistanceKM  DECIMAL(10,2)
);

INSERT INTO @LocalRoutes (RouteName, StartName, EndName, Duration, DistanceKM) VALUES
    -- to campus
    ('Amalinda & Duncan Village to UFH', 'Forte Bus Depot', 'UFH East London Campus', '15 min', 10.95),
    ('Beacon Bay & Nahoon to UFH',       'Forte Bus Depot', 'UFH East London Campus', '30 min', 18.76),
    ('Southernwood & Quigney to UFH',    'Forte Bus Depot', 'UFH East London Campus', '15 min',  8.99),
    ('Vincent to UFH',                   'Forte Bus Depot', 'UFH East London Campus', '10 min',  6.30),
    -- from campus
    ('UFH to Amalinda & Duncan Village', 'Forte Bus Depot', 'Amalinda',               '20 min', 12.74),
    ('UFH to Beacon Bay & Nahoon',       'Forte Bus Depot', 'Beacon Bay',             '25 min', 15.55),
    ('UFH to Southernwood & Quigney',    'Forte Bus Depot', 'Southernwood',           '15 min', 10.11),
    ('UFH to Vincent',                   'Forte Bus Depot', 'Vincent',                '15 min',  9.09);

INSERT INTO dbo.Routes (RouteName, StartLocation, EndLocation, EstimatedDuration, DistanceKM, IsActive)
SELECT lr.RouteName, lr.StartName, lr.EndName, lr.Duration, lr.DistanceKM, 1
FROM   @LocalRoutes lr
WHERE  NOT EXISTS (SELECT 1 FROM dbo.Routes r WHERE r.RouteName = lr.RouteName);

PRINT '  + university routes inserted: ' + CAST(@@ROWCOUNT AS VARCHAR(10));
GO

-- A town route runs at the schema default of 45 km/h. Stated explicitly so a
-- database that was seeded with the 80 km/h intercity value is corrected.
UPDATE dbo.Routes
   SET AverageSpeedKph = 45.00
 WHERE RouteName LIKE '%UFH%';
GO

-- ---------------------------------------------------------------------
-- 2. Stops
--
--    StopOrder 1 is the start and the highest StopOrder is the
--    destination - that is the whole convention. Manage Routes writes the
--    same shape, and Handlers/TripTracking.ashx reads it for both maps.
-- ---------------------------------------------------------------------
DECLARE @Stops TABLE (
    RouteName VARCHAR(100),
    StopName  VARCHAR(100),
    Latitude  DECIMAL(9,6),
    Longitude DECIMAL(9,6),
    StopOrder INT
);

INSERT INTO @Stops (RouteName, StopName, Latitude, Longitude, StopOrder) VALUES
    -- to campus: depot -> residential area -> UFH
    ('Amalinda & Duncan Village to UFH', 'Forte Bus Depot',        -32.976500, 27.888000, 1),
    ('Amalinda & Duncan Village to UFH', 'Amalinda',               -32.982200, 27.857000, 2),
    ('Amalinda & Duncan Village to UFH', 'Duncan Village',         -32.984600, 27.871200, 3),
    ('Amalinda & Duncan Village to UFH', 'UFH East London Campus', -33.013600, 27.904100, 4),

    ('Beacon Bay & Nahoon to UFH',       'Forte Bus Depot',        -32.976500, 27.888000, 1),
    ('Beacon Bay & Nahoon to UFH',       'Beacon Bay',             -32.960000, 27.960000, 2),
    ('Beacon Bay & Nahoon to UFH',       'Nahoon',                 -32.988000, 27.941000, 3),
    ('Beacon Bay & Nahoon to UFH',       'UFH East London Campus', -33.013600, 27.904100, 4),

    ('Southernwood & Quigney to UFH',    'Forte Bus Depot',        -32.976500, 27.888000, 1),
    ('Southernwood & Quigney to UFH',    'Southernwood',           -33.006000, 27.901000, 2),
    ('Southernwood & Quigney to UFH',    'Quigney',                -33.021000, 27.917000, 3),
    ('Southernwood & Quigney to UFH',    'UFH East London Campus', -33.013600, 27.904100, 4),

    ('Vincent to UFH',                   'Forte Bus Depot',        -32.976500, 27.888000, 1),
    ('Vincent to UFH',                   'Vincent',                -32.987800, 27.906800, 2),
    ('Vincent to UFH',                   'UFH East London Campus', -33.013600, 27.904100, 3),

    -- from campus: depot -> UFH -> residential area
    ('UFH to Amalinda & Duncan Village', 'Forte Bus Depot',        -32.976500, 27.888000, 1),
    ('UFH to Amalinda & Duncan Village', 'UFH East London Campus', -33.013600, 27.904100, 2),
    ('UFH to Amalinda & Duncan Village', 'Duncan Village',         -32.984600, 27.871200, 3),
    ('UFH to Amalinda & Duncan Village', 'Amalinda',               -32.982200, 27.857000, 4),

    ('UFH to Beacon Bay & Nahoon',       'Forte Bus Depot',        -32.976500, 27.888000, 1),
    ('UFH to Beacon Bay & Nahoon',       'UFH East London Campus', -33.013600, 27.904100, 2),
    ('UFH to Beacon Bay & Nahoon',       'Nahoon',                 -32.988000, 27.941000, 3),
    ('UFH to Beacon Bay & Nahoon',       'Beacon Bay',             -32.960000, 27.960000, 4),

    ('UFH to Southernwood & Quigney',    'Forte Bus Depot',        -32.976500, 27.888000, 1),
    ('UFH to Southernwood & Quigney',    'UFH East London Campus', -33.013600, 27.904100, 2),
    ('UFH to Southernwood & Quigney',    'Quigney',                -33.021000, 27.917000, 3),
    ('UFH to Southernwood & Quigney',    'Southernwood',           -33.006000, 27.901000, 4),

    ('UFH to Vincent',                   'Forte Bus Depot',        -32.976500, 27.888000, 1),
    ('UFH to Vincent',                   'UFH East London Campus', -33.013600, 27.904100, 2),
    ('UFH to Vincent',                   'Vincent',                -32.987800, 27.906800, 3);

-- Only for routes that have no stops yet, so re-running this cannot duplicate
-- a line or overwrite stops an administrator has since adjusted on the map.
INSERT INTO dbo.RouteStops (RouteID, StopName, Latitude, Longitude, StopOrder)
SELECT r.RouteID, s.StopName, s.Latitude, s.Longitude, s.StopOrder
FROM   @Stops s
       INNER JOIN dbo.Routes r ON r.RouteName = s.RouteName
WHERE  NOT EXISTS (SELECT 1 FROM dbo.RouteStops rs WHERE rs.RouteID = r.RouteID);

PRINT '  + stops inserted: ' + CAST(@@ROWCOUNT AS VARCHAR(10));
GO

-- ---------------------------------------------------------------------
-- 3. What the depot now looks like
-- ---------------------------------------------------------------------
SELECT r.RouteID,
       r.RouteName,
       r.StartLocation,
       r.EndLocation,
       r.DistanceKM,
       r.AverageSpeedKph,
       r.IsActive,
       (SELECT COUNT(*) FROM dbo.RouteStops s WHERE s.RouteID = r.RouteID) AS Stops
FROM   dbo.Routes r
ORDER BY r.IsActive DESC, r.RouteName;
GO

PRINT '--- University routes applied. The eight ACTIVE routes above should show 3 or 4 stops. ---';
PRINT '--- A route showing 0 stops cannot be drawn on a map: open it in Manage Routes and place its stops. ---';
GO
