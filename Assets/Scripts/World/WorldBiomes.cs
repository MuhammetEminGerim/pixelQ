using UnityEngine;

namespace Filiz
{
    public enum Biome : byte { Meadow, Camp, Pond, PineGrove, Highland, Wildflower }

    /// <summary>Deterministic 96x96 multi-biome valley generation, biome queries and ground palette.</summary>
    public static class WorldBiomes
    {
        public const int PondDX = 17, PondDZ = -12;
        public const int GroveDX = -24, GroveDZ = 20;
        public const int HighlandDX = 18, HighlandDZ = 17;
        public const int FlowerDX = -20, FlowerDZ = -17;
        public const int MonolithCount = 6;
        const float PondBaseR = 6.2f, PondNoiseR = 1.8f;
        const float CircleRadius = 5.2f;

        public static readonly Vector2Int[] MonolithCells = BuildMonolithCells();
        public static Vector2Int PondCenterCell { get { return new Vector2Int(Cfg.CampCell.x + PondDX, Cfg.CampCell.y + PondDZ); } }
        public static Vector2Int CircleCenterCell { get { return new Vector2Int(Cfg.CampCell.x + HighlandDX, Cfg.CampCell.y + HighlandDZ); } }

        static readonly Color PathDark = Cfg.Hex("6b5138"), PathLight = Cfg.Hex("8a6b44");
        static readonly Color WaterDark = Cfg.Hex("2a6791"), WaterLight = Cfg.Hex("4f9cc6");
        static readonly Color PineDark = Cfg.Hex("234b32"), PineLight = Cfg.Hex("3f7546"), PinePatch = Cfg.Hex("2e6039");
        static readonly Color RockDark = Cfg.Hex("555e4c"), RockLight = Cfg.Hex("7a8166"), RockPatch = Cfg.Hex("68705b");
        static readonly Color FlowerDark = Cfg.Hex("5b9a48"), FlowerLight = Cfg.Hex("84bd5d"), FlowerPatch = Cfg.Hex("a8c95a");
        static readonly Color SandDark = Cfg.Hex("a99a70"), SandLight = Cfg.Hex("cdbb88");

        static Vector2Int[] BuildMonolithCells()
        {
            var a = new Vector2Int[MonolithCount];
            int cx = Cfg.CampCell.x + HighlandDX, cz = Cfg.CampCell.y + HighlandDZ;
            for (int k = 0; k < MonolithCount; k++)
            {
                float ang = (30f + k * 60f) * Mathf.Deg2Rad;
                a[k] = new Vector2Int(cx + Mathf.RoundToInt(Mathf.Cos(ang) * CircleRadius), cz + Mathf.RoundToInt(Mathf.Sin(ang) * CircleRadius));
            }
            return a;
        }

        public static Vector3 MonolithWorldPos(int k) { Vector2Int c = MonolithCells[k]; return Cfg.CellCenter(c.x, c.y); }

        public static bool IsMonolithCell(int ix, int iz)
        {
            for (int k = 0; k < MonolithCount; k++) if (MonolithCells[k].x == ix && MonolithCells[k].y == iz) return true;
            return false;
        }

        public static float PondRadius(int ix, int iz)
        {
            int dx = ix - (Cfg.CampCell.x + PondDX), dz = iz - (Cfg.CampCell.y + PondDZ);
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            float n = Mathf.PerlinNoise(ix * 0.21f + 17.3f, iz * 0.21f + 4.2f);
            return PondBaseR + n * PondNoiseR + (d < 0.01f ? 0.4f : 0f);
        }

        public static Biome BiomeAt(int ix, int iz)
        {
            int dx = ix - Cfg.CampCell.x, dz = iz - Cfg.CampCell.y;
            if (dx * dx + dz * dz < 11.5f * 11.5f) return Biome.Camp;
            float best = 1f; Biome b = Biome.Meadow;
            CheckBiome(dx, dz, PondDX, PondDZ, 10.5f, Biome.Pond, ref best, ref b);
            CheckBiome(dx, dz, GroveDX, GroveDZ, 20f, Biome.PineGrove, ref best, ref b);
            CheckBiome(dx, dz, HighlandDX, HighlandDZ, 16f, Biome.Highland, ref best, ref b);
            CheckBiome(dx, dz, FlowerDX, FlowerDZ, 19.5f, Biome.Wildflower, ref best, ref b);
            return b;
        }

