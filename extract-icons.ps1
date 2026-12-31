# Extracts real 32x32 RGBA Windows app icons into %LOCALAPPDATA%\Bloodlight\icons\*.rgba
# (4096 bytes each: pure R,G,B,A so Blood uploads directly to GPU via ui.Window.upload_image with zero PNG decoding!)
param(
    [int]$MaxIcons = 120
)

Add-Type -AssemblyName System.Drawing
$iconDir = Join-Path $env:LOCALAPPDATA "Bloodlight\icons"
New-Item -ItemType Directory -Force -Path $iconDir | Out-Null

$roots = @(
    (Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs"),
    "C:\ProgramData\Microsoft\Windows\Start Menu\Programs"
)

$count = 0
foreach ($root in $roots) {
    if (-not (Test-Path $root)) { continue }
    Get-ChildItem -LiteralPath $root -Recurse -Filter "*.lnk" -ErrorAction SilentlyContinue | ForEach-Object {
        if ($count -ge $MaxIcons) { return }
        try {
            $ico = [System.Drawing.Icon]::ExtractAssociatedIcon($_.FullName)
            if ($ico) {
                $srcBmp = $ico.ToBitmap()
                $bmp32 = New-Object System.Drawing.Bitmap(32, 32, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
                $g = [System.Drawing.Graphics]::FromImage($bmp32)
                $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
                $g.Clear([System.Drawing.Color]::Transparent)
                $g.DrawImage($srcBmp, 0, 0, 32, 32)
                $g.Dispose()

                $rect = New-Object System.Drawing.Rectangle(0, 0, 32, 32)
                $data = $bmp32.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
                $bgra = New-Object byte[] (32 * 32 * 4)
                [System.Runtime.InteropServices.Marshal]::Copy($data.Scan0, $bgra, 0, $bgra.Length)
                $bmp32.UnlockBits($data)

                # Convert BGRA -> RGBA for Blood GPU upload
                $rgba = New-Object byte[] (32 * 32 * 4)
                for ($i = 0; $i -lt $bgra.Length; $i += 4) {
                    $rgba[$i]     = $bgra[$i + 2] # R
                    $rgba[$i + 1] = $bgra[$i + 1] # G
                    $rgba[$i + 2] = $bgra[$i]     # B
                    $rgba[$i + 3] = $bgra[$i + 3] # A
                }

                $safe = ($_.BaseName -replace '[^a-zA-Z0-9_-]', '_').ToLower()
                [System.IO.File]::WriteAllBytes((Join-Path $iconDir "$safe.rgba"), $rgba)
                $bmp32.Dispose(); $srcBmp.Dispose(); $ico.Dispose()
                $count++
            }
        } catch {}
    }
}
Write-Output "Extracted $count real 32x32 RGBA app icons -> $iconDir"
