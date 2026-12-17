using UnityEngine;

namespace Filiz
{
    public enum Biome : byte { Meadow, Camp, Pond, PineGrove, Highland, Wildflower }

    /// <summary>TASK-03D: Deterministic 256x256 multi-tier valley (sunken lake, highland summit, ridges, ramps).</summary>
    public static class WorldBiomes
    {
        public const int PondDX = 52, PondDZ = -52;
        public const int GroveDX = -52, GroveDZ = 52;
        public const int HighlandDX = 48, HighlandDZ = 48;
        public const int FlowerDX = -52, FlowerDZ = -50;
        public const int MonolithCount = 6;
        const float PondBaseR = 17f, PondNoiseR = 4.5f, CircleRadius = 5.2f;
        // ek goller: dx, dz, yaricap (kamptan goreli)
        static readonly int[] Ponds = { -34, -66, 6, 76, 4, 7, -6, 82, 7, -86, 20, 8, 16, -86, 7 };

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

        static bool InExtraWater(int ix, int iz)
        {
            for (int k = 0; k < Ponds.Length; k += 3)
            {
                int px = Cfg.CampCell.x + Ponds[k], pz = Cfg.CampCell.y + Ponds[k + 1];
                float dx = ix - px, dz = iz - pz, r = Ponds[k + 2];
                float n = (Mathf.PerlinNoise(ix * 0.27f + k * 7.3f, iz * 0.27f + k * 3.1f) - 0.5f) * 2.2f;
                if (dx * dx + dz * dz < (r + n) * (r + n)) return true;
            }
            return false;
        }

        public static Biome BiomeAt(int ix, int iz)
        {
            int dx = ix - Cfg.CampCell.x, dz = iz - Cfg.CampCell.y;
            if (dx * dx + dz * dz < 14f * 14f) return Biome.Camp;
            float best = 1f; Biome b = Biome.Meadow;
            float mdx = ix - (Cfg.CampCell.x + PondDX), mdz = iz - (Cfg.CampCell.y + PondDZ);
            float md = Mathf.Sqrt(mdx * mdx + mdz * mdz) / (PondBaseR + PondNoiseR + 8f);
            if (md < best) { best = md; b = Biome.Pond; }
            for (int k = 0; k < Ponds.Length; k += 3)
            {
                float ex = ix - (Cfg.CampCell.x + Ponds[k]), ez = iz - (Cfg.CampCell.y + Ponds[k + 1]);
                float ed = Mathf.Sqrt(ex * ex + ez * ez) / (Ponds[k + 2] + 6f);
                if (ed < best) { best = ed; b = Biome.Pond; }
            }
            CheckBiome(dx, dz, HighlandDX, HighlandDZ, 30f, Biome.Highland, ref best, ref b);
            CheckBiome(dx, dz, GroveDX, GroveDZ, 34f, Biome.PineGrove, ref best, ref b);
            CheckBiome(dx, dz, GroveDX - 12, GroveDZ - 16, 24f, Biome.PineGrove, ref best, ref b);
            CheckBiome(dx, dz, FlowerDX, FlowerDZ, 32f, Biome.Wildflower, ref best, ref b);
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
            float d = Mathf.Sqrt(dx * dx + dz * dz), r = PondRadius(ix, iz);
            if (d >= r && d < r + 2.1f) return true;
            for (int k = 0; k < Ponds.Length; k += 3)
            {
                float ex = ix - (Cfg.CampCell.x + Ponds[k]), ez = iz - (Cfg.CampCell.y + Ponds[k + 1]);
                float ed = Mathf.Sqrt(ex * ex + ez * ez), er = Ponds[k + 2];
                if (ed >= er && ed < er + 1.9f) return true;
            }
            return false;
        }

        static void StampPath(WorldGrid g, float ex, float ez, float bend)
        {
            Vector2 p0 = new Vector2(Cfg.CampCell.x, Cfg.CampCell.y), p2 = new Vector2(Cfg.CampCell.x + ex, Cfg.CampCell.y + ez);
            Vector2 mid = (p0 + p2) * 0.5f, dir = (p2 - p0).normalized;
            Vector2 ctrl = mid + new Vector2(-dir.y, dir.x) * bend;
            for (int s = 0; s <= 170; s++)
            {
                float t = s / 170f, u = 1f - t;
                Vector2 p = u * u * p0 + 2f * u * t * ctrl + t * t * p2;
                int ix = Mathf.RoundToInt(p.x), iz = Mathf.RoundToInt(p.y);
                if (!g.InPlay(ix, iz)) continue;
                int i = g.Idx(ix, iz);
                if (g.terrain[i] == Terrain.Water) continue;
                g.terrain[i] = Terrain.Path;
                g.obj[i] = ObjType.None; g.hp[i] = 0;
            }
        }

