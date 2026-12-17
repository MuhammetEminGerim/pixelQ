using UnityEngine;

namespace Filiz
{
    /// <summary>Gökyüzü için kodla üretilen küçük pixel dokular (hepsi FilterMode.Point + TextureWrapMode.Clamp).</summary>
    public static class SkyTextures
    {
        public static Texture2D MakeTex(Color32[] px, int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        /// <summary>Kare basamakli günes diski + isin uclari (16x16).</summary>
        public static Texture2D MakeSunTex()
        {
            int s = 16; var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Abs(x - 7.5f), dy = Mathf.Abs(y - 7.5f), d = Mathf.Max(dx, dy);
                    Color c = Color.clear;
                    if (d <= 2.6f) c = new Color(1f, 0.99f, 0.88f);
                    else if (d <= 4.2f) c = new Color(1f, 0.9f, 0.52f);
                    else if (d <= 5.6f) c = new Color(1f, 0.74f, 0.34f);
                    else if ((dx <= 0.6f && dy >= 6.6f) || (dy <= 0.6f && dx >= 6.6f)) c = new Color(1f, 0.74f, 0.34f);
                    px[y * s + x] = c;
                }
            return MakeTex(px, s, s);
        }

        /// <summary>Hilal seklinde parlayan pixel ay (16x16).</summary>
        public static Texture2D MakeMoonTex()
        {
            int s = 16; var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float ax = x - 7f, ay = y - 8f, bx = x - 9.6f, by = y - 9.2f;
                    float ra = ax * ax + ay * ay, rb = bx * bx + by * by;
                    bool inA = ra <= 6.2f * 6.2f, inB = rb <= 5.4f * 5.4f;
                    float r = Mathf.Sqrt(ra);
                    Color c = Color.clear;
                    if (inA && !inB) c = r > 5.2f ? new Color(0.78f, 0.82f, 0.96f) : new Color(0.95f, 0.96f, 1f);
                    else if (!inA && !inB && r > 6.2f && r < 7.6f && ((x + y) & 1) == 0) c = new Color(0.76f, 0.83f, 1f, 0.3f); // ince dis halka (kare kutu degil)
                    px[y * s + x] = c;
                }
            return MakeTex(px, s, s);
        }

        /// <summary>Artı seklinde minik yildiz (5x5).</summary>
        public static Texture2D MakeStarTex()
        {
            string[] rows = { "..a..", "..b..", "abXba", "..b..", "..a.." };
            var px = new Color32[25];
            for (int y = 0; y < 5; y++)
                for (int x = 0; x < 5; x++)
                {
                    char ch = rows[4 - y][x];
                    if (ch == 'a') px[y * 5 + x] = new Color(1f, 1f, 1f, 0.42f);
                    else if (ch == 'b') px[y * 5 + x] = new Color(1f, 0.98f, 0.92f, 0.78f);
                    else if (ch == 'X') px[y * 5 + x] = new Color(1f, 0.99f, 0.94f, 1f);
                    else px[y * 5 + x] = Color.clear;
                }
            return MakeTex(px, 5, 5);
        }

        /// <summary>Bloklu pixel bulut (3 varyasyon, alt satirlar hafif saydam).</summary>
        public static Texture2D MakeCloudTex(int v)
        {
            int w = v == 1 ? 26 : (v == 0 ? 32 : 36), h = v == 0 ? 14 : (v == 1 ? 12 : 13);
            var px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = Color.clear;
            int[][] rects = v == 0
                ? new[] { new[] { 4, 28, 2, 6 }, new[] { 8, 24, 6, 9 }, new[] { 10, 16, 9, 12 }, new[] { 18, 22, 9, 11 }, new[] { 6, 10, 6, 8 }, new[] { 25, 29, 5, 7 } }
                : (v == 1
                    ? new[] { new[] { 3, 23, 2, 6 }, new[] { 7, 19, 6, 9 }, new[] { 9, 14, 9, 11 }, new[] { 15, 18, 9, 10 }, new[] { 19, 22, 6, 8 } }
                    : new[] { new[] { 5, 31, 3, 6 }, new[] { 9, 27, 6, 9 }, new[] { 12, 18, 9, 12 }, new[] { 20, 26, 9, 11 }, new[] { 25, 30, 7, 9 }, new[] { 2, 6, 5, 7 } });
            for (int r = 0; r < rects.Length; r++)
            {
                int[] q = rects[r];
                for (int y = q[2]; y < q[3]; y++)
                    for (int x = q[0]; x < q[1]; x++)
                        if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = new Color(1f, 1f, 1f, y <= 3 ? 0.78f : 1f);
            }
            return MakeTex(px, w, h);
        }
    }
}
