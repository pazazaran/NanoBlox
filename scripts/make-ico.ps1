param(
    [string]$InputPath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'assets\logo.png'),
    [string]$OutputPath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'assets\nanoblox.ico')
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

if (-not (Test-Path $InputPath)) {
    throw "Input image not found: $InputPath"
}

$outDir = Split-Path -Parent $OutputPath
if (-not (Test-Path $outDir)) {
    New-Item -ItemType Directory -Path $outDir | Out-Null
}

$sizes = @(16, 32, 48, 64, 128, 256)
$pngBuffers = New-Object System.Collections.Generic.List[byte[]]

$srcImg = [System.Drawing.Image]::FromFile($InputPath)
try {
    # Crop slightly inward (~11% each side) so the squircle fills Windows Explorer/Taskbar tiles crisply
    $margin = [int]([Math]::Round($srcImg.Width * 0.11))
    $cropRect = New-Object System.Drawing.Rectangle($margin, $margin, ($srcImg.Width - 2 * $margin), ($srcImg.Height - 2 * $margin))

    foreach ($sz in $sizes) {
        $bmp = New-Object System.Drawing.Bitmap($sz, $sz, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        try {
            $g = [System.Drawing.Graphics]::FromImage($bmp)
            try {
                $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
                $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
                $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
                $destRect = New-Object System.Drawing.Rectangle(0, 0, $sz, $sz)
                $g.DrawImage($srcImg, $destRect, $cropRect, [System.Drawing.GraphicsUnit]::Pixel)
            } finally {
                $g.Dispose()
            }

            $ms = New-Object System.IO.MemoryStream
            try {
                $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
                $pngBuffers.Add($ms.ToArray())
            } finally {
                $ms.Dispose()
            }
        } finally {
            $bmp.Dispose()
        }
    }
} finally {
    $srcImg.Dispose()
}

$fs = [System.IO.File]::Create($OutputPath)
try {
    $bw = New-Object System.IO.BinaryWriter($fs)
    try {
        # ICONDIR header (6 bytes)
        $bw.Write([uint16]0)                 # Reserved
        $bw.Write([uint16]1)                 # Type = 1 (ICON)
        $bw.Write([uint16]$sizes.Count)      # Image count

        $offset = 6 + (16 * $sizes.Count)
        for ($i = 0; $i -lt $sizes.Count; $i++) {
            $sz = $sizes[$i]
            $dimByte = if ($sz -ge 256) { [byte]0 } else { [byte]$sz }
            $dataLen = $pngBuffers[$i].Length

            # ICONDIRENTRY (16 bytes)
            $bw.Write($dimByte)              # bWidth
            $bw.Write($dimByte)              # bHeight
            $bw.Write([byte]0)               # bColorCount
            $bw.Write([byte]0)               # bReserved
            $bw.Write([uint16]1)             # wPlanes
            $bw.Write([uint16]32)            # wBitCount
            $bw.Write([uint32]$dataLen)      # dwBytesInRes
            $bw.Write([uint32]$offset)       # dwImageOffset

            $offset += $dataLen
        }

        for ($i = 0; $i -lt $pngBuffers.Count; $i++) {
            $bw.Write($pngBuffers[$i])
        }
    } finally {
        $bw.Dispose()
    }
} finally {
    $fs.Dispose()
}

Write-Output ("Generated {0} ({1} bytes, sizes={2})" -f $OutputPath, (Get-Item $OutputPath).Length, ($sizes -join ','))
