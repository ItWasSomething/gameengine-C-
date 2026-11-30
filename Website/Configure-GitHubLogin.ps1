param(
    [uri]$SiteUrl = 'http://localhost:5080'
)

$ErrorActionPreference = 'Stop'
if (!$SiteUrl.IsAbsoluteUri -or $SiteUrl.Scheme -notin @('http', 'https') -or $SiteUrl.AbsolutePath -ne '/' -or $SiteUrl.Query -or $SiteUrl.Fragment -or $SiteUrl.UserInfo) {
    throw 'SiteUrl must be a site origin, such as http://localhost:5080 or https://games.example.com.'
}
$siteOrigin = $SiteUrl.GetLeftPart([UriPartial]::Authority)

Write-Host 'Register an OAuth app at https://github.com/settings/applications/new'
Write-Host 'Application name: MyEngine Games (local)'
Write-Host "Homepage URL: $siteOrigin"
Write-Host "Authorization callback URL: $siteOrigin/signin-github"

$clientId = (Read-Host 'GitHub OAuth Client ID').Trim()
if ([string]::IsNullOrWhiteSpace($clientId)) { throw 'A Client ID is required.' }
$clientSecret = Read-Host 'GitHub OAuth Client Secret' -AsSecureString
if ($clientSecret.Length -eq 0) { throw 'A Client Secret is required.' }

$secretPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($clientSecret)
try {
    $settings = @{
        'GitHub:ClientId' = $clientId
        'GitHub:ClientSecret' = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($secretPointer)
    } | ConvertTo-Json -Compress
    $project = Join-Path $PSScriptRoot 'Server/Server.csproj'
    $settings | dotnet user-secrets set --project $project
    if ($LASTEXITCODE -ne 0) { throw 'Could not save the GitHub OAuth settings.' }
} finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($secretPointer)
    $settings = $null
    $clientSecret.Dispose()
}

Write-Host "Restart the site in Development and sign in at $siteOrigin/login."
