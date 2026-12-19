using UnityEngine;

namespace Filiz
{
    /// <summary>TASK-03C: prosedürel 16x16 Point/Repeat piksel detay dokulari (notr ~0.84..1.00, vertex renkle tintlenir).</summary>
    public static class PixelTextures
    {
        public const int Size = 16;
        public static Texture2D Grass, Soil, Water, Wood, Foliage, Stone, Cloth, FarmerFace;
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
            FarmerFace = MakeFarmerFace();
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
            Color skin = Cfg.Hex("f5c59f"), shade = Cfg.Hex("e4ac84");
            Color eye = Cfg.Hex("1b1828"), shine = Color.white;
            Color cheek = Cfg.Hex("e98574"), hair = Cfg.Hex("693b24");
            var px = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    px[y * Size + x] = (x == 0 || x == 15 || y == 0) ? shade : skin;
            // hair bangs at top
            for (int y = 13; y < 16; y++)
                for (int x = 0; x < Size; x++) px[y * Size + x] = hair;
            px[12 * Size + 2] = hair; px[12 * Size + 3] = hair; px[12 * Size + 12] = hair; px[12 * Size + 13] = hair;
            // eyes (3x3 dark + white highlight)
            for (int dy = 6; dy <= 9; dy++)
            {
                for (int dx = 3; dx <= 5; dx++) px[dy * Size + dx] = eye;
                for (int dx = 10; dx <= 12; dx++) px[dy * Size + dx] = eye;
            }
            px[9 * Size + 4] = shine; px[9 * Size + 11] = shine;
            // rosy cheeks
            for (int dx = 2; dx <= 4; dx++) px[4 * Size + dx] = cheek;
            for (int dx = 11; dx <= 13; dx++) px[4 * Size + dx] = cheek;
            // gentle smile
            px[2 * Size + 7] = Cfg.Hex("9c5b43"); px[2 * Size + 8] = Cfg.Hex("9c5b43");
            t.SetPixels(px);
            t.Apply(false, false);
            return t;
        }

        static float H(int x, int y, int salt) { return Cfg.Hash01(x & 15, y & 15, salt); }

