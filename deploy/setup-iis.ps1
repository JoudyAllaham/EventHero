# EventHero on IIS - run this ONCE in PowerShell as Administrator:
#   right-click PowerShell > Run as administrator, then:
#   powershell -ExecutionPolicy Bypass -File "C:\Users\ASUS\Desktop\EventHero-Deploy\setup-iis.ps1"
# It makes: the database on SQL Express, 2 IIS sites (API on https://localhost:8443, website on https://localhost:9443)
# and gives them the rights they need. Running it again is safe.

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$api  = Join-Path $root "API"
$web  = Join-Path $root "Web"
$sql  = Join-Path $root "EventHeroDB.sql"   # travels with this folder
Import-Module WebAdministration
foreach ($need in $api, $web, $sql) { if (-not (Test-Path $need)) { throw "Missing next to this script: $need (see HOW-TO-DEPLOY.txt)" } }

# The IIS settings each site needs: SQL Express, the ports, Development mode (Swagger + demo accounts)
function Set-SiteSettings([string]$configPath, [hashtable]$vars) {
    [xml]$x = Get-Content $configPath
    $core = $x.SelectSingleNode("//aspNetCore")
    $core.SetAttribute("stdoutLogEnabled", "true")
    $old = $core.SelectSingleNode("environmentVariables"); if ($old) { [void]$core.RemoveChild($old) }
    $list = $x.CreateElement("environmentVariables")
    foreach ($k in $vars.Keys) {
        $v = $x.CreateElement("environmentVariable"); $v.SetAttribute("name", $k); $v.SetAttribute("value", $vars[$k]); [void]$list.AppendChild($v)
    }
    [void]$core.AppendChild($list)
    $x.Save($configPath)
}
Set-SiteSettings (Join-Path $api "web.config") @{
    "ASPNETCORE_ENVIRONMENT"               = "Development"
    "ConnectionStrings__DefaultConnection" = "Server=.\SQLEXPRESS;Database=EventHeroDB;Trusted_Connection=True;TrustServerCertificate=True"
    "Cors__WebOrigins__0"                  = "https://localhost:9443"
}
Set-SiteSettings (Join-Path $web "web.config") @{
    "ASPNETCORE_ENVIRONMENT" = "Development"
    "Api__BaseUrl"           = "https://localhost:8443/"
}

# Runs a SQL command and stops the script if it fails
function Invoke-Sql([string[]]$sqlArgs) {
    & sqlcmd -S ".\SQLEXPRESS" -E -C -b -I @sqlArgs   # -I: QUOTED_IDENTIFIER ON, needed by the filtered indexes
    if ($LASTEXITCODE -ne 0) { throw "SQL step failed (see the message above)." }
}

Write-Host "0/5 Your Windows user can manage SQL Express?" -ForegroundColor Cyan
$me = "$env:USERDOMAIN\$env:USERNAME"
& sqlcmd -S ".\SQLEXPRESS" -E -C -b -Q "IF IS_SRVROLEMEMBER('sysadmin') = 0 RAISERROR('no', 16, 1)" 2>$null | Out-Null
if ($LASTEXITCODE -ne 0) {
    # SQL Express was installed by another user. A Windows admin may enter it once in "single user" mode
    # and make this user a SQL admin. Then SQL starts normally again.
    Write-Host "   Giving $me admin rights on SQL Express (SQL restarts twice)..." -ForegroundColor Yellow
    $svc = 'MSSQL$SQLEXPRESS'
    Stop-Service $svc -Force
    & net start $svc /m"SQLCMD" | Out-Null
    Start-Sleep -Seconds 5
    & sqlcmd -S ".\SQLEXPRESS" -E -C -b -Q "IF SUSER_ID('$me') IS NULL CREATE LOGIN [$me] FROM WINDOWS; ALTER SERVER ROLE sysadmin ADD MEMBER [$me];"
    $ok = $LASTEXITCODE -eq 0
    Stop-Service $svc -Force
    Start-Service $svc
    Start-Sleep -Seconds 5
    if (-not $ok) { throw "Could not give $me rights on SQL Express." }
}

