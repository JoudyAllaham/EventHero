# EventHero: put a NEW version of the code on IIS. Run it after you change the code, in PowerShell as Administrator:
#   powershell -ExecutionPolicy Bypass -File "C:\Users\ASUS\Desktop\EventHero-Deploy\update.ps1"
# It publishes both projects again, puts back the IIS settings, and restarts the sites.
# The database and its data stay as they are. (First time on a PC? Run setup-iis.ps1 instead.)

param([string]$Source = (Join-Path (Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)) "EventHero"))

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Import-Module WebAdministration
if (-not (Test-Path (Join-Path $Source "src\EventHero.API"))) { throw "Source code not found at $Source" }

# The IIS settings each site needs (publish writes a fresh web.config without them)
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

Write-Host "1/4 Stop the sites (so the files can be replaced)" -ForegroundColor Cyan
foreach ($p in "EventHeroAPI", "EventHeroWeb") {
    if (-not (Test-Path "IIS:\AppPools\$p")) { throw "The IIS sites are not there yet. Run setup-iis.ps1 first." }
    if ((Get-WebAppPoolState $p).Value -ne "Stopped") { Stop-WebAppPool $p }
}
Start-Sleep -Seconds 3

Write-Host "2/4 Publish the new code" -ForegroundColor Cyan
dotnet publish (Join-Path $Source "src\EventHero.API") -c Release -o (Join-Path $root "API")
if ($LASTEXITCODE -ne 0) { throw "Publish of the API failed." }
dotnet publish (Join-Path $Source "src\EventHero.Web") -c Release -o (Join-Path $root "Web")
if ($LASTEXITCODE -ne 0) { throw "Publish of the website failed." }

Write-Host "3/4 Put back the IIS settings" -ForegroundColor Cyan
Set-SiteSettings (Join-Path $root "API\web.config") @{
    "ASPNETCORE_ENVIRONMENT"              = "Development"
    "ConnectionStrings__DefaultConnection" = "Server=.\SQLEXPRESS;Database=EventHeroDB;Trusted_Connection=True;TrustServerCertificate=True"
    "Cors__WebOrigins__0"                  = "https://localhost:9443"
}
Set-SiteSettings (Join-Path $root "Web\web.config") @{
    "ASPNETCORE_ENVIRONMENT" = "Development"
    "Api__BaseUrl"           = "https://localhost:8443/"
}
Copy-Item (Join-Path $Source "Submission\Database\EventHeroDB.sql") $root -Force  # keep the folder ready for another PC

Write-Host "4/4 Start again" -ForegroundColor Cyan
Start-WebAppPool EventHeroAPI; Start-WebAppPool EventHeroWeb
# The first start can take a few seconds: try up to 6 times
$up = $false
foreach ($try in 1..6) {
    try { Invoke-WebRequest "https://localhost:8443/swagger/index.html" -UseBasicParsing -TimeoutSec 60 | Out-Null; $up = $true; break }
    catch { Start-Sleep -Seconds 5 }
}
if (-not $up) { Write-Host "The API did not start. Open https://localhost:8443/swagger to see why." -ForegroundColor Red; exit 1 }

Write-Host ""
Write-Host "Done. The new version is live: https://localhost:9443" -ForegroundColor Green
Start-Process "https://localhost:9443"