        static void Hill(WorldGrid g, int cx, int cz, float r, byte h, int salt)
        {
            int x0 = Mathf.Max(Cfg.Border, Mathf.FloorToInt(cx - r - 3f)), x1 = Mathf.Min(Cfg.N - Cfg.Border - 1, Mathf.CeilToInt(cx + r + 3f));
            int z0 = Mathf.Max(Cfg.Border, Mathf.FloorToInt(cz - r - 3f)), z1 = Mathf.Min(Cfg.N - Cfg.Border - 1, Mathf.CeilToInt(cz + r + 3f));
            for (int iz = z0; iz <= z1; iz++)
                for (int ix = x0; ix <= x1; ix++)
                {
                    int i = g.Idx(ix, iz);
                    if (g.terrain[i] == Terrain.Water) continue;
                    float dx = ix - cx, dz = iz - cz, d = Mathf.Sqrt(dx * dx + dz * dz);
                    float n = (Mathf.PerlinNoise(ix * 0.17f + salt * 11.3f, iz * 0.17f + salt * 7.1f) - 0.5f) * 4f;
                    if (d < r + n && h > g.height[i]) g.height[i] = h;
                }
        }

        static void CarveRamp(WorldGrid g, int cx, int cz, int lowH, int highH, int dir, int halfW)
        {
            bool alongX = dir == 1 || dir == 2;
            int step = (dir == 1 || dir == 3) ? 1 : -1;
            for (int lane = -halfW; lane <= halfW; lane++)
            {
                int x = alongX ? (dir == 1 ? cx - 34 : cx + 34) : cx + lane;
                int z = alongX ? cz + lane : (dir == 3 ? cz - 34 : cz + 34);
                for (int k = 0; k < 68; k++)
                {
                    int nx = x + (alongX ? step : 0), nz = z + (alongX ? 0 : step);
                    if (g.InPlay(x, z) && g.InPlay(nx, nz))
                    {
                        int i = g.Idx(x, z), ni = g.Idx(nx, nz);
                        if (g.height[i] == lowH && g.height[ni] == highH)
                        {
                            g.rampDir[i] = (byte)dir; g.terrain[i] = Terrain.Path; g.obj[i] = ObjType.None; g.obj[ni] = ObjType.None;
                            break;
                        }
                    }
                    x = nx; z = nz;
                }
            }
        }

        public static void Generate(WorldGrid g, int seed)
        {
            int n = Cfg.N * Cfg.N;
            for (int i = 0; i < n; i++)
            {
                g.terrain[i] = Terrain.Grass; g.watered[i] = false; g.crop[i] = 0;
                g.obj[i] = ObjType.None; g.hp[i] = 0; g.regrowDay[i] = 0; g.height[i] = 1; g.rampDir[i] = 0;
            }
            // ---- su: SE buyuk gol + ikincil goller (h=0 cokuntu)
            for (int iz = 0; iz < Cfg.N; iz++)
                for (int ix = 0; ix < Cfg.N; ix++)
                {
                    if (!g.InPlay(ix, iz)) continue;
                    int i = g.Idx(ix, iz);
                    float dx = ix - (Cfg.CampCell.x + PondDX), dz = iz - (Cfg.CampCell.y + PondDZ);
                    if (Mathf.Sqrt(dx * dx + dz * dz) < PondRadius(ix, iz) || InExtraWater(ix, iz))
                    { g.terrain[i] = Terrain.Water; g.height[i] = 0; }
                }
            // ---- yukseklik katmanlari
            int hx = Cfg.CampCell.x + HighlandDX, hz = Cfg.CampCell.y + HighlandDZ;
            Hill(g, hx, hz, 22f, 2, 3); Hill(g, hx, hz, 10.5f, 3, 5);
            int gx = Cfg.CampCell.x + GroveDX, gz = Cfg.CampCell.y + GroveDZ;
            Hill(g, gx, gz, 14f, 2, 7); Hill(g, gx - 12, gz - 16, 11f, 2, 9);
            int fx = Cfg.CampCell.x + FlowerDX, fz = Cfg.CampCell.y + FlowerDZ;
            Hill(g, fx - 8, fz - 6, 11f, 2, 13);
            Hill(g, Cfg.CampCell.x + 20, Cfg.CampCell.y + 88, 9f, 2, 17);
            Hill(g, Cfg.CampCell.x + 92, Cfg.CampCell.y - 15, 9f, 2, 19);
            Hill(g, Cfg.CampCell.x - 76, Cfg.CampCell.y - 94, 10f, 2, 23);
            // ---- genis tirmanma rampalari (3-4 karo)
            CarveRamp(g, hx, hz, 1, 2, 1, 1); CarveRamp(g, hx, hz, 1, 2, 3, 1);
            CarveRamp(g, hx, hz, 2, 3, 1, 1); CarveRamp(g, hx, hz, 2, 3, 3, 1);
            CarveRamp(g, gx, gz, 1, 2, 2, 1); CarveRamp(g, gx, gz, 1, 2, 3, 1);
            CarveRamp(g, gx - 12, gz - 16, 1, 2, 2, 1); CarveRamp(g, gx - 12, gz - 16, 1, 2, 3, 1);
            CarveRamp(g, fx - 8, fz - 6, 1, 2, 2, 1); CarveRamp(g, fx - 8, fz - 6, 1, 2, 4, 1);
            CarveRamp(g, Cfg.CampCell.x + 20, Cfg.CampCell.y + 88, 1, 2, 3, 1); CarveRamp(g, Cfg.CampCell.x + 92, Cfg.CampCell.y - 15, 1, 2, 1, 1);
            CarveRamp(g, Cfg.CampCell.x - 76, Cfg.CampCell.y - 94, 1, 2, 2, 1);
            // ---- 4 dolasan toprak yol
            StampPath(g, 24f, 24f, 6f);
            StampPath(g, 38f, -38f, -6f);
            StampPath(g, -36f, 34f, 7f);
            StampPath(g, -34f, -34f, -6f);
            PlaceObjects(g, seed);
            g.changes++;
        }

