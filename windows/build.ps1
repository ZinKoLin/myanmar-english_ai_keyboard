param([switch]$Test)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path -LiteralPath $compiler)) { throw '.NET Framework 4.8 ကို ထည့်သွင်းပါ။' }
$output = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $output | Out-Null

# Build a native multi-size Windows .ico from the project brand PNG if present
$iconArgs = @()
$brandPng = Join-Path (Split-Path -Parent $root) 'branding\brain-keyboard-icon-512.png'
$icoPath = Join-Path $output 'BrainKeyboard.ico'
if (Test-Path -LiteralPath $brandPng) {
    Add-Type -AssemblyName System.Drawing
    $src = [System.Drawing.Image]::FromFile($brandPng)
    try {
        $sizes = @(16, 32, 48, 256)
        $pngPayloads = New-Object System.Collections.Generic.List[byte[]]
        foreach ($sz in $sizes) {
            $bmp = New-Object System.Drawing.Bitmap($sz, $sz)
            $g = [System.Drawing.Graphics]::FromImage($bmp)
            $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
            $g.DrawImage($src, 0, 0, $sz, $sz)
            $g.Dispose()
            $ms = New-Object System.IO.MemoryStream
            $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
            $pngPayloads.Add($ms.ToArray())
            $ms.Dispose()
            $bmp.Dispose()
        }
        $fs = [System.IO.File]::Create($icoPath)
        $bw = New-Object System.IO.BinaryWriter($fs)
        $bw.Write([UInt16]0) # reserved
        $bw.Write([UInt16]1) # icon type
        $bw.Write([UInt16]$sizes.Count)
        $offset = 6 + 16 * $sizes.Count
        for ($i = 0; $i -lt $sizes.Count; $i++) {
            $sz = $sizes[$i]
            $bw.Write([byte]($(if ($sz -eq 256) { 0 } else { $sz })))
            $bw.Write([byte]($(if ($sz -eq 256) { 0 } else { $sz })))
            $bw.Write([byte]0)
            $bw.Write([byte]0)
            $bw.Write([UInt16]1)
            $bw.Write([UInt16]32)
            $bw.Write([UInt32]$pngPayloads[$i].Length)
            $bw.Write([UInt32]$offset)
            $offset += $pngPayloads[$i].Length
        }
        foreach ($payload in $pngPayloads) { $bw.Write($payload) }
        $bw.Dispose()
        $fs.Dispose()
        $iconArgs = @("/win32icon:$icoPath")
    } finally {
        $src.Dispose()
    }
}

$sources = @(Get-ChildItem -LiteralPath (Join-Path $root 'src') -Filter '*.cs' | ForEach-Object FullName)
$references = @('/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.Net.Http.dll', '/r:System.Web.Extensions.dll', '/r:System.Security.dll')
& $compiler /nologo /target:winexe /platform:anycpu /optimize+ /utf8output "/win32manifest:$root\app.manifest" @iconArgs "/out:$output\BrainKeyboard.exe" @references @sources
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
Copy-Item -LiteralPath (Join-Path $root 'README.md') -Destination $output
Copy-Item -LiteralPath (Join-Path $root 'BrainKeyboard.exe.config') -Destination $output
if ($Test) {
    & $compiler /nologo /target:exe /platform:anycpu /utf8output @iconArgs /main:BrainKeyboard.Tests "/out:$output\BrainKeyboard.Tests.exe" @references @sources "$root\tests\Tests.cs"
    if ($LASTEXITCODE -ne 0) { throw 'Test build failed.' }
    & "$output\BrainKeyboard.Tests.exe" | Tee-Object -FilePath (Join-Path $output 'test-results.txt')
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
}
Compress-Archive -LiteralPath @("$output\BrainKeyboard.exe", "$output\BrainKeyboard.exe.config", "$output\README.md") -DestinationPath (Join-Path $output 'BrainKeyboard-Windows.zip') -Force
& (Join-Path $root 'build-msi.ps1') -DistDir $output
if ($LASTEXITCODE -ne 0) { throw 'MSI build failed.' }
Write-Output "Build: $output\BrainKeyboard.exe"
