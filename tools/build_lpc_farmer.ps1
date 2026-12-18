$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$code = @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class LpcAssembler
{
    public static Bitmap TintBitmap(string path, float rMul, float gMul, float bMul, float gamma = 1f)
    {
        using (var src = new Bitmap(path))
        {
            int w = src.Width, h = src.Height;
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp)) g.DrawImage(src, 0, 0, w, h);
            var bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            byte[] px = new byte[bd.Stride * h];
            Marshal.Copy(bd.Scan0, px, 0, px.Length);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int o = y * bd.Stride + x * 4;
                    if (px[o + 3] == 0) continue;
                    // Keep dark outline nearly untouched so crisp pixel outline remains #1f1620
                    float r = px[o + 2] / 255f, g2 = px[o + 1] / 255f, b = px[o] / 255f;
                    float lum = 0.299f * r + 0.587f * g2 + 0.114f * b;
                    if (lum < 0.22f) continue;
                    if (gamma != 1f)
                    {
                        r = (float)Math.Pow(r, gamma);
                        g2 = (float)Math.Pow(g2, gamma);
                        b = (float)Math.Pow(b, gamma);
                    }
                    px[o + 2] = (byte)Math.Max(0, Math.Min(255, (int)(r * rMul * 255f)));
                    px[o + 1] = (byte)Math.Max(0, Math.Min(255, (int)(g2 * gMul * 255f)));
                    px[o]     = (byte)Math.Max(0, Math.Min(255, (int)(b * bMul * 255f)));
                }
            Marshal.Copy(px, 0, bd.Scan0, px.Length);
            bmp.UnlockBits(bd);
            return bmp;
        }
    }

    public static void BlitCellGrid(Graphics g, Bitmap src, int cols, int rows, int srcCellSize, int dstRowOffset, int dstCellSize, int extraCols = -1)
    {
        int useCols = extraCols > 0 ? Math.Min(cols, extraCols) : cols;
        int off = (dstCellSize - srcCellSize) / 2;
        int footMargin = 0; // LPC 64x64 has ~2px below boots -> margin=2px in 96x96 safely clears UV 0.002 inset!
        int offY = dstCellSize + footMargin - srcCellSize;
        if (srcCellSize > dstCellSize)
        {
            // 128x128 sword slash -> keep exact same foot baseline as 64x64 walk/idle
            int crop = (srcCellSize - dstCellSize) / 2;
            int cropY = (srcCellSize - 64) / 2 - (dstCellSize + footMargin - 64); // 32 - 32 = 0 -> perfect!
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < useCols; c++)
                {
                    int srcY = r * srcCellSize + Math.Max(0, cropY);
                    int dstY = (dstRowOffset + r) * dstCellSize + Math.Max(0, -cropY);
                    int copyH = dstCellSize - Math.Abs(cropY);
                    Rectangle sr = new Rectangle(c * srcCellSize + crop, srcY, dstCellSize, copyH);
                    Rectangle dr = new Rectangle(c * dstCellSize, dstY, dstCellSize, copyH);
                    g.DrawImage(src, dr, sr, GraphicsUnit.Pixel);
                }
            return;
        }
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < useCols; c++)
            {
                Rectangle sr = new Rectangle(c * srcCellSize, r * srcCellSize, srcCellSize, srcCellSize);
                Rectangle dr = new Rectangle(c * dstCellSize + off, (dstRowOffset + r) * dstCellSize + offY, srcCellSize, srcCellSize);
                g.DrawImage(src, dr, sr, GraphicsUnit.Pixel);
            }
    }
}
'@

Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing

$lpc = "C:\Users\Emin\.gemini\antigravity\brain\85b9e13c-ed6a-4f1f-bc15-1e3c1588f5aa\scratch\lpc"
$outPng = "Assets\Resources\Sprites\player.png"

# Sheet layout: 9 cols x 10 rows of 96x96 = 864x960
# Rows 0..3: Walk (Up, Left, Down, Right) x 9 frames
# Rows 4..7: Slash (Up, Left, Down, Right) x 6 frames
# Row 8: Idle cols 0..3 = Up(0), Left(0), Down(0), Right(0) (from idle col 0) & cols 4..7 = Idle col 1
# Row 9: Hurt cols 0..5
$cell = 96
$sheet = New-Object System.Drawing.Bitmap (9 * $cell), (10 * $cell), ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($sheet)
$g.Clear([System.Drawing.Color]::Transparent)
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
$g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::Half
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::None