        static void CheckBiome(int dx, int dz, int cx, int cz, float r, Biome biome, ref float best, ref Biome cur)
        {
            float ddx = dx - cx, ddz = dz - cz;
            float s = Mathf.Sqrt(ddx * ddx + ddz * ddz) / r;
            if (s < best) { best = s; cur = biome; }
        }

        public static bool IsShore(int ix, int iz)
        {
            int dx = ix - (Cfg.CampCell.x + PondDX), dz = iz - (Cfg.CampCell.y + PondDZ);
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            float r = PondRadius(ix, iz);
            return d >= r && d < r + 1.9f;
        }

        static void StampPath(WorldGrid g, float ex, float ez, float bend, int salt)
        {
            Vector2 p0 = new Vector2(Cfg.CampCell.x, Cfg.CampCell.y), p2 = new Vector2(Cfg.CampCell.x + ex, Cfg.CampCell.y + ez);
            Vector2 mid = (p0 + p2) * 0.5f;
            Vector2 dir = (p2 - p0).normalized;
            Vector2 ctrl = mid + new Vector2(-dir.y, dir.x) * bend;
            for (int s = 0; s <= 90; s++)
            {
                float t = s / 90f, u = 1f - t;
                Vector2 p = u * u * p0 + 2f * u * t * ctrl + t * t * p2;
                int ix = Mathf.RoundToInt(p.x), iz = Mathf.RoundToInt(p.y);
                if (!g.InPlay(ix, iz)) continue;
                int i = g.Idx(ix, iz);
                if (g.terrain[i] == Terrain.Water) continue;
                g.terrain[i] = Terrain.Path;
            }
        }

        public static void Generate(WorldGrid g, int seed)
        {
            int n = Cfg.N * Cfg.N;
            for (int i = 0; i < n; i++)
            {
                g.terrain[i] = Terrain.Grass; g.watered[i] = false; g.crop[i] = 0;
                g.obj[i] = ObjType.None; g.hp[i] = 0; g.regrowDay[i] = 0;
            }
            for (int iz = 0; iz < Cfg.N; iz++)
                for (int ix = 0; ix < Cfg.N; ix++)
                {
                    if (!g.InPlay(ix, iz)) continue;
                    int dx = ix - (Cfg.CampCell.x + PondDX), dz = iz - (Cfg.CampCell.y + PondDZ);
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d < PondRadius(ix, iz)) g.terrain[g.Idx(ix, iz)] = Terrain.Water;
                }
            StampPath(g, 10f, -7f, 2.4f, seed + 11);
            StampPath(g, -14f, 12f, -2.2f, seed + 23);
            StampPath(g, 13f, 12f, 2.0f, seed + 37);
            StampPath(g, -14f, -11f, -2.4f, seed + 53);
            PlaceObjects(g, seed);
            g.changes++;
        }

        static void PlaceObjects(WorldGrid g, int seed)
        {
            for (int iz = Cfg.Border; iz < Cfg.N - Cfg.Border; iz++)
                for (int ix = Cfg.Border; ix < Cfg.N - Cfg.Border; ix++)
                {
                    if (IsMonolithCell(ix, iz)) continue;
                    int i = g.Idx(ix, iz);
                    if (g.terrain[i] != Terrain.Grass) continue;
                    float dx = ix - Cfg.CampCell.x, dz = iz - Cfg.CampCell.y;
                    float dc = Mathf.Sqrt(dx * dx + dz * dz);
                    if (dc < 4.8f) continue;
                    float r = Cfg.Hash01(ix, iz, seed);
                    if (dc < 6.8f)
                    {
                        if (r < 0.022f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; }
                        else if (r < 0.036f) g.obj[i] = ObjType.Bush;
                        else if (r < 0.046f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; }
                        continue;
                    }
                    Biome b = BiomeAt(ix, iz);
                    if (b == Biome.Pond)
                    {
                        if (IsShore(ix, iz)) { if (r < 0.018f) g.obj[i] = ObjType.Bush; continue; }
                        if (r < 0.025f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; }
                        else if (r < 0.045f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; }
                        else if (r < 0.075f) g.obj[i] = ObjType.Bush;
                        continue;
                    }
                    if (b == Biome.Highland)
                    {
                        float hx = dx - HighlandDX, hz = dz - HighlandDZ;
                        if (hx * hx + hz * hz < 6.4f * 6.4f) continue;
                        if (r < 0.018f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; }
                        else if (r < 0.105f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; }
                        else if (r < 0.13f) g.obj[i] = ObjType.Bush;
                        continue;
                    }
                    if (b == Biome.PineGrove)
                    {
                        if (r < 0.105f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; }
                        else if (r < 0.16f) g.obj[i] = ObjType.Bush;
                        else if (r < 0.18f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; }
                        continue;
                    }
                    if (b == Biome.Wildflower)
                    {
                        if (r < 0.011f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; }
                        else if (r < 0.021f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; }
                        else if (r < 0.06f) g.obj[i] = ObjType.Bush;
                        continue;
                    }
                    if (r < 0.032f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; }
                    else if (r < 0.052f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; }
                    else if (r < 0.08f) g.obj[i] = ObjType.Bush;
                }
        }