        static Texture2D Make(string name, float[,] lum)
        {
            var t = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float v = Mathf.Clamp(lum[x, y], 0.84f, 1f);
                    px[y * Size + x] = new Color(v, v, v, 1f);
                }
            t.SetPixels(px);
            t.Apply(false, false);
            return t;
        }

        static float[,] Fill(float baseV, float noise, int salt)
        {
            var a = new float[Size, Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    a[x, y] = baseV + (H(x, y, salt) - 0.5f) * noise;
            return a;
        }

        // soft pixel cim yapraklari + kucuk tutamlar
        static float[,] GrassLum()
        {
            var a = Fill(0.93f, 0.07f, 1);
            for (int i = 0; i < 22; i++)
            {
                int bx = (int)(H(i, 0, 2) * Size), by = (int)(H(i, 1, 3) * Size);
                float v = 0.97f + H(i, 2, 4) * 0.03f;
                a[bx, by] = Mathf.Max(a[bx, by], v);
                if (H(i, 3, 5) > 0.42f) a[bx, (by + 1) & 15] = Mathf.Lerp(a[bx, (by + 1) & 15], v, 0.7f);
                if (H(i, 4, 6) > 0.68f) a[(bx + 1) & 15, (by + 1) & 15] = Mathf.Max(a[(bx + 1) & 15, (by + 1) & 15], v * 0.96f);
                a[(bx + 1) & 15, by] = Mathf.Min(a[(bx + 1) & 15, by], 0.86f + H(i, 5, 7) * 0.03f);
            }
            return a;
        }

        // piksel toprak taneleri + cakil
        static float[,] SoilLum()
        {
            var a = Fill(0.91f, 0.08f, 11);
            for (int i = 0; i < 26; i++)
            {
                int x = (int)(H(i, 0, 12) * Size), y = (int)(H(i, 1, 13) * Size);
                if (H(i, 2, 14) > 0.66f)
                {
                    a[x, y] = 0.98f + H(i, 3, 15) * 0.02f;
                    a[(x + 1) & 15, y] = 0.95f;
                }
                else a[x, y] = 0.85f + H(i, 3, 15) * 0.03f;
            }
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    if ((x + y) % 5 == 0) a[x, y] = Mathf.Max(0.84f, a[x, y] - 0.02f);
            return a;
        }

        // keskin piksel su dalgasi parlamalari
        static float[,] WaterLum()
        {
            var a = new float[Size, Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float w = Mathf.Sin((x * 2f + y) * Mathf.PI * 2f / Size) * Mathf.Cos(y * Mathf.PI * 4f / Size);
                    a[x, y] = 0.91f + w * 0.045f + (H(x, y, 21) - 0.5f) * 0.025f;
                }
            for (int i = 0; i < 9; i++)
            {
                int y = (int)(H(i, 0, 22) * Size), x0 = (int)(H(i, 1, 23) * Size), len = 2 + (int)(H(i, 2, 24) * 3f);
                for (int k = 0; k < len; k++) a[(x0 + k) & 15, y] = 1f;
            }
            for (int i = 0; i < 5; i++)
            {
                int y = (int)(H(i, 3, 25) * Size), x0 = (int)(H(i, 4, 26) * Size);
                a[x0, y] = 0.85f; a[(x0 + 1) & 15, y] = 0.87f;
            }
            return a;
        }

        // dikey piksel kabuk / tahta damari
        static float[,] WoodLum()
        {
            var a = new float[Size, Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float col = 0.92f + (H(x, 0, 31) - 0.5f) * 0.06f;
                    float grain = Mathf.Sin((x * 1.5f + Mathf.Sin(y * Mathf.PI * 2f / Size) * 1.2f) * Mathf.PI * 2f / Size) * 0.03f;
                    float v = col + grain + (H(x, y, 32) - 0.5f) * 0.03f;
                    if (x == 0 || x == 8) v = 0.85f;
                    else if ((x == 1 || x == 9 || x == 7 || x == 15) && H(x, y, 33) > 0.55f) v = Mathf.Min(1f, v + 0.05f);
                    a[x, y] = v;
                }
            return a;
        }

        // kumelenmis piksel yaprak stipple
        static float[,] FoliageLum()
        {
            var a = Fill(0.90f, 0.09f, 41);
            for (int i = 0; i < 34; i++)
            {
                int cx = (int)(H(i, 0, 42) * Size), cy = (int)(H(i, 1, 43) * Size);
                float v = H(i, 2, 44) > 0.5f ? 0.97f + H(i, 3, 45) * 0.03f : 0.85f + H(i, 3, 45) * 0.03f;
                a[cx, cy] = v;
                a[(cx + 1) & 15, cy] = Mathf.Lerp(a[(cx + 1) & 15, cy], v, 0.8f);
                a[cx, (cy + 1) & 15] = Mathf.Lerp(a[cx, (cy + 1) & 15], v, 0.65f);
                if (H(i, 4, 46) > 0.5f) a[(cx + 1) & 15, (cy + 1) & 15] = Mathf.Lerp(a[(cx + 1) & 15, (cy + 1) & 15], v, 0.55f);
            }
            return a;
        }

        // keskin piksel tas bloklari + catlaklar
        static float[,] StoneLum()
        {
            var a = new float[Size, Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int row = y / 8;
                    int bx = (x + (row == 0 ? 0 : 4)) % 8;
                    bool mortar = (y % 8 == 0) || bx == 0;
                    if (mortar) { a[x, y] = 0.85f; continue; }
                    int blockX = (x + (row == 0 ? 0 : 4)) / 8;
                    float face = 0.91f + H(blockX, row, 51) * 0.08f;
                    float v = face + (H(x, y, 52) - 0.5f) * 0.04f;
                    if (y % 8 == 1 || bx == 1) v = Mathf.Min(1f, v + 0.05f);
                    if (H(x, y, 53) > 0.9f) v = 0.86f;
                    a[x, y] = v;
                }
            return a;
        }

        // ince piksel dokuma (tent & karakter)
        static float[,] ClothLum()
        {
            var a = new float[Size, Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float v = 0.935f;
                    if ((x + y) % 2 == 0) v += 0.025f; else v -= 0.015f;
                    if (x % 4 == 0 || y % 4 == 0) v -= 0.02f;
                    v += (H(x, y, 61) - 0.5f) * 0.02f;
                    a[x, y] = v;
                }
            return a;
        }
    }
}
