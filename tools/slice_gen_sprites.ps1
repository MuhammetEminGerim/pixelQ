$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$code = @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class SpriteSlicer
{
    static bool IsOuterMagenta(byte r, byte g, byte b, bool strict)
    {
        int mag = Math.Min((int)r, (int)b) - (int)g;
        if (strict) return mag > 95 && r > 175 && b > 175 && g < 95;
        return mag > 34 && r > 120 && b > 120;
    }

    static bool IsHoleMagenta(byte r, byte g, byte b)
    {
        int mag = Math.Min((int)r, (int)b) - (int)g;
        return mag > 90 && r > 190 && b > 190 && g < 95;
    }

    public static Bitmap KeyMagenta(string path, bool removeInteriorHoles, bool strictMagenta = false)
    {
        using (var src = new Bitmap(path))
        {
            int w = src.Width, h = src.Height;
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
                g.DrawImage(src, 0, 0, w, h);

            var rect = new Rectangle(0, 0, w, h);
            var bd = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int stride = bd.Stride;
            byte[] px = new byte[stride * h];
            Marshal.Copy(bd.Scan0, px, 0, px.Length);

            bool[] bg = new bool[w * h];
            var q = new Queue<int>(w * 4);
            Action<int, int> push = (x, y) =>
            {
                if (x < 0 || y < 0 || x >= w || y >= h) return;
                int id = y * w + x;
                if (bg[id]) return;
                int o = y * stride + x * 4;
                if (!IsOuterMagenta(px[o + 2], px[o + 1], px[o], strictMagenta)) return;
                bg[id] = true;
                q.Enqueue(id);
            };

            for (int x = 0; x < w; x++) { push(x, 0); push(x, h - 1); }
            for (int y = 0; y < h; y++) { push(0, y); push(w - 1, y); }

            while (q.Count > 0)
            {
                int id = q.Dequeue();
                int x = id % w, y = id / w;
                push(x + 1, y); push(x - 1, y); push(x, y + 1); push(x, y - 1);
            }

            if (removeInteriorHoles)
            {
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int id = y * w + x;
                        if (bg[id]) continue;
                        int o = y * stride + x * 4;
                        if (IsHoleMagenta(px[o + 2], px[o + 1], px[o])) bg[id] = true;
                    }
            }

            // Two fringe cleanup passes
            for (int pass = 0; pass < 2; pass++)
            {
                var strip = new List<int>();
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        int id = y * w + x;
                        if (bg[id]) continue;
                        bool nearBg = false;
                        for (int dy = -1; dy <= 1 && !nearBg; dy++)
                            for (int dx = -1; dx <= 1 && !nearBg; dx++)
                            {
                                int nx = x + dx, ny = y + dy;
                                if (nx < 0 || ny < 0 || nx >= w || ny >= h || bg[ny * w + nx]) nearBg = true;
                            }
                        if (!nearBg) continue;
                        int o = y * stride + x * 4;
                        byte r = px[o + 2], g2 = px[o + 1], b = px[o];
                        int mag = Math.Min((int)r, (int)b) - (int)g2;
                        if (mag > (strictMagenta ? 72 : 42) && (r + b) > 220 && g2 < 110)
                            strip.Add(id);
                        else if (mag > 18)
                        {
                            // Clamp magenta tint into clean dark outline
                            px[o + 2] = (byte)Math.Min((int)r, (int)g2 + 12);
                            px[o] = (byte)Math.Min((int)b, (int)g2 + 14);
                        }
                    }
                }
                for (int i = 0; i < strip.Count; i++) bg[strip[i]] = true;
            }

            // Remove tiny isolated dust specks (< 24 pixels)
            bool[] vis = new bool[w * h];
            var comp = new List<int>(64);
            for (int i = 0; i < w * h; i++)
            {
                if (bg[i] || vis[i]) continue;
                comp.Clear();
                q.Enqueue(i);
                vis[i] = true;
                while (q.Count > 0)
                {
                    int cur = q.Dequeue();
                    comp.Add(cur);
                    int x = cur % w, y = cur / w;
                    int[] nbs = { cur + 1, cur - 1, cur + w, cur - w };
                    for (int k = 0; k < 4; k++)
                    {
                        int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0);
                        int ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        int nid = ny * w + nx;
                        if (!bg[nid] && !vis[nid]) { vis[nid] = true; q.Enqueue(nid); }
                    }
                }
                if (comp.Count < 24)
                    for (int k = 0; k < comp.Count; k++) bg[comp[k]] = true;
            }

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int o = y * stride + x * 4;
                    if (bg[y * w + x]) { px[o] = 0; px[o + 1] = 0; px[o + 2] = 0; px[o + 3] = 0; }
                    else px[o + 3] = 255;
                }

            Marshal.Copy(px, 0, bd.Scan0, px.Length);
            bmp.UnlockBits(bd);
            return bmp;
        }
    }

    static int[] FindSplits(Bitmap bmp, int count, bool vertical)
    {
        int w = bmp.Width, h = bmp.Height;
        int major = vertical ? w : h;
        int minor = vertical ? h : w;
        var rect = new Rectangle(0, 0, w, h);
        var bd = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int stride = bd.Stride;
        byte[] px = new byte[stride * h];
        Marshal.Copy(bd.Scan0, px, 0, px.Length);
        bmp.UnlockBits(bd);

        int[] splits = new int[count + 1];
        splits[0] = 0;
        splits[count] = major;
        for (int i = 1; i < count; i++)
        {
            int center = (int)Math.Round(i * (double)major / count);
            int rad = (int)(major / (double)count * 0.14);
            int bestPos = center, bestScore = int.MaxValue;
            for (int p = Math.Max(1, center - rad); p <= Math.Min(major - 1, center + rad); p++)
            {
                int occ = 0;
                for (int q = 0; q < minor; q++)
                {
                    int x = vertical ? p : q;
                    int y = vertical ? q : p;
                    if (px[y * stride + x * 4 + 3] > 0) occ++;
                }
                int score = occ * 1000 + Math.Abs(p - center);
                if (score < bestScore) { bestScore = score; bestPos = p; }
            }
            splits[i] = bestPos;
        }
        return splits;
    }

    public static Rectangle FindBox(Bitmap bmp, int x0, int y0, int x1, int y1)
    {
        int minX = x1, minY = y1, maxX = x0 - 1, maxY = y0 - 1;
        var bd = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int stride = bd.Stride;
        byte[] px = new byte[stride * bmp.Height];
        Marshal.Copy(bd.Scan0, px, 0, px.Length);
        bmp.UnlockBits(bd);

        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
                if (px[y * stride + x * 4 + 3] > 0)
                {
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
        if (maxX < minX || maxY < minY) return Rectangle.Empty;
        return Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
    }

    public static void RepackSheet(Bitmap src, int cols, int rows, int cellW, int cellH, bool uniformScale, int pad, string outPath, int[,] map = null)
    {
        int[] xs = FindSplits(src, cols, true);
        int[] ys = FindSplits(src, rows, false);

        Rectangle[,] boxes = new Rectangle[cols, rows];
        int maxW = 1, maxH = 1;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                var b = FindBox(src, xs[c], ys[r], xs[c + 1], ys[r + 1]);
                boxes[c, r] = b;
                if (b.Width > maxW) maxW = b.Width;
                if (b.Height > maxH) maxH = b.Height;
            }

        int outCols = map != null ? map.GetLength(0) : cols;
        int outRows = map != null ? map.GetLength(1) : rows;
        using (var dst = new Bitmap(outCols * cellW, outRows * cellH, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(dst))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.SmoothingMode = SmoothingMode.None;

                double uniScale = Math.Min((cellW - pad * 2.0) / maxW, (cellH - pad * 2.0) / maxH);
                for (int r = 0; r < outRows; r++)
                    for (int c = 0; c < outCols; c++)
                    {
                        int sc = c, sr = r;
                        bool flip = false;
                        if (map != null)
                        {
                            int idx = map[c, r];
                            flip = idx < 0;
                            if (flip) idx = -idx - 1;
                            sc = idx % cols;
                            sr = idx / cols;
                        }
                        var b = boxes[sc, sr];
                        if (b.IsEmpty) continue;
                        double s = uniformScale
                            ? uniScale
                            : Math.Min((cellW - pad * 2.0) / b.Width, (cellH - pad * 2.0) / b.Height);
                        int dw = Math.Max(1, (int)Math.Round(b.Width * s));
                        int dh = Math.Max(1, (int)Math.Round(b.Height * s));
                        int dx = c * cellW + (cellW - dw) / 2;
                        int dy = r * cellH + cellH - pad - dh;
                        if (flip)
                        {
                            using (var cellBmp = src.Clone(b, PixelFormat.Format32bppArgb))
                            {
                                cellBmp.RotateFlip(RotateFlipType.RotateNoneFlipX);
                                g.DrawImage(cellBmp, new Rectangle(dx, dy, dw, dh), new Rectangle(0, 0, b.Width, b.Height), GraphicsUnit.Pixel);
                            }
                        }
                        else
                        {
                            g.DrawImage(src, new Rectangle(dx, dy, dw, dh), b, GraphicsUnit.Pixel);
                        }
                    }
            }
            dst.Save(outPath, ImageFormat.Png);
        }
    }

    public static void BuildZeroJitterWalkCol2(string playerPngPath)
    {
        Bitmap sheet;
        using (var tmp = new Bitmap(playerPngPath))
            sheet = new Bitmap(tmp);

        int cw = sheet.Width / 4, ch = sheet.Height / 2;
        int col0X = 0;      // col 0 (Idle base: hat center 69, split between legs x=68)
        int col1X = cw * 1; // col 1 (Walk A: aligned -1px left to match col 0 hat center!)
        int col2X = cw * 2; // col 2 (Walk B: shear legs cleanly from col 0 base -> zero cuts, zero jitter!)

        // Align col 1 horizontally by -1px so col 0 and col 1 heads match to 0.5px!
        var c1Tmp = sheet.Clone(new Rectangle(col1X, 0, cw, ch), PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(sheet))
        {
            g.CompositingMode = CompositingMode.SourceCopy;
            using (var clearBrush = new SolidBrush(Color.Transparent))
                g.FillRectangle(clearBrush, col1X, 0, cw, ch);
            g.CompositingMode = CompositingMode.SourceOver;
            g.DrawImage(c1Tmp, new Rectangle(col1X, 0, cw - 1, ch), new Rectangle(1, 0, cw - 1, ch), GraphicsUnit.Pixel);
        }
        c1Tmp.Dispose();

        // Build col 2 from col 0 with sheared opposite legs + fluttering scarf tail + subtle 1px lift:
        // Upper body (y <= 104, and sword blade at y=105..110, x>=79) copied intact!
        for (int y = 0; y < ch; y++)
            for (int x = 0; x < cw; x++)
                sheet.SetPixel(col2X + x, y, Color.Transparent);

        for (int y = 0; y < ch; y++)
            for (int x = 0; x < cw; x++)
            {
                bool isLegZone = (y >= 105 && x < 81) || (y >= 111);
                if (!isLegZone)
                {
                    int sy = (x < 40 && y >= 50 && y <= 76) ? Math.Max(0, y - 2) : y;
                    Color c = sheet.GetPixel(col0X + x, sy);
                    if (c.A > 0) sheet.SetPixel(col2X + x, y, c);
                }
            }

        // Shear RIGHT leg (x >= 68 in legZone) backward-left & lifted up first (rear leg)
        for (int y = 105; y < ch; y++)
            for (int x = 68; x < cw; x++)
            {
                if (y <= 110 && x >= 81) continue; // protect sword tip
                Color c = sheet.GetPixel(col0X + x, y);
                if (c.A == 0) continue;
                double t = (y - 105) / 18.0;
                int tx = x - (int)Math.Round(t * 12.0);
                int ty = y - (int)Math.Round(t * 3.0);
                if (tx >= 0 && tx < cw && ty >= 105 && ty < ch)
                    sheet.SetPixel(col2X + tx, ty, c);
            }

        // Shear LEFT leg (x < 68 in legZone) forward-right & planted (front leg drawn over rear)
        for (int y = 105; y < ch; y++)
            for (int x = 0; x < 68; x++)
            {
                Color c = sheet.GetPixel(col0X + x, y);
                if (c.A == 0) continue;
                double t = (y - 105) / 18.0;
                int tx = x + (int)Math.Round(t * 12.0);
                int ty = y;
                if (tx >= 0 && tx < cw && ty >= 105 && ty < ch && !(ty <= 110 && tx >= 81))
                    sheet.SetPixel(col2X + tx, ty, c);
            }

        sheet.Save(playerPngPath, ImageFormat.Png);
        sheet.Dispose();
    }
}
'@

Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing

$brain = "C:\Users\Emin\.gemini\antigravity\brain\85b9e13c-ed6a-4f1f-bc15-1e3c1588f5aa"
$out = "Assets\Resources\Sprites"

# 1. Player (4x2 -> 512x256, uniform scale + zero-jitter opposite stride in col 2)
$pBmp = [SpriteSlicer]::KeyMagenta("$brain\gen_player_sheet_1797588091963.jpg", $true)
[SpriteSlicer]::RepackSheet($pBmp, 4, 2, 128, 128, $true, 4, "$out\player.png", $null)
$pBmp.Dispose()
[SpriteSlicer]::BuildZeroJitterWalkCol2("$out\player.png")

# 2. Rot (4x1 -> 512x128, uniform scale, strict pure-magenta key so lilac highlights stay solid!)
$rBmp = [SpriteSlicer]::KeyMagenta("$brain\gen_rot_sheet_1797588104308.jpg", $false, $true)
[SpriteSlicer]::RepackSheet($rBmp, 4, 1, 128, 128, $true, 6, "$out\rot.png", $null)
$rBmp.Dispose()

# 3. Trees (4x1 -> 640x160, uniform scale)
$tBmp = [SpriteSlicer]::KeyMagenta("$brain\gen_trees_sheet_1797588095917.jpg", $true)
[SpriteSlicer]::RepackSheet($tBmp, 4, 1, 160, 160, $true, 4, "$out\trees.png", $null)
$tBmp.Dispose()

