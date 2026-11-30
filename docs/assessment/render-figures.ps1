$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$figureDirectory = Join-Path $PSScriptRoot 'figures'
New-Item -ItemType Directory -Force -Path $figureDirectory | Out-Null
$script:font = New-Object System.Drawing.Font('Arial', 25)
$script:small = New-Object System.Drawing.Font('Arial', 20)
$script:heading = New-Object System.Drawing.Font('Arial', 34, [System.Drawing.FontStyle]::Bold)
$script:ink = [System.Drawing.Brushes]::Black
$script:line = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(65,83,105), 3)
$script:arrow = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(65,83,105), 3)
$script:arrow.CustomEndCap = New-Object System.Drawing.Drawing2D.AdjustableArrowCap(5,6)
$script:format = New-Object System.Drawing.StringFormat
$script:format.Alignment = [System.Drawing.StringAlignment]::Center
$script:format.LineAlignment = [System.Drawing.StringAlignment]::Center

function Board([int]$width, [int]$height, [string]$title) {
    $script:bitmap = New-Object System.Drawing.Bitmap($width,$height)
    $script:g = [System.Drawing.Graphics]::FromImage($script:bitmap)
    $script:g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $script:g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    $script:g.Clear([System.Drawing.Color]::White)
    $script:g.DrawString($title,$script:heading,$script:ink,[single]40,[single]22)
}
function Text([string]$text,[float]$x,[float]$y,[float]$width,[float]$height,[bool]$small=$false) {
    $chosen = if ($small) { $script:small } else { $script:font }
    $script:g.DrawString($text,$chosen,$script:ink,(New-Object System.Drawing.RectangleF($x,$y,$width,$height)),$script:format)
}
function Box([float]$x,[float]$y,[float]$width,[float]$height,[string]$text,[bool]$planned=$false) {
    $fill = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(236,241,247))
    $script:g.FillRectangle($fill,$x,$y,$width,$height)
    if ($planned) { $script:line.DashStyle = [System.Drawing.Drawing2D.DashStyle]::Dash }
    $script:g.DrawRectangle($script:line,$x,$y,$width,$height)
    $script:line.DashStyle = [System.Drawing.Drawing2D.DashStyle]::Solid
    Text $text ($x+10) ($y+8) ($width-20) ($height-16)
    $fill.Dispose()
}
function Arrow([float]$x1,[float]$y1,[float]$x2,[float]$y2,[string]$label='',[float]$lx=0,[float]$ly=0,[float]$lw=300) {
    $script:g.DrawLine($script:arrow,$x1,$y1,$x2,$y2)
    if ($label) {
        $script:g.FillRectangle([System.Drawing.Brushes]::White,$lx,$ly,$lw,[single]60)
        Text $label $lx $ly $lw 60 $true
    }
}
function Save([string]$name) {
    $script:bitmap.Save((Join-Path $figureDirectory $name),[System.Drawing.Imaging.ImageFormat]::Png)
    $script:g.Dispose(); $script:bitmap.Dispose()
}

Board 1800 1100 'System architecture - MyEngine Games'
Arrow 420 295 690 430 'HTTP / JSON + files' 435 315 240
Arrow 420 725 690 500 'Bearer token + files' 435 620 240
Arrow 890 230 890 380 'OAuth redirect / callback' 710 270 360
Arrow 1090 450 1240 450
Arrow 1450 450 1530 450
Arrow 1090 520 1320 800 'Uploads / download bytes' 1100 635 350
Arrow 890 900 890 560 'Forwarded HTTPS' 710 720 360
Box 70 220 350 150 "Browser`nReact + TypeScript"
Box 70 650 350 150 "MyEngine editor`nPublishing API client"
Box 690 80 400 150 "GitHub`nExternal identity provider"
Box 690 380 400 180 "ASP.NET Core API`nValidation / ownership`nCookie + bearer auth"
Box 1240 390 210 120 "EF Core`nQueries"
Box 1530 390 220 120 "SQLite`nMetadata"
Box 1320 730 430 150 "File store`nImages and ZIP builds"
Box 690 900 400 120 "Planned HTTPS proxy`nPublic hosting not evidenced" $true
Text 'Solid boxes describe the implemented local stack. Dashed box describes deployment design only.' 100 1030 1600 50 $true
Save 'architecture.png'

