param(
    [string]$Source = 'Documentation/Reworked/Tileset/Arena16/SourceGeneration-v2.png',
    [string]$Destination = 'Assets/GameAssets/Reworked/GFX/Sprites/Tiles/SpecialRooms/SpecialRoomProps.png'
)

# Technical export only: sample the generated sheet onto its native 16px grid.
# No interpolation, sharpening, painted details, or partial-alpha edge pixels.
Add-Type -AssemblyName System.Drawing
$inputImage = [System.Drawing.Bitmap]::new((Resolve-Path -LiteralPath $Source).Path)
$outputPath = [System.IO.Path]::GetFullPath((Join-Path (Get-Location) $Destination))
[System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($outputPath)) | Out-Null
$atlas = [System.Drawing.Bitmap]::new(128, 128)
try {
    for ($y = 0; $y -lt 128; $y++) {
        for ($x = 0; $x -lt 128; $x++) {
            $sx = [Math]::Min($inputImage.Width - 1, [int][Math]::Floor(($x + 0.5) * $inputImage.Width / 128))
            $sy = [Math]::Min($inputImage.Height - 1, [int][Math]::Floor(($y + 0.5) * $inputImage.Height / 128))
            $color = $inputImage.GetPixel($sx, $sy)
            if ($color.A -ge 128) {
                $atlas.SetPixel($x, $y, [System.Drawing.Color]::FromArgb(255, $color.R, $color.G, $color.B))
            }
        }
    }
    $atlas.Save($outputPath, [System.Drawing.Imaging.ImageFormat]::Png)
    Write-Output "Exported 128x128 RGBA atlas; 64 cells of 16x16: $outputPath"
} finally {
    $inputImage.Dispose()
    $atlas.Dispose()
}

# Larger landmarks keep 32px silhouettes and are sliced into 16px parts in Unity.
$inputImage = [System.Drawing.Bitmap]::new((Resolve-Path -LiteralPath $Source).Path)
$landmarks = [System.Drawing.Bitmap]::new(128, 128)
$indices = @(6, 7, 10, 20, 27, 32, 33, 35, 36, 37, 45, 46, 47, 50, 56, 59)
try {
    for ($i = 0; $i -lt 16; $i++) {
        $column = $indices[$i] % 8
        $row = [Math]::Floor($indices[$i] / 8)
        for ($y = 0; $y -lt 32; $y++) {
            for ($x = 0; $x -lt 32; $x++) {
                $sx = [Math]::Min($inputImage.Width - 1, [int][Math]::Floor(($column + ($x + 0.5) / 32) * $inputImage.Width / 8))
                $sy = [Math]::Min($inputImage.Height - 1, [int][Math]::Floor(($row + ($y + 0.5) / 32) * $inputImage.Height / 8))
                $color = $inputImage.GetPixel($sx, $sy)
                if ($color.A -ge 128) {
                    $landmarks.SetPixel(($i % 4) * 32 + $x, [int][Math]::Floor($i / 4) * 32 + $y, [System.Drawing.Color]::FromArgb(255, $color.R, $color.G, $color.B))
                }
            }
        }
    }
    $sigilPath = Join-Path (Get-Location) 'Documentation/Reworked/Tileset/Arena16/SourceSigils.png'
    if (Test-Path -LiteralPath $sigilPath) {
        $sigils = [System.Drawing.Bitmap]::new($sigilPath)
        try {
            for ($symbol = 0; $symbol -lt 2; $symbol++) {
                $target = 7 + $symbol
                for ($y = 0; $y -lt 32; $y++) {
                    for ($x = 0; $x -lt 32; $x++) {
                        $sx = [Math]::Min($sigils.Width - 1, [int][Math]::Floor(($symbol + ($x + 0.5) / 32) * $sigils.Width / 2))
                        $sy = [Math]::Min($sigils.Height - 1, [int][Math]::Floor((($y + 0.5) / 32) * $sigils.Height / 2))
                        $c = $sigils.GetPixel($sx, $sy)
                        $color = [System.Drawing.Color]::Transparent
                        if ($c.A -ge 128) { $color = [System.Drawing.Color]::FromArgb(255, $c.R, $c.G, $c.B) }
                        $landmarks.SetPixel(($target % 4) * 32 + $x, [int][Math]::Floor($target / 4) * 32 + $y, $color)
                    }
                }
            }
        } finally { $sigils.Dispose() }
    }
    $landmarkPath = Join-Path ([System.IO.Path]::GetDirectoryName($outputPath)) 'SpecialRoomLandmarks.png'
    $landmarks.Save($landmarkPath, [System.Drawing.Imaging.ImageFormat]::Png)
    Write-Output "Exported 16 large variants, each 32x32: $landmarkPath"
} finally {
    $inputImage.Dispose()
    $landmarks.Dispose()
}