# 4. Nature (4x2 -> 512x256, per-cell fill)
$nBmp = [SpriteSlicer]::KeyMagenta("$brain\gen_nature_sheet_1797588108251.jpg", $true)
[SpriteSlicer]::RepackSheet($nBmp, 4, 2, 128, 128, $false, 6, "$out\nature.png", $null)
$nBmp.Dispose()

# 5. Camp (4x2 -> 512x256, per-cell fill)
$cBmp = [SpriteSlicer]::KeyMagenta("$brain\gen_camp_sheet_1797588094599.jpg", $true)
[SpriteSlicer]::RepackSheet($cBmp, 4, 2, 128, 128, $false, 6, "$out\camp.png", $null)
$cBmp.Dispose()

# 6. Crops (Row 0 of crops_decor -> 4x1 512x128, uniform scale so stage 1..4 grow!)
$cdBmp = [SpriteSlicer]::KeyMagenta("$brain\gen_crops_decor_sheet_1797588107965.jpg", $true)
$cropMap = New-Object 'int[,]' 4, 1
$cropMap[0, 0] = 0; $cropMap[1, 0] = 1; $cropMap[2, 0] = 2; $cropMap[3, 0] = 3
[SpriteSlicer]::RepackSheet($cdBmp, 4, 2, 128, 128, $true, 6, "$out\crops.png", $cropMap)

# 7. Decor (Row 1 of crops_decor -> 4x2 256x128: flowers/red mush on row0, brown mush/tufts on row1)
# Source indices in Row 1: 4=yellow flowers, 5=grass tuft, 6=mushrooms, 7=blue/pink flowers
$decorMap = New-Object 'int[,]' 4, 2
$decorMap[0, 0] = 4;    # yellow/white flowers
$decorMap[1, 0] = 7;    # blue/pink flowers
$decorMap[2, 0] = -5;   # flipped yellow/white flowers variant
$decorMap[3, 0] = 6;    # mushrooms
$decorMap[0, 1] = -7;   # flipped mushrooms
$decorMap[1, 1] = 5;    # grass tuft
$decorMap[2, 1] = -6;   # flipped grass tuft
$decorMap[3, 1] = 5;    # grass tuft
[SpriteSlicer]::RepackSheet($cdBmp, 4, 2, 64, 64, $false, 4, "$out\decor.png", $decorMap)
$cdBmp.Dispose()

Write-Host "Successfully sliced and packed all 7 Concept-1 PNG sprite sheets!"
