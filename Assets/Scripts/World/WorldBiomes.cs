using UnityEngine;

namespace Filiz
{
    public enum Biome : byte { Meadow, Camp, Pond, PineGrove, Highland, Wildflower }

    /// <summary>TASK-04A: Deterministic open 256x256 multi-biome valley (flat, freely walkable).</summary>
    public static class WorldBiomes
    {
        public const int PondDX = 52, PondDZ = -52;
        public const int GroveDX = -52, GroveDZ = 52;
        public const int HighlandDX = 48, HighlandDZ = 48;
        public const int FlowerDX = -52, FlowerDZ = -50;
        public const int MonolithCount = 6;
        const float PondBaseR = 17.5f, PondNoiseR = 4.5f, CircleRadius = 5.2f;
        // ek goller: dx, dz, yaricap (kamptan goreli — ilki kampin dogu kenarinda sazlikli yakin golet)
        static readonly int[] Ponds = { 12, -2, 4, -34, -66, 6, 76, 4, 7, -6, 82, 7, -86, 20, 8, 16, -86, 7 };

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
            float n = Mathf.PerlinNoise(ix * 0.13f + 17.3f, iz * 0.13f + 4.2f);
            return PondBaseR + n * PondNoiseR + (d < 0.01f ? 0.4f : 0f);
        }

        static bool InExtraWater(int ix, int iz)
        {
            for (int k = 0; k < Ponds.Length; k += 3)
            {
                int px = Cfg.CampCell.x + Ponds[k], pz = Cfg.CampCell.y + Ponds[k + 1];
                float dx = ix - px, dz = iz - pz, r = Ponds[k + 2];
                float n = (Mathf.PerlinNoise(ix * 0.16f + k * 7.3f, iz * 0.16f + k * 3.1f) - 0.5f) * 1.6f;
                if (dx * dx + dz * dz < (r + n) * (r + n)) return true;
            }
            return false;
        }

        static void SmoothWater(WorldGrid g)
        {
            var copy = new Terrain[Cfg.N * Cfg.N];
            for (int pass = 0; pass < 4; pass++)
            {
                System.Array.Copy(g.terrain, copy, copy.Length);
                for (int iz = Cfg.Border + 1; iz < Cfg.N - Cfg.Border - 1; iz++)
                    for (int ix = Cfg.Border + 1; ix < Cfg.N - Cfg.Border - 1; ix++)
                    {
                        float dx = ix - Cfg.CampCell.x, dz = iz - Cfg.CampCell.y;
                        if (Mathf.Abs(dx) <= 5f && dz >= -5f && dz <= 4f) continue;
                        int gi = g.Idx(ix, iz);
                        bool isW = copy[gi] == Terrain.Water;
                        int nW = 0;
                        for (int oz = -1; oz <= 1; oz++)
                            for (int ox = -1; ox <= 1; ox++)
                                if ((ox != 0 || oz != 0) && copy[g.Idx(ix + ox, iz + oz)] == Terrain.Water) nW++;
                        int nCard = (copy[g.Idx(ix + 1, iz)] == Terrain.Water ? 1 : 0)
                            + (copy[g.Idx(ix - 1, iz)] == Terrain.Water ? 1 : 0)
                            + (copy[g.Idx(ix, iz + 1)] == Terrain.Water ? 1 : 0)
                            + (copy[g.Idx(ix, iz - 1)] == Terrain.Water ? 1 : 0);
                        bool ns = copy[g.Idx(ix, iz + 1)] == Terrain.Water && copy[g.Idx(ix, iz - 1)] == Terrain.Water;
                        bool ew = copy[g.Idx(ix + 1, iz)] == Terrain.Water && copy[g.Idx(ix - 1, iz)] == Terrain.Water;
                        if (!isW && (nCard >= 3 || nW >= 5 || (ns && ew))) g.terrain[gi] = Terrain.Water;
                        else if (isW && nCard <= 1 && nW <= 3) g.terrain[gi] = Terrain.Grass;
                    }
            }
            Vector2Int pc = PondCenterCell;
            g.terrain[g.Idx(pc.x, pc.y)] = Terrain.Water;
        }

