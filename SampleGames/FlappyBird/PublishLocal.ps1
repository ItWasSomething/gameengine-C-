param([string]$SiteUrl = 'http://localhost:5080')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$buildPath = Join-Path $repoRoot 'artifacts\flappy-bird\FlappyBird-1.0.0-win64.zip'
$coverPath = Join-Path $repoRoot 'artifacts\flappy-bird\cover.png'
if (-not (Test-Path -LiteralPath $buildPath)) { throw 'Build ZIP missing. Publish and compress the player first.' }
$handler = [System.Net.Http.HttpClientHandler]::new()
$handler.CookieContainer = [System.Net.CookieContainer]::new()
$client = [System.Net.Http.HttpClient]::new($handler)
$client.BaseAddress = [Uri]$SiteUrl
$client.Timeout = [TimeSpan]::FromMinutes(5)
$client.DefaultRequestHeaders.Add('X-MyEngine', '1')
try {
    $providers = $client.GetStringAsync('/api/auth/providers').GetAwaiter().GetResult() | ConvertFrom-Json
    if (-not $providers.dev) { throw 'This script is only for the local Development site with dev sign-in enabled.' }
    $loginBody = [System.Net.Http.StringContent]::new('{"username":"myengine-demo"}',[System.Text.Encoding]::UTF8,'application/json')
    $login = $client.PostAsync('/auth/dev-login',$loginBody).GetAwaiter().GetResult()
    $login.EnsureSuccessStatusCode() | Out-Null
    $existing = $client.GetStringAsync('/api/me/games').GetAwaiter().GetResult() | ConvertFrom-Json
    if (@($existing | Where-Object { $_.title -eq 'Flappy Bird' }).Count -gt 0) { throw 'Flappy Bird is already published by this sample account; use the site to add a new version.' }
    $form = [System.Net.Http.MultipartFormDataContent]::new()
    $description = @'
A little bird. One more try.

Guide a tiny golden bird through an endless stream of mint-green pipes. Tap to climb, release to fall, and see how long you can keep the run alive. The pace builds as your score grows, and your personal best is saved between sessions.

CONTROLS
Space / Up arrow / left mouse click: start and flap.
P / Escape: pause or resume. R: reset.
After a crash, press once to reset and again to start your next run.

HOW TO PLAY
Download the ZIP, extract it, and open FlappyBird.exe. Windows x64. Self-contained: no separate .NET installation required. No network connection is required to play.

ABOUT THIS SAMPLE
An original Flappy Bird-style fan prototype with procedural artwork, created as a playable sample for the MyEngine Games website. This standalone Windows Forms build does not use the MyEngine renderer and includes no assets from the original Flappy Bird. Not affiliated with the original creator.
'@
    $fields = @{ title='Flappy Bird'; tagline='A little bird. One more try. Dodge the pipes and chase your personal best.'; description=$description; tags='arcade,2d,casual,score-attack'; version='1.0.0'; changelog='First playable Windows release: flap physics, pipe collisions, scoring, saved best score, pause, restart and original artwork.' }
    foreach ($entry in $fields.GetEnumerator()) { $form.Add([System.Net.Http.StringContent]::new($entry.Value),$entry.Key) }
    $buildStream = [System.IO.File]::OpenRead($buildPath)
    $coverStream = [System.IO.File]::OpenRead($coverPath)
    try {
        $buildContent = [System.Net.Http.StreamContent]::new($buildStream)
        $buildContent.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::new('application/zip')
        $form.Add($buildContent,'build','FlappyBird-1.0.0-win64.zip')
        $coverContent = [System.Net.Http.StreamContent]::new($coverStream)
        $coverContent.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::new('image/png')
        $form.Add($coverContent,'cover','flappy-bird.png')
        $response = $client.PostAsync('/api/games',$form).GetAwaiter().GetResult()
        $body = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
        if (-not $response.IsSuccessStatusCode) { throw "Upload failed ($($response.StatusCode)): $body" }
        $game = $body | ConvertFrom-Json
        Write-Output "$($SiteUrl.TrimEnd('/'))/games/$($game.slug)"
    } finally { $form.Dispose(); $buildStream.Dispose(); $coverStream.Dispose() }
} finally { $client.Dispose(); $handler.Dispose() }