Write-Host "1/5 Database on .\SQLEXPRESS" -ForegroundColor Cyan
Invoke-Sql @("-Q", "IF DB_ID('EventHeroDB') IS NULL CREATE DATABASE EventHeroDB")
Invoke-Sql @("-d", "EventHeroDB", "-i", $sql)

Write-Host "2/5 Certificate for https" -ForegroundColor Cyan
$cert = Get-ChildItem Cert:\LocalMachine\My | Where-Object { $_.Subject -eq "CN=localhost" -and $_.NotAfter -gt (Get-Date) } | Select-Object -First 1
if (-not $cert) { $cert = New-SelfSignedCertificate -DnsName "localhost" -CertStoreLocation Cert:\LocalMachine\My -FriendlyName "EventHero localhost" }
# Trust it, so the browser and the website (calling the API) accept it
$rootStore = New-Object System.Security.Cryptography.X509Certificates.X509Store("Root", "LocalMachine")
$rootStore.Open("ReadWrite"); $rootStore.Add($cert); $rootStore.Close()

Write-Host "3/5 App pools and sites" -ForegroundColor Cyan
foreach ($s in @(@{ Name = "EventHeroAPI"; Path = $api; Port = 8443 }, @{ Name = "EventHeroWeb"; Path = $web; Port = 9443 })) {
    if (-not (Test-Path "IIS:\AppPools\$($s.Name)")) { New-WebAppPool -Name $s.Name | Out-Null }
    Set-ItemProperty "IIS:\AppPools\$($s.Name)" -Name managedRuntimeVersion -Value ""
    Set-ItemProperty "IIS:\AppPools\$($s.Name)" -Name processModel.loadUserProfile -Value $true
    if (Get-Website -Name $s.Name) { Remove-Website -Name $s.Name }
    New-Website -Name $s.Name -PhysicalPath $s.Path -ApplicationPool $s.Name -Port $s.Port -Ssl -Force | Out-Null
    (Get-WebBinding -Name $s.Name -Protocol https).AddSslCertificate($cert.Thumbprint, "my")
    # The site may write its logs (and the API saves report photos in "uploads")
    New-Item -ItemType Directory -Force (Join-Path $s.Path "logs") | Out-Null
    icacls $s.Path /grant "IIS AppPool\$($s.Name):(OI)(CI)M" /T /Q | Out-Null
}

Write-Host "4/5 Database login for the API" -ForegroundColor Cyan
Invoke-Sql @("-d", "EventHeroDB", "-Q", "IF SUSER_ID('IIS APPPOOL\EventHeroAPI') IS NULL CREATE LOGIN [IIS APPPOOL\EventHeroAPI] FROM WINDOWS; IF USER_ID('IIS APPPOOL\EventHeroAPI') IS NULL CREATE USER [IIS APPPOOL\EventHeroAPI] FOR LOGIN [IIS APPPOOL\EventHeroAPI]; ALTER ROLE db_owner ADD MEMBER [IIS APPPOOL\EventHeroAPI];")
Restart-WebAppPool EventHeroAPI -ErrorAction SilentlyContinue  # retry the database with the new rights

Write-Host "5/5 Start" -ForegroundColor Cyan
Start-WebAppPool EventHeroAPI -ErrorAction SilentlyContinue; Start-WebAppPool EventHeroWeb -ErrorAction SilentlyContinue
Start-Website EventHeroAPI; Start-Website EventHeroWeb
# The first start can take a few seconds: try up to 6 times
$up = $false
foreach ($try in 1..6) {
    try { Invoke-WebRequest "https://localhost:8443/swagger/index.html" -UseBasicParsing -TimeoutSec 60 | Out-Null; $up = $true; break }
    catch { Start-Sleep -Seconds 5 }
}
if (-not $up) { Write-Host "The API did not start. Open https://localhost:8443/swagger to see why." -ForegroundColor Red; exit 1 }

Write-Host ""
Write-Host "Done." -ForegroundColor Green
Write-Host "API (Swagger): https://localhost:8443/swagger"
Write-Host "Website:       https://localhost:9443"
Start-Process "https://localhost:9443"
