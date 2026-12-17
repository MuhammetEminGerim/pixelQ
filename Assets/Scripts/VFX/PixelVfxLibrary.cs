using UnityEngine;
namespace Filiz
{
    public enum VfxKind { SlashArc = 0, HitSpark = 1, DashBurst = 2, WaterSplash = 3, HarvestSparkle = 4, ChopBurst = 5, RotPop = 6 }
    /// <summary>TASK-03: pixelfx tarzi prosedurel cok kareli piksel VFX kutuphanesi (Point + Clamp, RGBA32).</summary>
    public static class PixelVfxLibrary
    {
        public const int KindCount = 7;
        static readonly Texture2D[][] cache = new Texture2D[KindCount][];
        static bool built;
        public static bool Built { get { return built; } }
        public static int FrameCount(VfxKind k) { return k == VfxKind.RotPop ? 7 : 6; }
        public static int FrameSize(VfxKind k) { return (k == VfxKind.SlashArc || k == VfxKind.RotPop) ? 32 : 24; }
        public static void EnsureBuilt()
        {
            if (built) return;
            built = true;
            cache[0] = Build(VfxKind.SlashArc, 32, 6, DrawSlash);
            cache[1] = Build(VfxKind.HitSpark, 24, 6, DrawHit);
            cache[2] = Build(VfxKind.DashBurst, 24, 6, DrawDash);
            cache[3] = Build(VfxKind.WaterSplash, 24, 6, DrawWater);
            cache[4] = Build(VfxKind.HarvestSparkle, 24, 6, DrawHarvest);
            cache[5] = Build(VfxKind.ChopBurst, 24, 6, DrawChop);
            cache[6] = Build(VfxKind.RotPop, 32, 7, DrawRot);
        }
        public static Texture2D[] Frames(VfxKind k) { EnsureBuilt(); return cache[(int)k]; }
        public static Texture2D Frame(VfxKind k, int i) { var f = Frames(k); return f[Mathf.Clamp(i, 0, f.Length - 1)]; }
        delegate void Drawer(Color[] p, int w, int f, int n);
        static Texture2D[] Build(VfxKind k, int size, int frames, Drawer draw)
        {
            var arr = new Texture2D[frames];
            for (int f = 0; f < frames; f++)
            {
                var px = new Color[size * size];
                draw(px, size, f, frames);
                var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { name = "Vfx_" + k + "_" + f, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                t.SetPixels(px);
                t.Apply(false, false);
                arr[f] = t;
            }
            return arr;
        }
        static float Rnd(int i, int s) { float v = Mathf.Sin(i * 12.9898f + s * 78.233f) * 43758.5453f; return v - Mathf.Floor(v); }
        static Color A(Color c, float a) { c.a = a; return c; }
        static void Px(Color[] p, int w, int x, int y, Color c)
        { if (x < 0 || y < 0 || x >= w || y >= w || c.a <= 0f) return; p[y * w + x] = c; }
        static void Disc(Color[] p, int w, float cx, float cy, float r, Color c)
        {
            for (int y = Mathf.FloorToInt(cy - r); y <= Mathf.CeilToInt(cy + r); y++)
                for (int x = Mathf.FloorToInt(cx - r); x <= Mathf.CeilToInt(cx + r); x++)
                { float dx = x + 0.5f - cx, dy = y + 0.5f - cy; if (dx * dx + dy * dy <= r * r) Px(p, w, x, y, c); }
        }
        static void Ring(Color[] p, int w, float cx, float cy, float ro, float ri, Color c)
        {
            for (int y = Mathf.FloorToInt(cy - ro); y <= Mathf.CeilToInt(cy + ro); y++)
                for (int x = Mathf.FloorToInt(cx - ro); x <= Mathf.CeilToInt(cx + ro); x++)
                { float dx = x + 0.5f - cx, dy = y + 0.5f - cy, d2 = dx * dx + dy * dy; if (d2 <= ro * ro && d2 >= ri * ri) Px(p, w, x, y, c); }
        }
        static void Ellipse(Color[] p, int w, float cx, float cy, float rx, float ry, Color c)
        {
            for (int y = Mathf.FloorToInt(cy - ry); y <= Mathf.CeilToInt(cy + ry); y++)
                for (int x = Mathf.FloorToInt(cx - rx); x <= Mathf.CeilToInt(cx + rx); x++)
                { float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry; if (dx * dx + dy * dy <= 1f) Px(p, w, x, y, c); }
        }
        static void ERing(Color[] p, int w, float cx, float cy, float rx, float ry, float thick, Color c)
        {
            float irx = Mathf.Max(0.01f, rx - thick), iry = Mathf.Max(0.01f, ry - thick);
            for (int y = Mathf.FloorToInt(cy - ry); y <= Mathf.CeilToInt(cy + ry); y++)
                for (int x = Mathf.FloorToInt(cx - rx); x <= Mathf.CeilToInt(cx + rx); x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, ox = dx / rx, oy = dy / ry, ix = dx / irx, iy = dy / iry;
                    if (ox * ox + oy * oy <= 1f && ix * ix + iy * iy >= 1f) Px(p, w, x, y, c);
                }
        }
        static void Line(Color[] p, int w, float x0, float y0, float x1, float y1, float thick, Color c)
        {
            float dx = x1 - x0, dy = y1 - y0;
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(dx * dx + dy * dy)));
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps, x = x0 + dx * t, y = y0 + dy * t;
                if (thick <= 1f) Px(p, w, Mathf.FloorToInt(x), Mathf.FloorToInt(y), c);
                else Disc(p, w, x, y, thick * 0.5f, c);
            }
        }
        static void Star(Color[] p, int w, float cx, float cy, float r, Color core, Color tip, float coreR)
        {
            if (r <= 0.7f) return;
            for (int d = 0; d < 4; d++)
            {
                float a = d * Mathf.PI * 0.5f;
                Line(p, w, cx, cy, cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r, 1f, tip);
                if (r > 3.2f)
                {
                    float ad = a + Mathf.PI * 0.25f;
                    Line(p, w, cx, cy, cx + Mathf.Cos(ad) * r * 0.55f, cy + Mathf.Sin(ad) * r * 0.55f, 1f, A(tip, tip.a * 0.8f));
                }
            }
            Disc(p, w, cx, cy, coreR, core);
        }
        // ------------------------------------------------------------------ SlashArc 6x32
        static void DrawSlash(Color[] p, int w, int f, int n)
        {
            float t = f / (float)(n - 1), cx = 16f, cy = 16f;
            float lead = Mathf.Lerp(-58f, 118f, t), tail = Mathf.Lerp(-112f, 34f, Mathf.Pow(t, 2.2f));
            float fade = f >= 4 ? (f == 4 ? 0.9f : 0.62f) : 1f;
            for (int y = 0; y < w; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 15f || r < 4f) continue;
                    float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    if (ang < tail - 6f || ang > lead + 2f) continue;
                    float u = Mathf.Clamp01((ang - tail) / Mathf.Max(1f, lead - tail)), us = Mathf.SmoothStep(0f, 1f, u);
                    float thick = Mathf.Lerp(1.2f, 6.4f, Mathf.Pow(us, 1.35f)), outer = 14.8f, inner = outer - thick;
                    if (r < inner || r > outer) continue;
                    float rel = (r - inner) / thick, al = fade * Mathf.Lerp(0.34f, 1f, Mathf.Pow(us, 0.55f));
                    Px(p, w, x, y, rel > 0.45f ? new Color(1f, 1f, 1f, al) : (rel > 0.18f ? new Color(1f, 0.98f, 0.94f, al) : new Color(1f, 0.88f, 0.66f, al)));
                }
            for (int i = 0; i < 7; i++)
            {
                float a = tail - 7f - Rnd(i, f + 2) * 36f, rad = 6.5f + Rnd(i + 5, f + 7) * 8.2f;
                int sx = Mathf.FloorToInt(cx + Mathf.Cos(a * Mathf.Deg2Rad) * rad), sy = Mathf.FloorToInt(cy + Mathf.Sin(a * Mathf.Deg2Rad) * rad);
                Color sc = new Color(1f, 0.94f, 0.76f, fade * (0.55f + Rnd(i, 9) * 0.4f));
                Px(p, w, sx, sy, sc);
                if (i % 3 == 0) Px(p, w, sx + 1, sy, sc);
            }
        }
        // ------------------------------------------------------------------ HitSpark 6x24
        static void DrawHit(Color[] p, int w, int f, int n)
        {
            float t = f / (float)(n - 1), fade = Mathf.Clamp01(1.12f - t * 0.92f), grow = Mathf.SmoothStep(0f, 1f, t), cx = 12f, cy = 12f;
            Color warm = new Color(1f, 0.76f, 0.26f, fade), hot = new Color(1f, 0.97f, 0.72f, fade), white = new Color(1f, 1f, 1f, fade);
            if (f <= 4)
            {
                float len = Mathf.Lerp(4f, 10.8f, grow), th = Mathf.Lerp(2.4f, 1.1f, grow);
                for (int d = 0; d < 4; d++)
                {
                    float a = d * Mathf.PI * 0.5f, ex = cx + Mathf.Cos(a) * len, ey = cy + Mathf.Sin(a) * len;
                    Line(p, w, cx, cy, ex, ey, th, warm);
                    Line(p, w, cx, cy, cx + (ex - cx) * 0.68f, cy + (ey - cy) * 0.68f, Mathf.Max(1f, th - 1f), hot);
                }
                if (f <= 2)
                    for (int d = 0; d < 4; d++)
                    {
                        float a = Mathf.PI * 0.25f + d * Mathf.PI * 0.5f, dl = len * 0.62f;
                        Line(p, w, cx, cy, cx + Mathf.Cos(a) * dl, cy + Mathf.Sin(a) * dl, 1f, hot);
                    }
                float cr = Mathf.Lerp(3.6f, 1.5f, t);
                Disc(p, w, cx, cy, cr + 0.9f, hot);
                Disc(p, w, cx, cy, cr, white);
            }
            for (int i = 0; i < 7; i++)
            {
                float a = (i / 7f) * Mathf.PI * 2f + Rnd(i, 3) * 0.7f, dist = Mathf.Lerp(3.6f, 11.2f, grow) * (0.7f + Rnd(i, 7) * 0.45f);
                int sx = Mathf.FloorToInt(cx + Mathf.Cos(a) * dist), sy = Mathf.FloorToInt(cy + Mathf.Sin(a) * dist);
                Color dc = i % 2 == 0 ? hot : warm;
                dc.a = fade * (0.55f + 0.45f * Rnd(i, 11));
                Px(p, w, sx, sy, dc);
                if (i % 2 == 0) Px(p, w, sx + 1, sy, dc);
            }
        }
        // ------------------------------------------------------------------ DashBurst 6x24
        static void DrawDash(Color[] p, int w, int f, int n)
        {
            float t = f / (float)(n - 1), fade = Mathf.Clamp01(1.18f - t * 1.02f), cx = 12f, cy = 12f;
            float rad = Mathf.Lerp(4f, 11.2f, Mathf.Sqrt(t)), thick = Mathf.Lerp(2.7f, 1.2f, t);
            Color ring = new Color(0.84f, 0.96f, 1f, fade * 0.9f), ringHi = new Color(1f, 1f, 1f, fade);
            for (int y = 0; y < w; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, d = Mathf.Sqrt(dx * dx + dy * dy), band = Mathf.Abs(d - rad);
                    if (band > thick * 0.5f) continue;
                    float seg = Mathf.Repeat(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg + t * 150f, 360f);
                    if (seg < 68f || (seg > 96f && seg < 150f) || seg > 240f) Px(p, w, x, y, band <= thick * 0.2f ? ringHi : ring);
                }
            for (int i = 0; i < 6; i++)
            {
                float a = (i / 6f) * Mathf.PI * 2f + 0.4f, dist = Mathf.Lerp(2.6f, 10.4f, Mathf.SmoothStep(0f, 1f, t)) * (0.74f + Rnd(i, 5) * 0.4f);
                float sz = Mathf.Lerp(2.9f, 1.1f, t) * (0.8f + Rnd(i, 9) * 0.5f), px = cx + Mathf.Cos(a) * dist, py = cy + Mathf.Sin(a) * dist;
                Disc(p, w, px, py, sz, new Color(1f, 0.96f, 0.85f, fade * 0.95f));
                if (sz > 1.5f) Disc(p, w, px - 0.4f, py + 0.4f, sz * 0.5f, new Color(1f, 1f, 1f, fade));
                if (f < 5) Px(p, w, Mathf.FloorToInt(cx + Mathf.Cos(a) * dist * 0.6f), Mathf.FloorToInt(cy + Mathf.Sin(a) * dist * 0.6f), new Color(1f, 0.94f, 0.8f, fade * 0.7f));
            }
            if (f <= 1) Disc(p, w, cx, cy, Mathf.Lerp(2.5f, 1.2f, t), new Color(1f, 1f, 1f, fade * 0.9f));
        }
        // ------------------------------------------------------------------ WaterSplash 6x24
        static void DrawWater(Color[] p, int w, int f, int n)
        {
            float t = f / (float)(n - 1), fade = Mathf.Clamp01(1.16f - t * 1.02f), cx = 12f;
            Color water = new Color(0.42f, 0.78f, 1f, fade * 0.92f), waterHi = new Color(0.82f, 0.96f, 1f, fade), deep = new Color(0.25f, 0.56f, 0.92f, fade);
            float rx = Mathf.Lerp(3.6f, 11.4f, Mathf.Sqrt(t)), ry = rx * 0.36f + 1.2f;
            ERing(p, w, cx, 4.6f, rx, ry, Mathf.Lerp(2f, 1f, t), water);
            if (f > 0) ERing(p, w, cx, 4.6f, rx * 0.6f, ry * 0.6f, 1f, deep);
            if (f <= 2) Ellipse(p, w, cx, 4.6f, 3.6f - f * 0.4f, 1.5f, waterHi);
            if (f <= 1)
            {
                Line(p, w, cx, 5f, cx, 10f - f * 2f, 1.6f, waterHi);
                Disc(p, w, cx - 1.6f, 9f - f, 1.1f, water);
                Disc(p, w, cx + 1.6f, 10f - f * 1.5f, 1.1f, waterHi);
            }
            float tt = t * 1.12f;
            for (int i = 0; i < 5; i++)
            {
                float spread = (i - 2f) / 2.5f, speed = 0.78f + Rnd(i, 4) * 0.32f;
                float px = cx + spread * 9.4f * tt * speed, py = 7f + Mathf.Max(-1.5f, 15.5f * speed * tt * (1f - tt));
                if (py < 2f || py > 23f) continue;
                Disc(p, w, px, py, i % 2 == 0 ? 1.3f : 1.05f, i % 2 == 0 ? waterHi : water);
                if (t < 0.75f) Disc(p, w, px, py + 1f, 0.8f, new Color(1f, 1f, 1f, fade));
            }
        }
        // ------------------------------------------------------------------ HarvestSparkle 6x24
        static void DrawHarvest(Color[] p, int w, int f, int n)
        {
            float t = f / (float)(n - 1), fade = Mathf.Clamp01(1.16f - t * 0.98f);
            Color gold = new Color(1f, 0.82f, 0.28f, fade), goldHi = new Color(1f, 0.96f, 0.68f, fade);
            Color green = new Color(0.45f, 0.9f, 0.4f, fade), greenHi = new Color(0.78f, 1f, 0.62f, fade);
            float[] sx = { 8f, 16f, 12.5f, 6.5f, 18f }, sy = { 8f, 7f, 15f, 15f, 16f };
            for (int i = 0; i < 5; i++)
            {
                float ph = Mathf.Repeat(t * 1.25f + i * 0.21f, 1f), r = Mathf.Sin(ph * Mathf.PI) * (3.4f + (i % 2) * 1.6f);
                if (r < 0.8f) continue;
                bool gs = i % 3 != 1;
                Star(p, w, sx[i], sy[i], r, gs ? goldHi : greenHi, gs ? gold : green, 1.1f + r * 0.12f);
            }
            for (int i = 0; i < 4; i++)
            {
                float px = 5f + Rnd(i, 2) * 14f + Mathf.Sin(t * 5f + i * 1.7f) * 1.8f, py = 4f + t * (8f + Rnd(i, 6) * 5f) + Rnd(i, 9) * 2f;
                if (py > 22.5f) continue;
                int ix = Mathf.FloorToInt(px), iy = Mathf.FloorToInt(py);
                Color lc = i % 2 == 0 ? green : greenHi;
                Px(p, w, ix, iy, lc);
                Px(p, w, ix + 1, iy, new Color(lc.r * 0.85f, lc.g * 0.92f, lc.b * 0.8f, lc.a));
                Px(p, w, ix, iy + 1, lc);
            }
            for (int i = 0; i < 5; i++)
            {
                float a = (i / 5f) * Mathf.PI * 2f + 0.6f, d = Mathf.Lerp(2f, 9f, t) * (0.8f + Rnd(i, 13) * 0.3f);
                Px(p, w, Mathf.FloorToInt(12f + Mathf.Cos(a) * d), Mathf.FloorToInt(12f + Mathf.Sin(a) * d), new Color(1f, 0.92f, 0.55f, fade * 0.8f));
            }
        }
        // ------------------------------------------------------------------ ChopBurst 6x24
        static void DrawChop(Color[] p, int w, int f, int n)
        {
            float t = f / (float)(n - 1), fade = Mathf.Clamp01(1.14f - t * 0.98f), cx = 12f, cy = 12f;
            Color wood = new Color(0.82f, 0.54f, 0.3f, fade), woodHi = new Color(1f, 0.8f, 0.5f, fade), stone = new Color(0.72f, 0.76f, 0.82f, fade);
            Color dust = new Color(0.95f, 0.9f, 0.78f, fade * 0.85f), white = new Color(1f, 1f, 0.94f, fade);
            if (f >= 1 && f <= 4)
            {
                float r = Mathf.Lerp(3.2f, 10.8f, Mathf.Sqrt(t));
                Ring(p, w, cx, cy, r, Mathf.Max(0.5f, r - Mathf.Lerp(2.2f, 1f, t)), new Color(1f, 0.9f, 0.68f, fade * 0.75f));
            }
            if (f <= 2)
            {
                for (int d = 0; d < 8; d++)
                {
                    float a = d * Mathf.PI * 0.25f + 0.2f, len = Mathf.Lerp(5.5f, 8.5f, t) * (d % 2 == 0 ? 1f : 0.65f);
                    Line(p, w, cx, cy, cx + Mathf.Cos(a) * len, cy + Mathf.Sin(a) * len, d % 2 == 0 ? 1.8f - t : 1f, d % 2 == 0 ? woodHi : white);
                }
                Disc(p, w, cx, cy, Mathf.Lerp(3.2f, 1.3f, t), white);
            }
            for (int i = 0; i < 6; i++)
            {
                float a = (i / 6f) * Mathf.PI * 2f + 0.35f, dist = Mathf.Lerp(2.4f, 8.8f, Mathf.SmoothStep(0f, 1f, t)) * (0.75f + Rnd(i, 3) * 0.35f);
                float sz = Mathf.Lerp(2.9f, 1.2f, t) * (0.8f + Rnd(i, 8) * 0.4f), px = cx + Mathf.Cos(a) * dist, py = cy + Mathf.Sin(a) * dist;
                Disc(p, w, px, py, sz, dust);
                if (sz > 1.5f) Disc(p, w, px - 0.4f, py + 0.3f, sz * 0.45f, white);
            }
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.9f + Rnd(i, 12) * 0.5f, dist = Mathf.Lerp(2.2f, 10.5f, t) * (0.7f + Rnd(i, 5) * 0.4f) - t * t * 2.3f;
                float px = cx + Mathf.Cos(a) * dist, py = cy + Mathf.Sin(a) * dist - t * t * 2.2f;
                if (px < 1f || px > w - 2f || py < 1f || py > w - 2f) continue;
                int ix = Mathf.FloorToInt(px), iy = Mathf.FloorToInt(py);
                Color cc = i % 3 == 0 ? stone : (i % 2 == 0 ? woodHi : wood);
                Px(p, w, ix, iy, cc); Px(p, w, ix + 1, iy, cc);
                if (i % 2 == 0) Px(p, w, ix, iy + 1, cc);
            }
        }
        // ------------------------------------------------------------------ RotPop 7x32
        static void DrawRot(Color[] p, int w, int f, int n)
        {
            float t = f / (float)(n - 1), cx = 16f, cy = 16f, fade = Mathf.Clamp01(1.2f - t * 1.05f);
            Color ember = new Color(1f, 0.55f, 0.18f, fade), emberHi = new Color(1f, 0.86f, 0.4f, fade);
            Color purple = new Color(0.72f, 0.34f, 0.9f, fade * 0.92f), purpleD = new Color(0.46f, 0.2f, 0.66f, fade * 0.9f);
            Color lime = new Color(0.68f, 0.96f, 0.34f, fade), limeHi = new Color(0.9f, 1f, 0.62f, fade);
            float rr = Mathf.Lerp(4f, 14.2f, Mathf.Sqrt(t));
            Ring(p, w, cx, cy, rr, Mathf.Max(0.5f, rr - Mathf.Lerp(3.2f, 1.1f, t)), ember);
            if (f <= 3)
            {
                float er = Mathf.Min(rr, 9.5f);
                Ring(p, w, cx, cy, er, Mathf.Max(0.4f, er - 1.5f), emberHi);
            }
            for (int i = 0; i < 7; i++)
            {
                float a = (i / 7f) * Mathf.PI * 2f + Rnd(i, 2) * 0.4f, dist = Mathf.Lerp(1.8f, 10.4f, Mathf.SmoothStep(0f, 1f, t)) * (0.78f + Rnd(i, 6) * 0.32f);
                float sz = Mathf.Lerp(3.6f, 1.5f, t) * (0.8f + Rnd(i, 10) * 0.45f), px = cx + Mathf.Cos(a) * dist, py = cy + Mathf.Sin(a) * dist;
                Disc(p, w, px, py, sz + 0.8f, purpleD);
                Disc(p, w, px - 0.3f, py + 0.3f, sz, purple);
                if (sz > 2f) Disc(p, w, px - 0.7f, py + 0.7f, sz * 0.42f, new Color(0.92f, 0.66f, 1f, fade));
            }
            if (f <= 1) Disc(p, w, cx, cy, Mathf.Lerp(5f, 2.4f, t * 2f), new Color(1f, 1f, 0.9f, fade));
            for (int i = 0; i < 9; i++)
            {
                float a = (i / 9f) * Mathf.PI * 2f + 0.5f + Rnd(i, 14) * 0.5f;
                float dist = Mathf.Lerp(3f, 14.6f, Mathf.Sqrt(Mathf.Clamp01(t * 1.05f))) * (0.68f + Rnd(i, 4) * 0.4f);
                float px = cx + Mathf.Cos(a) * dist, py = cy + Mathf.Sin(a) * dist + t * t * 1.5f;
                if (px < 1f || px > w - 2f || py < 1f || py > w - 2f) continue;
                int ix = Mathf.FloorToInt(px), iy = Mathf.FloorToInt(py);
                Color sc = i % 3 == 0 ? limeHi : lime;
                Px(p, w, ix, iy, sc);
                if (i % 2 == 0) Px(p, w, ix + 1, iy + 1, sc);
            }
        }
    }
}
