# PowerShell script to generate theme-aware active/inactive Dock icons
Add-Type -AssemblyName System.Drawing

$SourcePath = "C:\Users\brunn\.gemini\antigravity\brain\2929bc62-c7cc-4b0f-9ce4-913895330d1a\hyperkey_logo_transparent.png"
$AssetsDir = "c:\Workspace\PowerToys\HyperKeyCommandPalleteExtension\HyperKeyCommandPalleteExtension\Assets"

if (-not (Test-Path $SourcePath)) {
    Write-Error "Source image not found at $SourcePath"
    exit 1
}

$srcBitmap = New-Object System.Drawing.Bitmap($SourcePath)
$width = 50
$height = 50

# Helper function to process pixels and generate themed icons
function Create-ThemedIcon {
    param (
        [string]$Filename,
        [string]$Mode # "active-dark", "active-light", "inactive-dark", "inactive-light"
    )

    Write-Host "Generating themed icon $Filename ($Mode)..."
    
    # First resize the original bitmap to 50x50
    $resized = New-Object System.Drawing.Bitmap($width, $height)
    $g = [System.Drawing.Graphics]::FromImage($resized)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.Clear([System.Drawing.Color]::Transparent)
    $g.DrawImage($srcBitmap, 0, 0, $width, $height)
    $g.Dispose()

    # Process each pixel according to the mode
    for ($x = 0; $x -lt $width; $x++) {
        for ($y = 0; $y -lt $height; $y++) {
            $pixel = $resized.GetPixel($x, $y)
            if ($pixel.A -gt 0) {
                if ($Mode -eq "active-dark") {
                    # Keep original colors
                }
                elseif ($Mode -eq "active-light") {
                    # Darken bright cyan/blue pixels slightly for better light theme contrast
                    if ($pixel.B -gt 150 -and $pixel.R -lt 100) {
                        # Convert bright neon to a deeper royal blue, preserving alpha
                        $newPixel = [System.Drawing.Color]::FromArgb($pixel.A, 0, 80, 200)
                        $resized.SetPixel($x, $y, $newPixel)
                    }
                }
                elseif ($Mode -eq "inactive-dark") {
                    # Inactive Dark Theme: Make thunderbolt transparent (hollow), outline white
                    if ($pixel.B -gt 150 -and $pixel.R -lt 100) {
                        $resized.SetPixel($x, $y, [System.Drawing.Color]::Transparent)
                    } else {
                        $newPixel = [System.Drawing.Color]::FromArgb($pixel.A, 255, 255, 255)
                        $resized.SetPixel($x, $y, $newPixel)
                    }
                }
                elseif ($Mode -eq "inactive-light") {
                    # Inactive Light Theme: Make thunderbolt transparent (hollow), outline dark grey
                    if ($pixel.B -gt 150 -and $pixel.R -lt 100) {
                        $resized.SetPixel($x, $y, [System.Drawing.Color]::Transparent)
                    } else {
                        $newPixel = [System.Drawing.Color]::FromArgb($pixel.A, 50, 50, 50)
                        $resized.SetPixel($x, $y, $newPixel)
                    }
                }
            }
        }
    }

    $destPath = Join-Path $AssetsDir $Filename
    $resized.Save($destPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $resized.Dispose()
}

Create-ThemedIcon "ActiveDark.png" "active-dark"
Create-ThemedIcon "ActiveLight.png" "active-light"
Create-ThemedIcon "InactiveDark.png" "inactive-dark"
Create-ThemedIcon "InactiveLight.png" "inactive-light"

$srcBitmap.Dispose()
Write-Host "Themed Dock icons generated successfully!" -ForegroundColor Green
