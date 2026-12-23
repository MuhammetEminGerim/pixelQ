using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    /// <summary>Steam-grade pixel-art UI kit: Pixelify Sans typography, 16-bit icon atlas, beveled & Mythic frames.</summary>
    public static class PixelUiKit
    {
        static Texture2D whitePx;
        static Texture2D iconAtlas;
        static Font fontRegular, fontBold;
        static readonly Dictionary<string, Texture2D> fallbackIcons = new Dictionary<string, Texture2D>(16);
        static readonly Dictionary<string, Vector2Int> atlasCells = new Dictionary<string, Vector2Int>(24);
        static bool built;

        public static readonly Color DarkOuter = Cfg.Hex("120e1c");
        public static readonly Color PanelBg = new Color(0.105f, 0.09f, 0.155f, 0.94f);
        public static readonly Color PanelInner = new Color(0.155f, 0.135f, 0.22f, 0.96f);
        public static readonly Color GoldRim = Cfg.Hex("e8b24c");
        public static readonly Color GoldLight = Cfg.Hex("ffe58a");
        public static readonly Color GoldDark = Cfg.Hex("8c5d22");
        public static readonly Color MythicRim = Cfg.Hex("ff4868");

        public static Font FontRegular { get { Ensure(); return fontRegular; } }
        public static Font FontBold { get { Ensure(); return fontBold != null ? fontBold : fontRegular; } }
        public static bool HasPixelFont { get { Ensure(); return fontRegular != null; } }
        public static bool HasIconAtlas { get { Ensure(); return iconAtlas != null; } }

        public static void Ensure()
        {
            if (built) return;
            built = true;
            whitePx = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            whitePx.SetPixel(0, 0, Color.white);
            whitePx.Apply();

            fontRegular = Resources.Load<Font>("Fonts/PixelFont");
            fontBold = Resources.Load<Font>("Fonts/PixelFontBold");
            if (fontBold == null) fontBold = fontRegular;

            iconAtlas = Resources.Load<Texture2D>("Sprites/icons_roguelite");
            if (iconAtlas != null)
            {
                iconAtlas.filterMode = FilterMode.Point;
                iconAtlas.wrapMode = TextureWrapMode.Clamp;
                iconAtlas.anisoLevel = 0;
            }
            MapAtlasCells();
            BuildFallbackIcons();
        }

        static void MapAtlasCells()
        {
            // Row 0 (top): Sunblade, Scythes, Lightning, Fireball
            atlasCells["w_sunblade"] = new Vector2Int(0, 0);
            atlasCells["w_scythes"] = new Vector2Int(1, 0);
            atlasCells["w_lightning"] = new Vector2Int(2, 0);
            atlasCells["w_fireball"] = new Vector2Int(3, 0);
            // Row 1: Boomerang, Shockwave, Mythic Crown, Winged Boot
            atlasCells["w_boomerang"] = new Vector2Int(0, 1);
            atlasCells["w_shockwave"] = new Vector2Int(1, 1);
            atlasCells["ic_crown"] = new Vector2Int(2, 1);
            atlasCells["ic_star"] = new Vector2Int(2, 1);
            atlasCells["s_over"] = new Vector2Int(2, 1);
            atlasCells["s_crit"] = new Vector2Int(2, 1);
            atlasCells["s_move"] = new Vector2Int(3, 1);
            // Row 2: Ruby Heart, Gold Coin, Ivory Skull, Magnet
            atlasCells["ic_heart"] = new Vector2Int(0, 2);
            atlasCells["s_hp"] = new Vector2Int(0, 2);
            atlasCells["s_leech"] = new Vector2Int(0, 2);
            atlasCells["ic_coin"] = new Vector2Int(1, 2);
            atlasCells["ic_skull"] = new Vector2Int(2, 2);
            atlasCells["s_mag"] = new Vector2Int(3, 2);
            // Row 3 (bottom): 3 Hero Portraits + Ornate Boss Chest
            atlasCells["hero_0"] = new Vector2Int(0, 3);
            atlasCells["hero_1"] = new Vector2Int(1, 3);
            atlasCells["hero_2"] = new Vector2Int(2, 3);
            atlasCells["ic_chest"] = new Vector2Int(3, 3);
            // Stat aliases mapped to crisp atlas icons
            atlasCells["s_dmg"] = new Vector2Int(0, 0);
            atlasCells["s_spd"] = new Vector2Int(2, 0);
            atlasCells["s_proj"] = new Vector2Int(0, 1);
            atlasCells["s_dash"] = new Vector2Int(3, 0);
        }

        public static Color RarityColor(CardRarity r)
        {
            switch (r)
            {
                case CardRarity.Mythic: return Cfg.Hex("ff4868");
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
                case CardRarity.Mythic: return new Color(0.26f, 0.07f, 0.14f, 0.98f);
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
            RectFill(new Rect(r.x + 4f, r.y + 5f, r.width, r.height), new Color(0.03f, 0.02f, 0.05f, 0.55f));
            RectFill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), DarkOuter);
            RectFill(r, rim);
            Rect inner = new Rect(r.x + border, r.y + border, r.width - border * 2f, r.height - border * 2f);
            RectFill(inner, DarkOuter);
            Rect body = new Rect(inner.x + 1.5f, inner.y + 1.5f, inner.width - 3f, inner.height - 3f);
            RectFill(body, fill);
            RectFill(new Rect(body.x, body.y, body.width, Mathf.Min(10f, body.height * 0.22f)), new Color(1f, 0.98f, 0.92f, 0.07f));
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

        public static void GlowBar(Rect r, float fill01, Color barCol, Color bgCol, Color rimCol, float lagFill01 = -1f)
        {
            Ensure();
            RectFill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), DarkOuter);
            RectFill(r, rimCol);
            Rect inn = new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f);
            RectFill(inn, bgCol);
            if (lagFill01 > fill01)
            {
                float lw = inn.width * Mathf.Clamp01(lagFill01);
                RectFill(new Rect(inn.x, inn.y, lw, inn.height), new Color(1f, 0.96f, 0.88f, 0.85f));
            }
            float fw = inn.width * Mathf.Clamp01(fill01);
            if (fw > 1f)
            {
                RectFill(new Rect(inn.x, inn.y, fw, inn.height), barCol);
                RectFill(new Rect(inn.x, inn.y, fw, Mathf.Max(3f, inn.height * 0.34f)), Color.Lerp(barCol, Color.white, 0.38f));
                RectFill(new Rect(inn.x, inn.yMax - 3f, fw, 3f), Color.Lerp(barCol, Color.black, 0.32f));
            }
        }

        public static void DrawIcon(string key, Rect r, Color? tint = null)
        {
            Ensure();
            Color old = GUI.color;
            Color t = tint ?? Color.white;
            if (key == "ic_heart_empty")
            {
                if (iconAtlas != null)
                {
                    GUI.color = new Color(0.22f, 0.16f, 0.24f, 0.85f * t.a);
                    DrawAtlasCell(r, 0, 2);
                    GUI.color = old;
                    return;
                }
            }
            if (iconAtlas != null && atlasCells.TryGetValue(key, out Vector2Int cell))
            {
                if (tint == null && key == "s_hp") t = Cfg.Hex("72f29c");
                else if (tint == null && key == "s_leech") t = Cfg.Hex("e478ff");
                else if (tint == null && key == "s_dmg") t = Cfg.Hex("ff9678");
                GUI.color = t;
                DrawAtlasCell(r, cell.x, cell.y);
                GUI.color = old;
                return;
            }
            Texture2D fb;
            if (fallbackIcons.TryGetValue(key, out fb) && fb != null)
            {
                GUI.color = t;
                GUI.DrawTexture(r, fb, ScaleMode.ScaleToFit, true);
                GUI.color = old;
            }
        }

        static void DrawAtlasCell(Rect r, int col, int rowTop)
        {
            const float inv = 0.25f;
            const float pad = 0.002f;
            float u = col * inv + pad;
            float v = (3 - rowTop) * inv + pad;
            GUI.DrawTextureWithTexCoords(r, iconAtlas, new Rect(u, v, inv - pad * 2f, inv - pad * 2f), true);
        }

        static void BuildFallbackIcons()
        {
            string[] heart = {
                "................", "..####....####..", ".#BBBB#..#BBBB#.", "#BBAAA####AAABB#",
                "#BAAAAAAAAAAAA#.", "#AAAAAAAAAAAAA#.", "#AAAAAAAAAAAAA#.", ".#AAAAAAAAAAA#..",
                "..#AAAAAAAAA#...", "...#AAAAAAA#....", "....#AAAAA#.....", ".....#AAA#......",
                "......#A#.......", ".......#........", "................", "................"
            };
            AddFb("ic_heart_empty", heart, Cfg.Hex("3a2b3c"), Cfg.Hex("523e54"), Cfg.Hex("3a2b3c"));
        }

        static void AddFb(string key, string[] rows, Color a, Color b, Color c)
        {
            int sz = rows.Length;
            var t = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    char ch = rows[sz - 1 - y][x];
                    t.SetPixel(x, y, ch == '#' ? DarkOuter : ch == 'A' ? a : ch == 'B' ? b : ch == 'C' ? c : Color.clear);
                }
            t.Apply();
            fallbackIcons[key] = t;
        }
    }
}
