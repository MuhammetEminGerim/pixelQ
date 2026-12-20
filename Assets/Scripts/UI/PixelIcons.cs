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
            {"gold", new[]{
                "............",
                "....aaaa....",
                "...abbbba...",
                "..abccbbba..",
                "..abcbbbba..",
                "..abbcbbba..",
                "..abbbcbba..",
                "..abbbcbba..",
                "...abbbba...",
                "....aaaa....",
                "............",
                "............"}},
            {"sprinkler", new[]{
                "............",
                "..c..aa..c..",
                ".c..acca..c.",
                "....aaaa....",
                ".....bb.....",
                "....abbb....",
                ".....bb.....",
                ".....bb.....",
                "....bbbb....",
                "...aaaaaa...",
                "............",
                "............"}},
            {"cabin", new[]{
                "............",
                ".....aa.....",
                "....abba....",
                "...abbbba...",
                "..abbbbbba..",
                ".aaaaaaaaaa.",
                "..acccccca..",
                "..acccddca..",
                "..acccddca..",
                "..aaaaaaaa..",
                "............",
                "............"}},
            {"crate", new[]{
                "............",
                "..aaaaaaaa..",
                ".abbbbbbbba.",
                ".abccccccba.",
                ".abcbccbcba.",
                ".abccbbccba.",
                ".abcbccbcba.",
                ".abccccccba.",
                ".abbbbbbbba.",
                "..aaaaaaaa..",
                "............",
                "............"}},
            {"fish", new[]{
                "............",
                "............",
                ".....aaaa...",
                "...aabbbba..",
                ".a.abbbcbba.",
                "aaabbbkccba.",
                ".a.abbbccba.",
                "...aabbbba..",
                ".....aaaa...",
                "............",
                "............",
                "............"}},
            {"ore", new[]{
                "............",
                ".....aa.....",
                "....acca....",
                "...abccba...",
                "..abbbccba..",
                "..abbbbbba..",
                ".abccbbbba..",
                ".abccbbbbba.",
                "..aaaaaaaa..",
                "............",
                "............",
                "............"}},
            {"rod", new[]{
                "............",
                ".........a..",
                "........a.c.",
                ".......a..c.",
                "......a...c.",
                ".....a....c.",
                "....a.....b.",
                "...a........",
                "..a.........",
                ".a..........",
                "............",
                "............"}},
            {"book", new[]{
                "............",
                "..aaaaaaaa..",
                "..abbbbbba..",
                "..abccccba..",
                "..abbbbbba..",
                "..abccccba..",
                "..abbbbbba..",
                "..abbbbbba..",
                "..adddddda..",
                "..aaaaaaaa..",
                "............",
                "............"}},
            {"tractor", new[]{
                "............",
                ".....aaaa...",
                "....acccca..",
                "..aaaaaaaa..",
                ".abbbbbbbba.",
                ".abbbbbbbba.",
                ".aaddddbbba.",
                ".addddaaada.",
                "..addd..ada.",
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
            {"gold", Pal("a=9c6c18,b=f2bc38,c=fff098")},
            {"sprinkler", Pal("a=5a4228,b=c8923c,c=74d4f8")},
            {"cabin", Pal("a=4a301e,b=9c5a32,c=c48c52,d=ffd878")},
            {"crate", Pal("a=4f321e,b=8c5a32,c=c28c50")},
            {"fish", Pal("a=243248,b=5ab4d4,c=e4f4f0,k=1b1828")},
            {"ore", Pal("a=3e4652,b=6e7884,c=70e0f8")},
            {"rod", Pal("a=8a5a36,b=e85848,c=c4d8e8")},
            {"book", Pal("a=3c2a20,b=6a8e48,c=f0dca0,d=d8c494")},
            {"tractor", Pal("a=362024,b=d84438,c=98d8f0,d=2c2e36")},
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
