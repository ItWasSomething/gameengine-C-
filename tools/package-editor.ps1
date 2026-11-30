# Packages the MyEngine editor as a downloadable Windows zip:
#
#   MyEngine/
#   ├─ MyEngine.exe            the editor (renamed apphost; still loads Editor.dll)
#   ├─ (.NET runtime + engine, Roslyn, ImGui dlls, Shaders/, Assets/)
#   ├─ Player/                 ready-built game player — File → Build Game copies
#   │                          it, so making a game needs no .NET SDK
#   ├─ SampleProject/          the demo project shown in the Project Hub
#   ├─ Samples/Movement Shooter/  the FPS wave shooter, ready to play
#   └─ README.txt
#
# Usage (repo root):  powershell -File tools/package-editor.ps1 -Version 0.1.0
# Output:             artifacts/editor-dist/MyEngine-Editor-win64.zip
#
# Not a single-file exe on purpose: the script compiler hands Roslyn the real
# .dll files on disk (ScriptCompiler / ScriptSystem), which single-file
# publishing would hide inside the exe.
param([string]$Version = '0.1.0')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root 'artifacts/editor-dist'
$app = Join-Path $out 'MyEngine'
if (Test-Path $out) { Remove-Item -Recurse -Force $out }
New-Item -ItemType Directory -Force -Path $app | Out-Null

function Publish([string]$project, [string]$target) {
    & dotnet publish (Join-Path $root $project) -c Release -r win-x64 --self-contained true `
        -o $target -nologo -p:DebugType=None -p:Version=$Version
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish $project failed ($LASTEXITCODE)" }
}

Write-Host '== Editor'
Publish 'Editor/Editor.csproj' $app
# Rename only the apphost. Never use -p:AssemblyName: Engine has
# [InternalsVisibleTo("Editor")], which needs the assembly to stay "Editor".
Move-Item (Join-Path $app 'Editor.exe') (Join-Path $app 'MyEngine.exe')

Write-Host '== Game player'
Publish 'Game/Game.csproj' (Join-Path $app 'Player')

Write-Host '== Sample project'
$sampleFrom = Join-Path $root 'SampleProject'
$sampleTo = Join-Path $app 'SampleProject'
# Only the project's own files: generated Library/, builds, the IntelliSense
# csproj and editor recovery/layout files are recreated on first open.
Get-ChildItem $sampleFrom -Recurse -File | Where-Object {
    $rel = $_.FullName.Substring($sampleFrom.Length + 1)
    -not ($rel -like 'Library\*' -or $rel -like 'Builds\*' -or $rel -like 'Screenshots\*' -or
          $_.Name -eq 'Assembly-CSharp.csproj' -or $_.Name -like '*.recovery.scene' -or $_.Name -like 'editor_layout*.ini')
} | ForEach-Object {
    $target = Join-Path $sampleTo $_.FullName.Substring($sampleFrom.Length + 1)
    New-Item -ItemType Directory -Force -Path (Split-Path $target) | Out-Null
    Copy-Item $_.FullName $target
}

Write-Host '== Sample game: Movement Shooter'
# The FPS wave shooter is engine code (Engine/Fps), not an editor project, so
# it ships as a ready-to-play game: a copy of the player whose game.json says
# "mode": "fps" (Game/Program.cs). A full copy rather than a shortcut, so the
# folder can be zipped and shared on its own.
$shooter = Join-Path $app 'Samples/Movement Shooter'
Copy-Item -Recurse (Join-Path $app 'Player') $shooter
Move-Item (Join-Path $shooter 'Game.exe') (Join-Path $shooter 'Movement Shooter.exe')
'{ "name": "Movement Shooter", "mode": "fps" }' | Set-Content -Encoding UTF8 (Join-Path $shooter 'game.json')
@"
Movement Shooter - a wave shooter made with MyEngine.

Run "Movement Shooter.exe". Survive endless waves in a retro arena.

WASD move - Shift sprint - mouse look - Space jump
Run along a wall to wall-run, jump off it to wall-jump. Rockets let you rocket-jump.
Left mouse fire - 1-4 or mouse wheel switch weapon - R reload - Esc pause
"@ | Set-Content -Encoding UTF8 (Join-Path $shooter 'README.txt')

@"
MyEngine $Version - a from-scratch C# game engine with a Unity-style editor.

Run MyEngine.exe. Nothing else to install (the .NET runtime is included).

- Project Hub: open the sample project or make a new one.
- Scripts: C# files in a project's Assets folder compile automatically.
- File > Build Game makes a .zip of your game that anyone can play.
- File > Publish to MyEngine Games uploads it to the website.
- Samples\Movement Shooter: a ready-to-play wave shooter made with the engine.

Windows 10/11, 64-bit, with an OpenGL 3.3 graphics driver.
Keep this folder together: MyEngine.exe needs the files next to it.
"@ | Set-Content -Encoding UTF8 (Join-Path $app 'README.txt')

Write-Host '== Zip'
$zip = Join-Path $out 'MyEngine-Editor-win64.zip'
# Antivirus often scans freshly published dlls for a moment and locks them, so retry.
Add-Type -AssemblyName System.IO.Compression.FileSystem
for ($try = 1; ; $try++) {
    try {
        if (Test-Path $zip) { Remove-Item $zip -Force }
        [System.IO.Compression.ZipFile]::CreateFromDirectory($app, $zip, 'Optimal', $true)
        break
    } catch {
        if ($try -ge 5) { throw }
        Write-Host "  zip attempt $try hit a locked file, retrying..."
        Start-Sleep -Seconds 3
    }
}
$mb = [math]::Round((Get-Item $zip).Length / 1MB, 1)
$hash = (Get-FileHash $zip -Algorithm SHA256).Hash
Write-Host "Done: $zip ($mb MB) SHA256 $hash"
