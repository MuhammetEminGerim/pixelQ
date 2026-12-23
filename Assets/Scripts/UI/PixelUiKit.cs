using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    /// <summary>Crisp beveled pixel-art UI frame renderer and 16x16 roguelite weapon/stat icon atlas.</summary>
    public static class PixelUiKit
    {
        static Texture2D whitePx;
        static readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>(28);
        static bool built;

        public static readonly Color DarkOuter = Cfg.Hex("120e1c");
        public static readonly Color PanelBg = new Color(0.11f, 0.095f, 0.155f, 0.94f);
        public static readonly Color PanelInner = new Color(0.16f, 0.14f, 0.22f, 0.96f);
        public static readonly Color GoldRim = Cfg.Hex("e8b24c");
        public static readonly Color GoldLight = Cfg.Hex("ffe58a");
        public static readonly Color GoldDark = Cfg.Hex("8c5d22");

        public static void Ensure()
        {
            if (built) return;
            built = true;
            whitePx = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            whitePx.SetPixel(0, 0, Color.white);
            whitePx.Apply();
            BuildIcons();
        }

        public static Color RarityColor(CardRarity r)
        {
            switch (r)
            {
                case CardRarity.Legendary: return Cfg.Hex("ffca3a");
                case CardRarity.Epic: return Cfg.Hex("c46cff");
                case CardRarity.Rare: return Cfg.Hex("4cb8ff");
                default: return Cfg.Hex("b8c4d4");
            }
        }

        public static Color RarityBg(CardRarity r)
        {
            switch (r)
            {
                case CardRarity.Legendary: return new Color(0.22f, 0.15f, 0.06f, 0.97f);
                case CardRarity.Epic: return new Color(0.18f, 0.10f, 0.24f, 0.97f);
                case CardRarity.Rare: return new Color(0.09f, 0.15f, 0.24f, 0.97f);
                default: return new Color(0.13f, 0.13f, 0.18f, 0.96f);
            }
        }

        public static void RectFill(Rect r, Color c)
        {
            Ensure();
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, whitePx);
            GUI.color = old;
        }

        /// <summary>Draws a crisp beveled pixel-art roguelite panel with dark outline, metallic rim, sheen, and corner rivets.</summary>
        public static void BevelPanel(Rect r, Color fill, Color rim, float border = 3f, bool rivets = true)
        {
            Ensure();
            // Drop shadow
            RectFill(new Rect(r.x + 4f, r.y + 5f, r.width, r.height), new Color(0.03f, 0.02f, 0.05f, 0.55f));
            // Outer dark outline
            RectFill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), DarkOuter);
            // Rim border
            RectFill(r, rim);
            // Inner dark bevel
            Rect inner = new Rect(r.x + border, r.y + border, r.width - border * 2f, r.height - border * 2f);
            RectFill(inner, DarkOuter);
            Rect body = new Rect(inner.x + 1.5f, inner.y + 1.5f, inner.width - 3f, inner.height - 3f);
            RectFill(body, fill);
            // Top subtle highlight sheen
            RectFill(new Rect(body.x, body.y, body.width, Mathf.Min(10f, body.height * 0.22f)), new Color(1f, 0.98f, 0.92f, 0.06f));
            // Bottom subtle depth shade
            RectFill(new Rect(body.x, body.yMax - 6f, body.width, 6f), new Color(0f, 0f, 0f, 0.22f));

            if (rivets && r.width >= 60f && r.height >= 40f)
            {
                Color rv = Color.Lerp(rim, Color.white, 0.35f);
                float sz = 4f, pad = border + 4f;
                RectFill(new Rect(r.x + pad, r.y + pad, sz, sz), rv);
                RectFill(new Rect(r.xMax - pad - sz, r.y + pad, sz, sz), rv);
                RectFill(new Rect(r.x + pad, r.yMax - pad - sz, sz, sz), rv);
                RectFill(new Rect(r.xMax - pad - sz, r.yMax - pad - sz, sz, sz), rv);
            }
        }

        public static void GlowBar(Rect r, float fill01, Color barCol, Color bgCol, Color rimCol)
        {
            Ensure();
            RectFill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), DarkOuter);
            RectFill(r, rimCol);
            Rect inn = new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f);
            RectFill(inn, bgCol);
            float fw = inn.width * Mathf.Clamp01(fill01);
            if (fw > 1f)
            {
                RectFill(new Rect(inn.x, inn.y, fw, inn.height), barCol);
                RectFill(new Rect(inn.x, inn.y, fw, Mathf.Max(3f, inn.height * 0.34f)), Color.Lerp(barCol, Color.white, 0.38f));
                RectFill(new Rect(inn.x, inn.yMax - 3f, fw, 3f), Color.Lerp(barCol, Color.black, 0.32f));
            }
        }

        public static Texture2D Icon(string key)
        {
            Ensure();
            Texture2D t;
            return icons.TryGetValue(key, out t) ? t : null;
        }

        public static void DrawIcon(string key, Rect r, Color? tint = null)
        {
            Texture2D t = Icon(key);
            if (t == null) return;
            Color old = GUI.color;
            GUI.color = tint ?? Color.white;
            GUI.DrawTexture(r, t, ScaleMode.ScaleToFit, true);
            GUI.color = old;
        }

        static void AddIcon(string key, string[] rows, Color a, Color b, Color c)
        {
            int sz = rows.Length;
            var t = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    char ch = rows[sz - 1 - y][x];
                    Color col = ch == '#' ? DarkOuter : ch == 'A' ? a : ch == 'B' ? b : ch == 'C' ? c : Color.clear;
                    t.SetPixel(x, y, col);
                }
            t.Apply();
            icons[key] = t;
        }

        static void BuildIcons()
        {
            // Sunblade (golden sword)
            AddIcon("w_sunblade", new[] {
                "..........##....", ".........#BB#...", "........#BAAB#..", ".......#BAAB#...",
                "......#BAAB#....", ".....#BAAB#.....", "....#BAAB#......", "...#BAAB#.......",
                "..#BAAB#........", ".##AAB#.........", "#CC##B#.........", ".#CC##..........",
                "..#C#C#.........", ".#C#.#C#........", ".##...##........", "................"
            }, Cfg.Hex("ffd84a"), Color.white, Cfg.Hex("b86828"));

            // Orbiting Scythes
            AddIcon("w_scythes", new[] {
                "....########....", "..##BBBBBBBB##..", ".#BAAA####AAAB#.", "#BAA##....##AAB#",
                "#BA#........#AB#", "#B#...####...#B#", ".....#CCCC#.....", "....#CC##CC#....",
                "....#CC##CC#....", ".....#CCCC#.....", "#B#...####...#B#", "#BA#........#AB#",
                "#BAA##....##AAB#", ".#BAAA####AAAB#.", "..##BBBBBBBB##..", "....########...."
            }, Cfg.Hex("54e4ff"), Color.white, Cfg.Hex("7e56c8"));

            // Chain Lightning
            AddIcon("w_lightning", new[] {
                ".......#####....", "......#BBBA#....", ".....#BBAA#.....", "....#BBAA#......",
                "...#BBAA#.......", "..#BBAAAAAA#....", "..#BBBBBBAA#....", "......#BBAA#....",
                ".....#BBAA#.....", "....#BBAA#......", "...#BBAA#.......", "..#BBAA#........",
                "..#BBA#.........", "..#BA#..........", "..##............", "................"
            }, Cfg.Hex("58dcff"), Color.white, Cfg.Hex("ffe868"));

            // Fireball
            AddIcon("w_fireball", new[] {
                ".......##.......", "......#AA#......", ".....#AAAA#.....", "....#AA##AA#....",
                "...#AABBBBAA#...", "..#AABBBBBAA#...", "..#ABBCBBBAA#...", ".#AABCCCBAA#....",
                ".#AABCCCBAAA#...", ".#AABBBBBAAA#...", "..#AABBBBAA#....", "..#AAAAAAA#.....",
                "...#AAAAA#......", "....#####.......", "................", "................"
            }, Cfg.Hex("ff5a22"), Cfg.Hex("ffb830"), Color.white);

            // Boomerang Axe
            AddIcon("w_boomerang", new[] {
                "....######......", "..##BBBBBB##....", ".#BAAAAAAAAAB#..", "#BAAA####AAAAB#.",
                "#BAA#....#AAAB#.", ".###......#AAB#.", "..........#AAB#.", ".........#AAAB#.",
                "........#AAAAB#.", ".......#AAAB##..", "......#AAAB#....", ".....#CCCB#.....",
                "....#CCCB#......", "....#CCB#.......", ".....###........", "................"
            }, Cfg.Hex("f8b838"), Cfg.Hex("fff4b8"), Cfg.Hex("9c5c28"));

            // Shockwave Nova
            AddIcon("w_shockwave", new[] {
                ".....######.....", "...##AAAAAA##...", "..#AA######AA#..", ".#A##BBBBBB##A#.",
                ".#A#BB####BB#A#.", "#A#B##CCCC##B#A#", "#A#B#CCCCCC#B#A#", "#A#B#CCCCCC#B#A#",
                "#A#B#CCCCCC#B#A#", "#A#B##CCCC##B#A#", ".#A#BB####BB#A#.", ".#A##BBBBBB##A#.",
                "..#AA######AA#..", "...##AAAAAA##...", ".....######.....", "................"
            }, Cfg.Hex("b864ff"), Cfg.Hex("e4b8ff"), Color.white);

            // Heart & Empty Heart
            string[] heart = {
                "................", "..####....####..", ".#BBBB#..#BBBB#.", "#BBAAA####AAABB#",
                "#BAAAAAAAAAAAA#.", "#AAAAAAAAAAAAA#.", "#AAAAAAAAAAAAA#.", ".#AAAAAAAAAAA#..",
                "..#AAAAAAAAA#...", "...#AAAAAAA#....", "....#AAAAA#.....", ".....#AAA#......",
                "......#A#.......", ".......#........", "................", "................"
            };
            AddIcon("ic_heart", heart, Cfg.Hex("f03e52"), Cfg.Hex("ff9ca8"), Color.white);
            AddIcon("ic_heart_empty", heart, Cfg.Hex("3a2b3c"), Cfg.Hex("523e54"), Cfg.Hex("3a2b3c"));

            // Skull (Kills)
            AddIcon("ic_skull", new[] {
                "....########....", "..##BBBBBBBB##..", ".#BBAAAAAAAAAB#.", ".#BAAAAAAAAAAAB#",
                "#BAAAAAAAAAAAAAB", "#BAA###AA###AAAB", "#BAA###AA###AAAB", "#BAAAAAAAAAAAAAB",
                ".#BAAA####AAAAB.", "..#BAAAAAAAAAB#.", "...#B#B##B#B#...", "...#B#B##B#B#...",
                "....#########...", "................", "................", "................"
            }, Cfg.Hex("dce2ee"), Color.white, Cfg.Hex("1b1828"));

            // Coin (Gold)
            AddIcon("ic_coin", new[] {
                "....########....", "..##BBBBBBBB##..", ".#BBAAAAAAAAAB#.", ".#BAABBBBBAAAB#.",
                "#BAABBAABBBAAAB#", "#BAABBAABBBAAAB#", "#BAABBAABBBAAAB#", "#BAABBAABBBAAAB#",
                "#BAABBAABBBAAAB#", "#BAABBAABBBAAAB#", ".#BAABBBBBAAAB#.", ".#BAAAAAAAAAAB#.",
                "..##AAAAAAAA##..", "....########....", "................", "................"
            }, Cfg.Hex("f4b632"), Cfg.Hex("fff4a8"), Cfg.Hex("c47c18"));

            // Star / Crit / Overdrive / Stat shortcuts
            string[] star = {
                ".......##.......", "......#BB#......", "......#BA#......", ".....#BAAA#.....",
                ".####BAAAA####..", "#BBBBAAAAAABBB#.", ".#BAAAAAAAAAA#..", "..#BAAAAAAAA#...",
                "...#BAAAAAA#....", "..#BAAAAAAAA#...", "..#BAAA##AAAB#..", ".#BAAA#..#AAAB#.",
                ".#BA##....##AB#.", ".##..........##.", "................", "................"
            };
            AddIcon("ic_star", star, Cfg.Hex("ffcf3c"), Color.white, Cfg.Hex("ff9824"));
            AddIcon("s_crit", star, Cfg.Hex("ff9234"), Cfg.Hex("fff09c"), Color.white);
            AddIcon("s_over", star, Cfg.Hex("ff5cf0"), Color.white, Cfg.Hex("ffda48"));
            AddIcon("s_dmg", icons["w_sunblade"] != null ? new[] {
                "......####......", ".....#BBBB#.....", "....#BAAAAB#....", "...#BAAAAAAB#...",
                "..#BAAAAAAAAB#..", "..#BAAA##AAAB#..", "...####BB####...", "......#BB#......",
                "......#BA#......", "......#BA#......", "......#BA#......", "......#BA#......",
                "......#BA#......", "......####......", "................", "................"
            } : star, Cfg.Hex("ff5c5c"), Cfg.Hex("ffd4a8"), Color.white);
            AddIcon("s_spd", icons["w_lightning"] != null ? new[] {
                "................", "....########....", "..##BBBBBBBB##..", ".#BAAAAAAAAAAB#.",
                "#BAA#AAAAAA#AAB#", "#BAAAA#AA#AAAAB#", "#BAAAAA##AAAAAB#", "#BAAAAA##AAAAAB#",
                "#BAAAA#AA#AAAAB#", "#BAA#AAAAAA#AAB#", ".#BAAAAAAAAAAB#.", "..##AAAAAAAA##..",
                "....########....", "................", "................", "................"
            } : star, Cfg.Hex("ffe048"), Color.white, Cfg.Hex("ff9830"));
            AddIcon("s_move", new[] {
                "................", "........#####...", ".......#BBBB#...", "......#BAAAAB#..",
                ".....#BAAAAAB#..", "....#BAAAAAB#...", "..##BAAAAAB#....", ".#BBAAAAAAB#....",
                "#BAAAAAAAAB#....", "#BAAAAAAAAB#....", ".#BBBBBBBB#.....", "..########......",
                "................", "................", "................", "................"
            }, Cfg.Hex("58f0b8"), Color.white, Cfg.Hex("249878"));
            AddIcon("s_mag", new[] {
                "................", "..####....####..", ".#BBBB#..#BBBB#.", ".#B##B#..#B##B#.",
                ".#AAAA#..#AAAA#.", ".#AAAA#..#AAAA#.", ".#AAAA#..#AAAA#.", ".#AAAA#..#AAAA#.",
                ".#AAAA####AAAA#.", ".#AAAAAAAAAAAA#.", "..#AAAAAAAAAA#..", "...##AAAAAA##...",
                ".....######.....", "................", "................", "................"
            }, Cfg.Hex("54d8ff"), Color.white, Cfg.Hex("f04868"));
            AddIcon("s_hp", heart, Cfg.Hex("52e878"), Cfg.Hex("c4ffd4"), Color.white);
            AddIcon("s_proj", star, Cfg.Hex("68c8ff"), Color.white, Cfg.Hex("3878e8"));
            AddIcon("s_leech", heart, Cfg.Hex("d448ff"), Cfg.Hex("ffb8ff"), Color.white);
            AddIcon("s_dash", new[] {
                "................", "......####......", "....##BBBB##....", "...#BAAAAAAB#...",
                "..#BAAAAAAAA#...", ".#BAAA####AAAB#.", ".#BAAA#CC#AAAB#.", ".#BAAA#CC#AAAB#.",
                ".#BAAA####AAAB#.", "..#BAAAAAAAA#...", "...#BAAAAAAB#...", "....##AAAA##....",
                "......####......", "................", "................", "................"
            }, Cfg.Hex("ff8830"), Cfg.Hex("ffe878"), Color.white);
        }
    }
}
