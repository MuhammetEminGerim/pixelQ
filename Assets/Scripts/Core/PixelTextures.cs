using UnityEngine;

namespace Filiz
{
    /// <summary>Crisp 32x32 Point-filtered pixel-art surface textures (wood planks, leaf clusters, roof shingles, stone, straw, face).</summary>
    public static class PixelTextures
    {
        public const int Size = 32;
        public static Texture2D Grass, Soil, Water, Wood, Foliage, Stone, Cloth, Shingle, Straw, FarmerFace;
        public static bool Built { get; private set; }

        public static void Ensure()
        {
            if (Built) return;
            Built = true;
            Grass = Make("PT_Grass", GrassLum());
            Soil = Make("PT_Soil", SoilLum());
            Water = Make("PT_Water", WaterLum());
            Wood = Make("PT_Wood", WoodLum());
            Foliage = Make("PT_Foliage", FoliageLum());
            Stone = Make("PT_Stone", StoneLum());
            Cloth = Make("PT_Cloth", ClothLum());
            Shingle = Make("PT_Shingle", ShingleLum());
            Straw = Make("PT_Straw", StrawLum());
            FarmerFace = MakeFarmerFace();
        }

        static float H(int x, int y, int salt) { return Cfg.Hash01(x & 31, y & 31, salt); }

        static Texture2D Make(string name, float[,] lum, TextureWrapMode wrap = TextureWrapMode.Repeat)
        {
            var t = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = wrap,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float v = Mathf.Clamp(lum[x, y], 0.64f, 1.04f);
                    px[y * Size + x] = new Color(v, v, v, 1f);
                }
            t.SetPixels(px);
            t.Apply(false, false);
            return t;
        }

