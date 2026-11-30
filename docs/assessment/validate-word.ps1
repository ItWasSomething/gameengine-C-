$ErrorActionPreference = 'Stop'
$word = $null
$results = @()
try {
    $word = New-Object -ComObject Word.Application
    $word.Visible = $false
    $word.DisplayAlerts = 0
    $word.AutomationSecurity = 3
    foreach ($name in @('MyEngine-Learning-Aims-A-v3.docx', 'MyEngine-Learning-Aims-B-C-v3.docx')) {
        $path = Join-Path $PSScriptRoot $name
        $document = $null
        try {
            $document = $word.Documents.Open($path, $false, $false)
            # Fill the contents page (TOC field), then refresh its page numbers
            # once the TOC's own length has settled the pagination.
            foreach ($toc in $document.TablesOfContents) { $toc.Update() | Out-Null }
            $document.Repaginate()
            foreach ($toc in $document.TablesOfContents) { $toc.UpdatePageNumbers() | Out-Null }
            $document.Fields.Update() | Out-Null
            $document.Repaginate()
            $pages = $document.ComputeStatistics(2)
            $figures = $document.InlineShapes.Count
            $document.Save()
            $pdf = [System.IO.Path]::ChangeExtension($path, '.pdf')
            $document.ExportAsFixedFormat($pdf, 17)
            $results += [pscustomobject]@{File=$name;Pages=$pages;EmbeddedFigures=$figures;PDF=[System.IO.Path]::GetFileName($pdf);OpenedInWord=$true}
        } finally {
            if ($document) { $document.Close(0); [Runtime.InteropServices.Marshal]::FinalReleaseComObject($document) | Out-Null }
        }
    }
} finally {
    if ($word) { $word.Quit(); [Runtime.InteropServices.Marshal]::FinalReleaseComObject($word) | Out-Null }
}
$results | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'evidence/word-validation-2026-11-30.json') -Encoding UTF8
$results | Format-Table -AutoSize
