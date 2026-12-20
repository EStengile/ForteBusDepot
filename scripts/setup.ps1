<#
.SYNOPSIS
    Sets up Forte Bus Depot for local development: creates the signing-key secrets file
    and builds the database with demo data.

.DESCRIPTION
    1. Creates src\ForteBusDepot.Web\Web.secrets.config with a random TicketSigningKey
       (only if the file does not exist yet).
    2. Runs database\01_schema.sql, 02_routes.sql and 03_demo_data.sql with sqlcmd.
       01_schema.sql DROPS and recreates the ForteBusDepotDB database.

    Run it again whenever you want fresh demo data: the demo trips are created
    relative to today's date.

.PARAMETER Server
    SQL Server instance. Default: (localdb)\MSSQLLocalDB, installed with Visual Studio.
    Use .\SQLEXPRESS for SQL Server Express; this machine's Web.secrets.config gets a
    connection string override to match (Web.config keeps the LocalDB default).

.PARAMETER Force
    Rebuild the database without asking, even if it already exists.

.EXAMPLE
    .\scripts\setup.ps1
.EXAMPLE
    .\scripts\setup.ps1 -Server ".\SQLEXPRESS" -Force
#>
[CmdletBinding()]
param(
    [string]$Server = "(localdb)\MSSQLLocalDB",
    [switch]$Force
)

$ErrorActionPreference = "Stop"
$root      = Split-Path -Parent $PSScriptRoot
$webDir    = Join-Path $root "src\ForteBusDepot.Web"
$secrets   = Join-Path $webDir "Web.secrets.config"
$webConfig = Join-Path $webDir "Web.config"
$database  = Join-Path $root "database"

function Write-Step($text) { Write-Host "`n==> $text" -ForegroundColor Cyan }

# --- 0. sqlcmd ---------------------------------------------------------------
if (-not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) {
    throw "sqlcmd was not found. Install the SQL Server command-line tools (https://learn.microsoft.com/sql/tools/sqlcmd/sqlcmd-utility), or run the three scripts in database\ by hand (see README)."
}

if ($Server -like "(localdb)*") {
    # Start the LocalDB instance if it is not running yet.
    $instance = $Server -replace '^\(localdb\)\\', ''
    if (Get-Command sqllocaldb -ErrorAction SilentlyContinue) { sqllocaldb start $instance | Out-Null }
}

# --- 1. Secrets file -----------------------------------------------------------
Write-Step "Ticket signing key"
if (Test-Path $secrets) {
    Write-Host "Web.secrets.config already exists; keeping its key."
} else {
    $bytes = New-Object byte[] 48
    [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    $key = [Convert]::ToBase64String($bytes)        # 64 characters
    @"
<?xml version="1.0" encoding="utf-8"?>
<!-- Created by scripts\setup.ps1. Git-ignored: never commit this file. -->
<appSettings>
  <add key="TicketSigningKey" value="$key" />
</appSettings>
"@ | Set-Content -Path $secrets -Encoding UTF8
    Write-Host "Created Web.secrets.config with a new random key."
}

[xml]$secretsXml = Get-Content $secrets
$signingKey = ($secretsXml.appSettings.add | Where-Object { $_.key -eq "TicketSigningKey" }).value
if ([string]::IsNullOrWhiteSpace($signingKey) -or $signingKey.Length -lt 32 -or $signingKey.Length -gt 64 -or $signingKey.StartsWith("replace-with")) {
    throw "TicketSigningKey in Web.secrets.config must be 32 to 64 characters long. Delete the file and run this script again to generate one."
}

# --- 2. Connection string --------------------------------------------------------
# Web.config keeps the LocalDB default; another server is set as a local override in the
# git-ignored Web.secrets.config, which DbConfig.cs reads first.
if ($Server -ne "(localdb)\MSSQLLocalDB") {
    Write-Step "Pointing this machine at $Server (Web.secrets.config)"
    $node = $secretsXml.appSettings.add | Where-Object { $_.key -eq "ConnectionStrings:ForteBusDB" }
    if (-not $node) {
        $node = $secretsXml.CreateElement("add")
        $node.SetAttribute("key", "ConnectionStrings:ForteBusDB")
        [void]$secretsXml.appSettings.AppendChild($node)
    }
    $node.SetAttribute("value", "Data Source=$Server;Initial Catalog=ForteBusDepotDB;Integrated Security=True;TrustServerCertificate=True")
    $secretsXml.Save($secrets)
}

# --- 3. Database -----------------------------------------------------------------
$exists = sqlcmd -S $Server -E -C -h -1 -W -Q "SET NOCOUNT ON; SELECT CASE WHEN DB_ID('ForteBusDepotDB') IS NULL THEN 0 ELSE 1 END"
if ($LASTEXITCODE -ne 0) { throw "Could not connect to $Server. Is SQL Server running?" }

if (($exists | Select-Object -First 1).Trim() -eq "1" -and -not $Force) {
    $answer = Read-Host "ForteBusDepotDB already exists on $Server. Delete it and rebuild it with fresh demo data? (y/N)"
    if ($answer -notmatch '^(y|yes)$') { Write-Host "Nothing was changed."; exit 0 }
}

$scripts = @("01_schema.sql", "02_routes.sql", "03_demo_data.sql")
foreach ($script in $scripts) {
    Write-Step "Running database\$script"
    $path = Join-Path $database $script
    if ($script -eq "03_demo_data.sql") {
        sqlcmd -S $Server -E -C -I -b -i $path -v SigningKey="$signingKey"
    } else {
        sqlcmd -S $Server -E -C -I -b -i $path
    }
    if ($LASTEXITCODE -ne 0) { throw "$script failed (sqlcmd exit code $LASTEXITCODE)." }
}

Write-Step "Done"
Write-Host @"
Open ForteBusDepot.sln in Visual Studio and press F5.

Demo sign-ins (password Demo@1234 for all):
  System Administrator  admin@fortebus.local
  Bus Driver            sipho.ndlovu@fortebus.local
  Maintenance Staff     zukile.mpofu@fortebus.local
  Passenger             202401101@ufh.ac.za
"@