        static float[,] GrassLum()
        {
            var a = new float[Size, Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    a[x, y] = 0.94f + (H(x, y, 1) - 0.5f) * 0.04f;
            for (int i = 0; i < 20; i++)
            {
                int bx = (int)(H(i, 0, 2) * Size), by = (int)(H(i, 1, 3) * Size);
                a[bx, by] = 0.86f;
                a[bx, (by + 1) & 31] = 1.02f;
                a[(bx + 1) & 31, (by + 1) & 31] = 1.00f;
            }
            return a;
        }

        static float[,] SoilLum()
        {
            var a = new float[Size, Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int band = y & 7;
                    float furrow = band == 0 ? 0.76f : band == 1 ? 0.84f : band == 4 ? 1.01f : 0.93f;
                    a[x, y] = furrow + (H(x, y, 11) - 0.5f) * 0.07f;
                }
            for (int i = 0; i < 18; i++)
            {
                int x = (int)(H(i, 0, 12) * Size), y = (int)(H(i, 1, 13) * Size);
                a[x, y] = 1.03f;
                a[(x + 1) & 31, y] = 0.78f;
            }
            return a;
        }

        static float[,] WaterLum()
        {
            var a = new float[Size, Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    a[x, y] = 0.92f + Mathf.Sin((x + y * 2) * Mathf.PI * 2f / Size) * 0.05f;
            for (int i = 0; i < 12; i++)
            {
                int y = (int)(H(i, 0, 22) * Size), x0 = (int)(H(i, 1, 23) * Size);
                for (int k = 0; k < 4; k++) a[(x0 + k) & 31, y] = 1.03f;
            }
            return a;
        }

        // Crisp pixel wood planks with seams, knots, and sunlit grain highlights
        static float[,] WoodLum()
        {
            var a = new float[Size, Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int plank = x / 8;
                    int px = x & 7;
                    bool seam = px == 0 || ((y + plank * 11) & 31) == 0;
                    if (seam) { a[x, y] = 0.70f; continue; }
                    float v = 0.91f + (H(plank, y / 16, 31) - 0.5f) * 0.06f;
                    if (px == 1) v = 1.02f; // top-left bevel highlight
                    else if (px == 7) v = 0.80f; // bevel shadow
                    else if (((x * 3 + y) % 9) == 0) v -= 0.05f;
                    a[x, y] = v;
                }
            // subtle nail pixels
            for (int p = 0; p < 4; p++)
            {
                int nx = p * 8 + 4, ny = (p * 11 + 3) & 31;
                a[nx, ny] = 0.72f;
                a[nx, (ny + 16) & 31] = 0.72f;
            }
            return a;
        }

        // Rich pixel-art leaf clusters (curved overlapping scalloped leaves)
        static float[,] FoliageLum()
        {
            var a = new float[Size, Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    a[x, y] = 0.88f + (H(x, y, 41) - 0.5f) * 0.05f;
            for (int cy = 0; cy < 4; cy++)
            {
                for (int cx = 0; cx < 4; cx++)
                {
                    int ox = cx * 8 + ((cy & 1) == 1 ? 4 : 0);
                    int oy = cy * 8;
                    for (int dy = -3; dy <= 3; dy++)
                        for (int dx = -3; dx <= 3; dx++)
                        {
                            int d2 = dx * dx + dy * dy;
                            if (d2 > 11) continue;
                            int px = (ox + dx) & 31, py = (oy + dy) & 31;
                            if (dy <= -2) a[px, py] = 0.74f;       // dark underside rim per cluster
                            else if (dy >= 2 || (dx == 0 && dy >= 0)) a[px, py] = 1.03f; // sunlit leaf top
                            else a[px, py] = 0.93f;
                        }
                }
            }
            return a;
        }

        // Chiseled cobblestone + mortar seams
        static float[,] StoneLum()
        {
            var a = new float[Size, Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int row = y / 8;
                    int bx = (x + (row & 1) * 5) % 10;
                    bool mortar = (y & 7) == 0 || bx == 0;
                    if (mortar) { a[x, y] = 0.72f; continue; }
                    int id = (x + (row & 1) * 5) / 10;
                    float v = 0.90f + H(id, row, 51) * 0.09f;
                    if ((y & 7) == 6 || bx == 1) v = 1.02f;
                    else if ((y & 7) == 1 || bx == 9) v = 0.80f;
                    a[x, y] = v;
                }
            return a;
        }

        static float[,] ClothLum()
        {
            var a = new float[Size, Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float v = 0.94f + (((x + y) & 1) == 0 ? 0.025f : -0.02f);
                    if ((x & 3) == 0 && (y & 3) == 0) v -= 0.04f;
                    a[x, y] = v;
                }
            return a;
        }

        // Crisp scalloped roof shingles
        static float[,] ShingleLum()
        {
            var a = new float[Size, Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int row = y / 8;
                    int sy = y & 7;
                    int sx = (x + (row & 1) * 4) & 7;
                    if (sy == 0 || sx == 0) { a[x, y] = 0.68f; continue; }
                    float tileVar = (H((x + (row & 1) * 4) / 8, row, 77) - 0.5f) * 0.09f;
                    float shade = sy >= 5 ? 1.02f : sy <= 1 ? 0.78f : 0.91f;
                    a[x, y] = shade + tileVar;
                }
            return a;
        }

        // Woven golden straw weave for farmer hat
        static float[,] StrawLum()
        {
            var a = new float[Size, Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    bool rib = ((x + y * 2) & 3) == 0;
                    float v = rib ? 0.80f : ((x & 1) == 0 ? 1.02f : 0.93f);
                    a[x, y] = v + (H(x, y, 88) - 0.5f) * 0.05f;
                }
            return a;
        }

        static Texture2D MakeFarmerFace()
        {
            var t = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "PT_FarmerFace",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            Color skin = Cfg.Hex("f7ca9f"), shade = Cfg.Hex("e4ac80"), rim = Cfg.Hex("c88d62");
            Color eye = Cfg.Hex("1b1828"), iris = Cfg.Hex("42334c"), shine = Color.white;
            Color cheek = Cfg.Hex("ef8b79"), hair = Cfg.Hex("693b24"), hairHi = Cfg.Hex("874f32");
            var px = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    px[y * Size + x] = (x <= 1 || x >= Size - 2 || y <= 1) ? shade : skin;
            for (int x = 3; x < Size - 3; x++) px[1 * Size + x] = rim;
            // layered hair bangs at top
            for (int y = 24; y < Size; y++)
                for (int x = 0; x < Size; x++) px[y * Size + x] = y >= 29 ? hairHi : hair;
            for (int x = 1; x <= 6; x++) { px[23 * Size + x] = hair; px[22 * Size + x] = x <= 4 ? hair : skin; }
            for (int x = 25; x <= 30; x++) { px[23 * Size + x] = hair; px[22 * Size + x] = x >= 27 ? hair : skin; }
            px[23 * Size + 14] = hair; px[23 * Size + 15] = hair; px[22 * Size + 15] = hair;
            // brows
            for (int dx = 6; dx <= 10; dx++) px[20 * Size + dx] = hair;
            for (int dx = 21; dx <= 25; dx++) px[20 * Size + dx] = hair;
            // expressive eyes (5x6 with highlight + iris)
            for (int dy = 12; dy <= 17; dy++)
            {
                for (int dx = 6; dx <= 10; dx++) px[dy * Size + dx] = dy <= 13 ? iris : eye;
                for (int dx = 21; dx <= 25; dx++) px[dy * Size + dx] = dy <= 13 ? iris : eye;
            }
            px[16 * Size + 7] = shine; px[16 * Size + 8] = shine; px[15 * Size + 7] = shine;
            px[16 * Size + 22] = shine; px[16 * Size + 23] = shine; px[15 * Size + 22] = shine;
            px[13 * Size + 9] = shine; px[13 * Size + 24] = shine;
            // rosy cheeks
            for (int dy = 9; dy <= 10; dy++)
            {
                for (int dx = 4; dx <= 7; dx++) px[dy * Size + dx] = cheek;
                for (int dx = 24; dx <= 27; dx++) px[dy * Size + dx] = cheek;
            }
            // warm tiny nose + smile
            px[10 * Size + 15] = shade; px[10 * Size + 16] = shade;
            for (int dx = 13; dx <= 18; dx++) px[6 * Size + dx] = Cfg.Hex("9c5b43");
            px[7 * Size + 12] = Cfg.Hex("9c5b43"); px[7 * Size + 19] = Cfg.Hex("9c5b43");
            t.SetPixels(px);
            t.Apply(false, false);
            return t;
        }
    }
}