        static bool NearRamp(WorldGrid g, int ix, int iz)
        {
            int i = g.Idx(ix, iz);
            if (g.rampDir[i] != 0) return true;
            return (ix > 0 && g.rampDir[i - 1] != 0) || (ix < Cfg.N - 1 && g.rampDir[i + 1] != 0)
                || (iz > 0 && g.rampDir[i - Cfg.N] != 0) || (iz < Cfg.N - 1 && g.rampDir[i + Cfg.N] != 0);
        }
        static void PlaceObjects(WorldGrid g, int seed)
        {
            int hx = Cfg.CampCell.x + HighlandDX, hz = Cfg.CampCell.y + HighlandDZ;
            for (int iz = Cfg.Border; iz < Cfg.N - Cfg.Border; iz++)
                for (int ix = Cfg.Border; ix < Cfg.N - Cfg.Border; ix++)
                {
                    if (IsMonolithCell(ix, iz)) continue;
                    int i = g.Idx(ix, iz);
                    if (g.terrain[i] != Terrain.Grass || NearRamp(g, ix, iz)) continue;
                    float dx = ix - Cfg.CampCell.x, dz = iz - Cfg.CampCell.y;
                    float dc = Mathf.Sqrt(dx * dx + dz * dz);
                    if (dc < 10.5f) continue;
                    float hx2 = ix - hx, hz2 = iz - hz;
                    if (hx2 * hx2 + hz2 * hz2 < 8.2f * 8.2f) continue;
                    float r = Cfg.Hash01(ix, iz, seed);
                    int h = g.height[i];
                    Biome b = BiomeAt(ix, iz);
                    if (h >= 3) { if (r < 0.035f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; } continue; }
                    if (h == 2 && b != Biome.PineGrove)
                    {
                        if (r < 0.025f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; } else if (r < 0.085f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; } else if (r < 0.11f) g.obj[i] = ObjType.Bush;
                        continue;
                    }
                    if (dc < 14.5f)
                    {
                        if (r < 0.02f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; } else if (r < 0.034f) g.obj[i] = ObjType.Bush; else if (r < 0.044f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; }
                        continue;
                    }
                    if (b == Biome.Pond)
                    {
                        if (IsShore(ix, iz)) { if (r < 0.018f) g.obj[i] = ObjType.Bush; continue; }
                        if (r < 0.022f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; } else if (r < 0.042f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; } else if (r < 0.07f) g.obj[i] = ObjType.Bush;
                        continue;
                    }
                    if (b == Biome.Highland)
                    {
                        if (r < 0.028f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; } else if (r < 0.105f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; } else if (r < 0.14f) g.obj[i] = ObjType.Bush;
                        continue;
                    }
                    if (b == Biome.PineGrove)
                    {
                        if (r < 0.13f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; } else if (r < 0.19f) g.obj[i] = ObjType.Bush; else if (r < 0.215f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; }
                        continue;
                    }
                    if (b == Biome.Wildflower)
                    {
                        if (r < 0.012f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; } else if (r < 0.022f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; } else if (r < 0.055f) g.obj[i] = ObjType.Bush;
                        continue;
                    }
                    float grove = Mathf.PerlinNoise(ix * 0.085f + 13.7f, iz * 0.085f + 91.3f);
                    if (grove > 0.64f)
                    {
                        if (r < 0.11f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; } else if (r < 0.15f) g.obj[i] = ObjType.Bush; else if (r < 0.17f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; }
                        continue;
                    }
                    if (r < 0.026f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; } else if (r < 0.046f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; } else if (r < 0.074f) g.obj[i] = ObjType.Bush;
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
                if ((ix + iz) % 5 == 0 && n3 > 45f / 100f) p = Color.Lerp(p, Cfg.Hex("9a7a50"), 0.35f);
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
                float k = Mathf.Clamp01(0.72f + n2 * 0.5f);
                col = Color.Lerp(col, Color.Lerp(SandDark, SandLight, n2), k);
            }
            return col;
        }
    }
}
