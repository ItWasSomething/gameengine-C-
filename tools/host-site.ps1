# Hosts MyEngine Games on this PC and puts it on the internet through a free
# Cloudflare quick tunnel (no router/port setup, HTTPS included).
#
#   powershell -File tools/host-site.ps1                 # run (Ctrl+C stops)
#   powershell -File tools/host-site.ps1 -Rebuild        # rebuild client+server first
#   powershell -File tools/host-site.ps1 -ReuseTunnel    # restart the site, keep the same address
#
# Everything lives in %LOCALAPPDATA%\MyEngineGames:
#   app\            the published server (+ React site in wwwroot)
#   data\           site.db + uploads  <- back this up
#   secrets.json    optional: {"GitHubClientId":"...","GitHubClientSecret":"...","Admins":"yourname"}
#   current-url.txt the public address of the running tunnel
#
# A *quick* tunnel's address changes every time this script starts. GitHub
# sign-in only works for the address registered in your GitHub OAuth app, so
# after a restart update the app's URLs (or set up a named tunnel for a
# permanent address — see Website/README.md).
param([switch]$Rebuild, [switch]$ReuseTunnel, [int]$Port = 8080)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$home_ = Join-Path $env:LOCALAPPDATA 'MyEngineGames'
$app = Join-Path $home_ 'app'
$data = Join-Path $home_ 'data'
New-Item -ItemType Directory -Force -Path $data | Out-Null

if ($Rebuild -or -not (Test-Path (Join-Path $app 'Server.dll'))) {
    Write-Host '== Building the site'
    Push-Location (Join-Path $root 'Website/Client')
    $env:PATH = 'C:\Program Files\nodejs;' + $env:PATH
    & npm run build; if ($LASTEXITCODE -ne 0) { throw 'Client build failed' }
    Pop-Location
    & dotnet publish (Join-Path $root 'Website/Server') -c Release -o $app -nologo
    if ($LASTEXITCODE -ne 0) { throw 'Server publish failed' }
}

$cloudflared = @("${env:ProgramFiles(x86)}\cloudflared\cloudflared.exe", "$env:ProgramFiles\cloudflared\cloudflared.exe") |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $cloudflared) { throw 'cloudflared not found: winget install Cloudflare.cloudflared' }

$tunnel = $null
$url = $null
$urlFile = Join-Path $home_ 'current-url.txt'
if ($ReuseTunnel -and (Get-Process cloudflared -ErrorAction SilentlyContinue) -and (Test-Path $urlFile)) {
    # Keep the running tunnel (and its address, which the GitHub OAuth app knows).
    $url = (Get-Content $urlFile -Raw).Trim()
    Write-Host "== Reusing the running tunnel: $url"
} else {
    Write-Host '== Starting the tunnel'
    $log = Join-Path $home_ 'tunnel.log'
    Remove-Item $log -ErrorAction SilentlyContinue
    $tunnel = Start-Process $cloudflared -ArgumentList @('tunnel', '--no-autoupdate', '--url', "http://localhost:$Port", '--logfile', $log) -PassThru -WindowStyle Hidden
}
try {
    for ($i = 0; $i -lt 60 -and -not $url; $i++) {
        Start-Sleep -Seconds 1
        if (Test-Path $log) { $url = (Select-String -Path $log -Pattern 'https://[a-z0-9-]+\.trycloudflare\.com' | Select-Object -First 1).Matches.Value }
    }
    if (-not $url) { throw "The tunnel didn't report an address; see $log" }
    Set-Content -Path $urlFile -Value $url

    # Production settings. ForceOrigin: requests reach us as localhost, but
    # OAuth callbacks and cookies must use the public https address.
    $env:ASPNETCORE_ENVIRONMENT = 'Production'
    $env:ASPNETCORE_URLS = "http://localhost:$Port"
    $env:Site__DataPath = $data
    $env:Site__PublicUrl = $url
    $env:Site__ForceOrigin = $url
    $secrets = Join-Path $home_ 'secrets.json'
    if (Test-Path $secrets) {
        $s = Get-Content $secrets -Raw | ConvertFrom-Json
        if ($s.GitHubClientId) { $env:GitHub__ClientId = $s.GitHubClientId }
        if ($s.GitHubClientSecret) { $env:GitHub__ClientSecret = $s.GitHubClientSecret }
        if ($s.Admins) { $env:Site__Admins = $s.Admins }
    }

    Write-Host ''
    Write-Host "  MyEngine Games is live at  $url" -ForegroundColor Green
    Write-Host "  GitHub OAuth app -> Homepage URL: $url   Callback URL: $url/signin-github"
    Write-Host '  Ctrl+C to stop.'
    Write-Host ''
    # Run from the app folder: ASP.NET finds wwwroot (the pages) relative to
    # the current directory, so starting elsewhere serves the API but 404s pages.
    Push-Location $app
    try { & dotnet (Join-Path $app 'Server.dll') } finally { Pop-Location }
} finally {
    if ($tunnel -and -not $tunnel.HasExited) { Stop-Process -Id $tunnel.Id -Force }
}