function CompositeAnim($anim, $cols, $rows, $dstRow, $hasEyes, $hasSword) {
    $layers = @()
    if ($hasSword -and (Test-Path "$lpc\sword_${anim}_bg.png")) {
        $sz = if ($anim -eq "slash") { 128 } else { 64 }
        $layers += @{ img = [LpcAssembler]::TintBitmap("$lpc\sword_${anim}_bg.png", 1, 1, 1, 1); sz = $sz }
    }
    $layers += @{ img = [LpcAssembler]::TintBitmap("$lpc\body_${anim}.png", 1.0, 0.92, 0.86, 1.0); sz = 64 }
    $layers += @{ img = [LpcAssembler]::TintBitmap("$lpc\boots_${anim}.png", 0.56, 0.35, 0.20, 0.95); sz = 64 }
    $layers += @{ img = [LpcAssembler]::TintBitmap("$lpc\shirt_${anim}.png", 0.88, 0.26, 0.22, 0.9); sz = 64 }
    $layers += @{ img = [LpcAssembler]::TintBitmap("$lpc\overalls_${anim}.png", 0.92, 0.96, 1.0, 1.0); sz = 64 }
    $layers += @{ img = [LpcAssembler]::TintBitmap("$lpc\head_${anim}.png", 1.0, 0.92, 0.86, 1.0); sz = 64 }
    if ($hasEyes) {
        $layers += @{ img = [LpcAssembler]::TintBitmap("$lpc\eyes_${anim}.png", 1, 1, 1, 1); sz = 64 }
    }
    $layers += @{ img = [LpcAssembler]::TintBitmap("$lpc\hair_${anim}.png", 0.38, 0.22, 0.13, 0.9); sz = 64 }
    $layers += @{ img = [LpcAssembler]::TintBitmap("$lpc\scarf_${anim}.png", 0.98, 0.90, 0.62, 1.0); sz = 64 }
    $layers += @{ img = [LpcAssembler]::TintBitmap("$lpc\hat_yellow_${anim}.png", 1.08, 0.98, 0.72, 0.88); sz = 64 }
    if ($hasSword -and (Test-Path "$lpc\sword_${anim}_fg.png")) {
        $sz = if ($anim -eq "slash") { 128 } else { 64 }
        $layers += @{ img = [LpcAssembler]::TintBitmap("$lpc\sword_${anim}_fg.png", 1, 1, 1, 1); sz = $sz }
    }

    if ($anim -eq "idle") {
        # Pack 4 directions x 2 idle frames into row 8 cleanly: Up(0), Left(0), Down(0), Right(0) then Up(1)..Right(1)
        foreach ($l in $layers) {
            for ($dir = 0; $dir -lt 4; $dir++) {
                for ($fr = 0; $fr -lt 2; $fr++) {
                    $colOut = $fr * 4 + $dir
                    $sr = New-Object System.Drawing.Rectangle ($fr * 64), ($dir * 64), 64, 64
                    $dr = New-Object System.Drawing.Rectangle ($colOut * $cell + ($cell - 64) / 2), ($dstRow * $cell + ($cell - 64)), 64, 64
                    $g.DrawImage($l.img, $dr, $sr, [System.Drawing.GraphicsUnit]::Pixel)
                }
            }
            $l.img.Dispose()
        }
        return
    }

    foreach ($l in $layers) {
        [LpcAssembler]::BlitCellGrid($g, $l.img, $cols, $rows, $l.sz, $dstRow, $cell)
        $l.img.Dispose()
    }
}

CompositeAnim "walk"  9 4 0 $true $true
CompositeAnim "slash" 6 4 4 $true $true
CompositeAnim "idle"  2 4 8 $true $false
CompositeAnim "hurt"  6 1 9 $false $false

$g.Dispose()
$sheet.Save($outPng, [System.Drawing.Imaging.ImageFormat]::Png)
$sheet.Dispose()
Write-Host "Saved 4-directional 9x10 LPC farmer sheet -> $outPng"
