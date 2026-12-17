using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    /// <summary>HUD icin kodla cizilmis kucuk pixel ikonlar (12x12 harita -> Texture2D, point filter).</summary>
    public static class PixelIcons
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        static readonly Dictionary<string, string[]> Maps = new Dictionary<string, string[]>
        {
            {"wood", new[]{
                "............",
                "............",
                "...aaaaaa...",
                "..acccbbba..",
                ".aaccbbbbba.",
                ".abcbbbbbba.",
                ".aabbbbbbba.",
                "..abbbbbba..",
                "...aaaaaa...",
                "............",
                "............",
                "............"}},
            {"stone", new[]{
                "............",
                "............",
                "....aaaa....",
                "...abbbba...",
                "..abcccbba..",
                "..abccbbba..",
                ".abbcbbbbba.",
                ".abbbbbbbba.",
                ".aabbbbbbaa.",
                "..aaaaaaaa..",
                "............",
                "............"}},
            {"fiber", new[]{
                "............",
                ".....g......",
                "..g..g...g..",
                "..g..g...g..",
                "..g.gg..gg..",
                "..g.g...g...",
                ".gg.g..gg...",
                ".g.gg..g.g..",
                ".g.g..gg.g..",
                "..gg.g...g..",
                "...g.g..gg..",
                "............"}},
            {"seed", new[]{
                "............",
                ".....h......",
                "....hh......",
                "....h.......",
                "....aaaa....",
                "...aabbaa...",
                "..aabbbbaa..",
                "..abbbbbba..",
                "..abbbbbba..",
                "..aabbbbaa..",
                "...aaaaaa...",
                "............"}},
            {"crop", new[]{
                "............",
                "............",
                "......gg....",
                ".....ggg....",
                "...aabbbaa..",
                "..abbabbbaa.",
                "..abcabbba..",
                "..abcabbba..",
                "..abbabbba..",
                "...aababa...",
                "..aabbbbaa..",
                "............"}},
            {"hoe", new[]{
                "............",
                ".........ccc",
                "........ccbc",
                ".......aacc.",
                "......aa....",
                ".....aa.....",
                "....aa......",
                "...aa.......",
                "..aa........",
                "..a.........",
                "............",
                "............"}},
            {"seedbag", new[]{
                "............",
                ".....h......",
                "....hh......",
                "....h.......",
                "....aaaa....",
                "...aabbaa...",
                "..aabbbbaa..",
                "..abbbbbba..",
                "..abbbbbba..",
                "..aabbbbaa..",
                "...aaaaaa...",
                "............"}},
            {"bucket", new[]{
                "............",
                "....aaaa....",
                "...a....a...",
                "..bbbbbbbb..",
                "..bccccccb..",
                "..bcbccbcb..",
                "..bccccccb..",
                "..bbccccbb..",
                "...bccccb...",
                "...bbbbbb...",
                "............",
                "............"}},
            {"basket", new[]{
                "............",
                "....g..g....",
                "...gg.gg....",
                "..aaaaaaaa..",
                "..ababababa.",
                "..ababababa.",
                "..ababababa.",
                "..ababababa.",
                "...aaaaaaa..",
                "............",
                "............",
                "............"}},
            {"axe", new[]{
                "............",
                "......cccc..",
                ".....ccccc..",
                "....aacc....",
                "...aa.......",
                "..aa........",
                ".aa.........",
                "aa..........",
                "............",
                "............",
                "............",
                "............"}},
        };

        static readonly Dictionary<string, Dictionary<char, Color>> Pals = new Dictionary<string, Dictionary<char, Color>>
        {
            {"wood", Pal("a=5a3a22,b=8a5c38,c=c89a5e")},
            {"stone", Pal("a=5f656e,b=8a9099,c=bfc5cd")},
            {"fiber", Pal("g=6db24e")},
            {"seed", Pal("a=9a7436,b=d9b45e,h=6db24e")},
            {"crop", Pal("a=c9641f,b=e8792e,c=f7a04a,g=5a7a3a")},
            {"hoe", Pal("a=8a5a36,c=b6bcc4")},
            {"seedbag", Pal("a=9a7436,b=d9b45e,h=6db24e")},
            {"bucket", Pal("a=3f5a78,b=4a86c8,c=8fc6f0")},
            {"basket", Pal("a=7c5830,b=b8834f,g=6db24e")},
            {"axe", Pal("a=8a5a36,c=b6bcc4")},
        };

        static Dictionary<char, Color> Pal(string spec)
        {
            var d = new Dictionary<char, Color>();
            foreach (string part in spec.Split(','))
            {
                string[] kv = part.Split('=');
                if (kv.Length == 2) d[kv[0][0]] = Cfg.Hex(kv[1]);
            }
            return d;
        }

        public static Texture2D Get(string name)
        {
            Texture2D t;
            if (cache.TryGetValue(name, out t) && t != null) return t;
            string[] rows;
            Dictionary<char, Color> pal;
            if (!Maps.TryGetValue(name, out rows) || !Pals.TryGetValue(name, out pal)) return null;
            int h = rows.Length, w = rows[0].Length;
            t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.hideFlags = HideFlags.HideAndDontSave;
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                string row = rows[h - 1 - y]; // Texture2D satirlari alttan üste
                for (int x = 0; x < w; x++)
                {
                    char ch = x < row.Length ? row[x] : '.';
                    Color c;
                    if (ch != '.' && pal.TryGetValue(ch, out c)) c.a = 1f;
                    else c = new Color(0f, 0f, 0f, 0f);
                    px[y * w + x] = c;
                }
            }
            t.SetPixels(px);
            t.Apply();
            cache[name] = t;
            return t;
        }
    }
}