        public static Color BiomeColor(int ix, int iz, Terrain t)
        {
            Vector3 c = Cfg.CellCenter(ix, iz);
            float n = Mathf.PerlinNoise(c.x * 0.16f + 40.3f, c.z * 0.16f + 12.7f);
            float n2 = Mathf.PerlinNoise(c.x * 0.55f + 7.1f, c.z * 0.55f + 3.4f);
            float n3 = Cfg.Hash01(ix, iz, 11);
            float tt = Mathf.Clamp01(n * 0.72f + n2 * 0.38f - 0.05f + (n3 - 0.5f) * 0.07f);
            if (t == Terrain.Path)
            {
                Color p = Color.Lerp(PathDark, PathLight, Mathf.Clamp01(n2 * 0.7f + n3 * 0.3f));
                if ((ix + iz) % 5 == 0 && n3 > 0.45f) p = Color.Lerp(p, Cfg.Hex("9a7a50"), 0.35f);
                return p;
            }
            if (t == Terrain.Water)
            {
                float wn = Mathf.PerlinNoise(c.x * 0.42f + 9.2f, c.z * 0.42f + 2.8f);
                return Color.Lerp(WaterDark, WaterLight, Mathf.Clamp01(wn * 0.8f + n2 * 0.25f));
            }
            Biome b = BiomeAt(ix, iz);
            Color col;
            if (b == Biome.PineGrove)
            {
                col = Color.Lerp(PineDark, PineLight, tt);
                if (n2 > 0.58f) col = Color.Lerp(col, PinePatch, Mathf.Clamp01((n2 - 0.58f) * 2.2f) * 0.6f);
            }
            else if (b == Biome.Highland)
            {
                col = Color.Lerp(RockDark, RockLight, tt);
                if (n2 > 0.55f) col = Color.Lerp(col, RockPatch, Mathf.Clamp01((n2 - 0.55f) * 2f) * 0.55f);
            }
            else if (b == Biome.Wildflower)
            {
                col = Color.Lerp(FlowerDark, FlowerLight, tt);
                if (n2 > 0.5f) col = Color.Lerp(col, FlowerPatch, Mathf.Clamp01((n2 - 0.5f) * 2.3f) * 0.55f);
            }
            else
            {
                col = Color.Lerp(Cfg.GrassDark, Cfg.GrassLight, tt);
                float patch = Mathf.PerlinNoise(c.x * 0.31f + 91.2f, c.z * 0.31f + 57.6f);
                if (patch > 0.6f) col = Color.Lerp(col, Cfg.Hex("5fa24c"), Mathf.Clamp01((patch - 0.6f) * 2.4f) * 0.5f);
            }
            if (b == Biome.Pond && IsShore(ix, iz))
            {
                float d = Mathf.Sqrt((ix - (Cfg.CampCell.x + PondDX)) * (ix - (Cfg.CampCell.x + PondDX)) + (iz - (Cfg.CampCell.y + PondDZ)) * (iz - (Cfg.CampCell.y + PondDZ)));
                float k = Mathf.Clamp01(1.35f - (d - PondRadius(ix, iz)) * 1.1f);
                col = Color.Lerp(col, Color.Lerp(SandDark, SandLight, n2), k);
            }
            return col;
        }
    }
}