Board 1800 1210 'Conceptual data relationships (1 to many)'
Arrow 675 220 500 220 '1:N' 515 170 145
Arrow 1125 220 1300 220 '1:N' 1140 170 145
Arrow 900 340 900 520 'owns 1:N' 760 375 280
Arrow 675 620 500 620 '1:N' 515 565 145
Arrow 1125 620 1300 620 '1:N' 1140 565 145
Arrow 900 740 900 920 'releases 1:N' 740 790 320
Arrow 680 735 500 1000 'contains 1:N' 485 815 260
Arrow 1125 520 1300 340 'receives 1:N' 1135 385 260
$script:g.DrawLine($script:line,[single]680,[single]340,[single]560,[single]380)
$script:g.DrawLine($script:line,[single]560,[single]380,[single]560,[single]1080)
Arrow 560 1080 500 1080
Text 'writes 1:N' 505 740 180 65 $true
Box 675 120 450 220 "USER`nPK Id`nUnique Username / GitHubId"
Box 50 120 450 220 "API_TOKEN`nPK Id; FK UserId`nUnique TokenHash"
Box 1300 120 450 220 "LIKE`nPK UserId + GameId`nOne like per account/game"
Box 675 520 450 220 "GAME`nPK Id; FK OwnerId`nUnique Slug"
Box 50 520 450 220 "GAME_TAG`nPK GameId + Name`nNormalised tag text"
Box 1300 520 450 220 "SCREENSHOT`nPK Id; GameId`nPath / Order"
Box 50 920 450 220 "COMMENT`nPK Id; UserId / GameId`nBody / CreatedAt"
Box 675 920 450 220 "GAME_VERSION`nPK Id; FK GameId`nVersion / FilePath / Size"
Text 'Conceptual cardinality is not a claim that every foreign key is explicitly configured. See the data dictionary and enforcement caveats.' 80 1150 1640 55 $true
Save 'erd.png'

Board 1600 1570 'Editor device approval and publishing sequence'
foreach ($lane in @(220,800,1380)) {
    $script:line.DashStyle = [System.Drawing.Drawing2D.DashStyle]::Dash
    $script:g.DrawLine($script:line,[single]$lane,[single]220,[single]$lane,[single]1470)
    $script:line.DashStyle = [System.Drawing.Drawing2D.DashStyle]::Solid
}
Box 70 110 300 105 'Editor'
Box 650 110 300 105 'API'
Box 1190 110 380 105 "Signed-in browser"
Arrow 220 310 800 310 '1. POST /api/device/start' 255 245 510
Arrow 800 450 220 450 '2. Device secret, human code, expiry' 245 380 530
Arrow 220 590 1380 590 '3. Open verification URL; authenticate browser through GitHub if needed' 300 510 1000
Arrow 1380 730 800 730 '4. Approve human code' 850 660 470
Arrow 220 870 800 870 '5. Poll with secret device code' 245 800 530
Box 605 940 390 130 "6. Consume request`nStore token hash"
Arrow 800 1150 220 1150 '7. Return plaintext token once' 245 1080 530
Arrow 220 1290 800 1290 '8. Publish ZIP using Bearer token' 245 1220 530
Arrow 800 1430 220 1430 '9. Return published game/version' 245 1360 530
Text 'Application-managed device flow. Not the GitHub OAuth App Device Flow feature.' 130 1495 1340 50 $true
Save 'device-login.png'

Board 1500 1690 'Publishing algorithm and failure paths'
foreach ($y in @(265,475,685,895,1105,1315)) { Arrow 520 $y 520 ($y+65) }
Arrow 940 210 1080 210
Arrow 940 420 1080 420
Arrow 940 630 1080 630
Box 100 120 840 145 "1. Require authenticated identity`nCheck CSRF header for cookie writes"
Box 100 330 840 145 "2. Read multipart request`nValidate metadata, tags and screenshot count"
Box 100 540 840 145 "3. Require build; check file size/signatures`nSave files under random contained paths"
Box 100 750 840 145 "4. Generate available slug`nAssociate game, tags, screenshots and version"
Box 100 960 840 145 "5. Save database records`nCheck owner identity remains authoritative"
Box 100 1170 840 145 "6. Return published identifier`nClient displays stored game page"
Box 100 1380 840 145 "7. Verify through API/browser tests`nHuman usability and acceptance still pending"
Box 1080 125 350 170 "Reject invalid identity`nor missing CSRF header"
Box 1080 335 350 170 "Reject metadata`nReturn actionable error"
Box 1080 545 350 170 "Delete files saved`nbefore validation failure"
Box 1040 930 420 385 "Known limitation`nA later database failure may leave files behind.`nConcurrent slug creation can race.`nFilesystem and database are not one transaction." $true
Text 'This diagram documents the existing implementation; limitations are not presented as resolved.' 80 1570 1340 70 $true
Save 'publish-flow.png'
$script:font.Dispose(); $script:small.Dispose(); $script:heading.Dispose()
$script:line.Dispose(); $script:arrow.Dispose(); $script:format.Dispose()
Get-ChildItem $figureDirectory -Filter '*.png' | Select-Object Name,Length