        static bool HasWaterNear(WorldGrid g, int ix, int iz, int r)
        {
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int nx = ix + dx, nz = iz + dz;
                    if (g.InBounds(nx, nz) && g.terrain[g.Idx(nx, nz)] == Terrain.Water) return true;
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

        static void StampBezier(WorldGrid g, Vector2 p0, Vector2 ctrl, Vector2 p2, float radius = 1.45f)
        {
            float r2 = radius * radius;
            for (int s = 0; s <= 220; s++)
            {
                float t = s / 220f, u = 1f - t;
                Vector2 p = u * u * p0 + 2f * u * t * ctrl + t * t * p2;
                int ix = Mathf.RoundToInt(p.x), iz = Mathf.RoundToInt(p.y);
                for (int dz = -2; dz <= 2; dz++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int jx = ix + dx, jz = iz + dz;
                        if (!g.InPlay(jx, jz)) continue;
                        float d2 = (jx - p.x) * (jx - p.x) + (jz - p.y) * (jz - p.y);
                        if (d2 > r2) continue;
                        if (Mathf.Abs(jx - Cfg.CampCell.x) <= 2 && Mathf.Abs(jz - Cfg.CampCell.y) <= 2) continue;
                        int i = g.Idx(jx, jz);
                        if (g.terrain[i] == Terrain.Water || g.obj[i] != ObjType.None || IsMonolithCell(jx, jz)) continue;
                        g.terrain[i] = Terrain.Path;
                        g.obj[i] = ObjType.None; g.hp[i] = 0;
                    }
            }
        }

        static void SmoothPaths(WorldGrid g)
        {
            var next = new bool[Cfg.N * Cfg.N];
            for (int pass = 0; pass < 2; pass++)
            {
                for (int iz = Cfg.Border + 1; iz < Cfg.N - Cfg.Border - 1; iz++)
                    for (int ix = Cfg.Border + 1; ix < Cfg.N - Cfg.Border - 1; ix++)
                    {
                        int i = g.Idx(ix, iz);
                        bool cur = g.terrain[i] == Terrain.Path;
                        int cnt = 0;
                        if (g.terrain[g.Idx(ix + 1, iz)] == Terrain.Path) cnt++;
                        if (g.terrain[g.Idx(ix - 1, iz)] == Terrain.Path) cnt++;
                        if (g.terrain[g.Idx(ix, iz + 1)] == Terrain.Path) cnt++;
                        if (g.terrain[g.Idx(ix, iz - 1)] == Terrain.Path) cnt++;
                        if (cur) next[i] = cnt >= 2;
                        else next[i] = cnt >= 3 && g.terrain[i] == Terrain.Grass && g.obj[i] == ObjType.None;
                    }
                for (int iz = Cfg.Border + 1; iz < Cfg.N - Cfg.Border - 1; iz++)
                    for (int ix = Cfg.Border + 1; ix < Cfg.N - Cfg.Border - 1; ix++)
                    {
                        int i = g.Idx(ix, iz);
                        if (g.terrain[i] == Terrain.Water || IsMonolithCell(ix, iz)) continue;
                        if (next[i]) { g.terrain[i] = Terrain.Path; g.obj[i] = ObjType.None; g.hp[i] = 0; }
                        else if (g.terrain[i] == Terrain.Path) g.terrain[i] = Terrain.Grass;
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
            // ---- su: SE buyuk gol + kamp kenari yakin golet + ikincil goller
            for (int iz = 0; iz < Cfg.N; iz++)
                for (int ix = 0; ix < Cfg.N; ix++)
                {
                    if (!g.InPlay(ix, iz)) continue;
                    int i = g.Idx(ix, iz);
                    float dx = ix - (Cfg.CampCell.x + PondDX), dz = iz - (Cfg.CampCell.y + PondDZ);
                    if (Mathf.Sqrt(dx * dx + dz * dz) < PondRadius(ix, iz) || InExtraWater(ix, iz))
                    { g.terrain[i] = Terrain.Water; }
                }
            SmoothWater(g);
            // ---- Roguelite Arena: Merkezi Savas Meydani Halkasi + 4 Genis Savas Yolu
            Vector2 cc = new Vector2(Cfg.CampCell.x, Cfg.CampCell.y);
            // Circular battle ring around the Sanctuary Plaza (r = 6.2..8.2)
            for (int iz = Cfg.CampCell.y - 10; iz <= Cfg.CampCell.y + 10; iz++)
                for (int ix = Cfg.CampCell.x - 10; ix <= Cfg.CampCell.x + 10; ix++)
                {
                    if (!g.InPlay(ix, iz)) continue;
                    float dx = ix - Cfg.CampCell.x, dz = iz - Cfg.CampCell.y;
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    int gi = g.Idx(ix, iz);
                    if (g.terrain[gi] == Terrain.Water) continue;
                    if (d >= 5.8f && d <= 8.2f) g.terrain[gi] = Terrain.Path;
                }
            // 4 wide unobstructed battle highways to NW Pine Woods, NE Monolith Arena, SE Lakefront, SW Glade
            StampBezier(g, cc + new Vector2(-6f, 6f), cc + new Vector2(-18f, 20f), cc + new Vector2(-38f, 38f), 1.75f);
            StampBezier(g, cc + new Vector2(6f, 6f), cc + new Vector2(20f, 18f), cc + new Vector2(36f, 36f), 1.75f);
            StampBezier(g, cc + new Vector2(6f, -6f), cc + new Vector2(18f, -18f), cc + new Vector2(36f, -34f), 1.70f);
            StampBezier(g, cc + new Vector2(-6f, -6f), cc + new Vector2(-20f, -18f), cc + new Vector2(-38f, -36f), 1.75f);
            SmoothPaths(g);
            PlaceObjects(g, seed);
            for (int i = 0; i < n; i++) { g.height[i] = 1; g.rampDir[i] = 0; }
            g.changes++;
        }

        static void PlaceObjects(WorldGrid g, int seed)
        {
            int hx = Cfg.CampCell.x + HighlandDX, hz = Cfg.CampCell.y + HighlandDZ;
            for (int iz = Cfg.Border; iz < Cfg.N - Cfg.Border; iz++)
                for (int ix = Cfg.Border; ix < Cfg.N - Cfg.Border; ix++)
                {
                    if (IsMonolithCell(ix, iz)) continue;
                    int i = g.Idx(ix, iz);
                    if (g.terrain[i] != Terrain.Grass) continue;
                    float dx = ix - Cfg.CampCell.x, dz = iz - Cfg.CampCell.y;
                    float dc = Mathf.Sqrt(dx * dx + dz * dz);
                    // Wide open Sanctuary Battle Arena (12-tile clear combat ring — zero clutter!)
                    if (dc < 12.2f) continue;
                    float r = Cfg.Hash01(ix, iz, seed);
                    float hx2 = ix - hx, hz2 = iz - hz;
                    if (hx2 * hx2 + hz2 * hz2 < 9.5f * 9.5f) continue;
                    if (HasWaterNear(g, ix, iz, 1)) continue;
                    Biome b = BiomeAt(ix, iz);
                    if (dc < 18.0f)
                    {
                        if (r < 0.025f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; } else if (r < 0.045f) g.obj[i] = ObjType.Bush; else if (r < 0.055f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; }
                        continue;
                    }
                    if (b == Biome.Pond)
                    {
                        if (IsShore(ix, iz)) { if (r < 0.012f && !HasWaterNear(g, ix, iz, 2)) g.obj[i] = ObjType.Bush; continue; }
                        if (r < 0.014f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; } else if (r < 0.026f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; } else if (r < 0.042f) g.obj[i] = ObjType.Bush;
                        continue;
                    }
                    if (b == Biome.Highland)
                    {
                        if (r < 0.018f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; } else if (r < 0.062f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; } else if (r < 0.082f) g.obj[i] = ObjType.Bush;
                        continue;
                    }
                    if (b == Biome.PineGrove)
                    {
                        if (r < 0.065f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; } else if (r < 0.095f) g.obj[i] = ObjType.Bush; else if (r < 0.11f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; }
                        continue;
                    }
                    if (b == Biome.Wildflower)
                    {
                        if (r < 0.008f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; } else if (r < 0.015f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; } else if (r < 0.032f) g.obj[i] = ObjType.Bush;
                        continue;
                    }
                    float grove = Mathf.PerlinNoise(ix * 0.085f + 13.7f, iz * 0.085f + 91.3f);
                    if (grove > 0.68f)
                    {
                        if (r < 0.06f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; } else if (r < 0.085f) g.obj[i] = ObjType.Bush; else if (r < 0.10f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; }
                        continue;
                    }
                    if (r < 0.015f) { g.obj[i] = ObjType.Tree; g.hp[i] = 3; } else if (r < 0.028f) { g.obj[i] = ObjType.Rock; g.hp[i] = 3; } else if (r < 0.044f) g.obj[i] = ObjType.Bush;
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
