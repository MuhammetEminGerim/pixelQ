using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    public struct DayResult
    {
        public int grown, matured, dry, regrown, sprinkled;
    }

    public class WorldGrid
    {
        public const int N = Cfg.N;
        public Terrain[] terrain = new Terrain[N * N];
        public bool[] watered = new bool[N * N];
        public byte[] crop = new byte[N * N];      // 0 yok, 1..3 buyuyor, 4 olgun
        public byte[] cropType = new byte[N * N];  // 0 kabak, 1 havuc, 2 cilek, 3 misir, 4 ay cicegi
        public ObjType[] obj = new ObjType[N * N];
        public byte[] hp = new byte[N * N];        // agac/kaya/fence dayanikliligi
        public int[] regrowDay = new int[N * N];   // yeniden cikacagi gun
        public byte[] height = new byte[N * N];    // 0..4 (1 = 0.0f kamp duzlugu)
        public byte[] rampDir = new byte[N * N];   // 0 duz, 1 +X, 2 -X, 3 +Z, 4 -Z tirmanis
        public int changes;                        // minimap yenileme sayaci

        public int Idx(int ix, int iz) { return iz * N + ix; }

        public bool InBounds(int ix, int iz) { return ix >= 0 && iz >= 0 && ix < N && iz < N; }

        public bool InPlay(int ix, int iz)
        {
            return ix >= Cfg.Border && iz >= Cfg.Border && ix < N - Cfg.Border && iz < N - Cfg.Border;
        }

        public bool IsSolid(int ix, int iz)
        {
            if (!InPlay(ix, iz)) return true;
            if (WorldBiomes.IsMonolithCell(ix, iz)) return true;
            int i = Idx(ix, iz);
            if (obj[i] == ObjType.Pier) return false;
            if (terrain[i] == Terrain.Water) return true;
            ObjType o = obj[i];
            return o == ObjType.Tree || o == ObjType.Rock || o == ObjType.Fence || o == ObjType.Campfire || o == ObjType.Tent
                || o == ObjType.Workbench || o == ObjType.Lantern || o == ObjType.Crate || o == ObjType.Sprinkler
                || o == ObjType.Cabin || o == ObjType.Farmhouse || o == ObjType.Planter || o == ObjType.Bench
                || o == ObjType.Well || o == ObjType.CaveEntrance;
        }

        public bool IsSolidAt(Vector3 p)
        {
            Vector2Int c = Cfg.CellOf(p);
            return IsSolid(c.x, c.y);
        }

        bool IsWaterTile(int ix, int iz)
        {
            if (!InBounds(ix, iz)) return false;
            int idx = Idx(ix, iz);
            return terrain[idx] == Terrain.Water && obj[idx] != ObjType.Pier;
        }

        /// <summary>Matches the actual blue water interior inside dual-grid rounded shorelines (leaves sandy rim walkable).</summary>
        public bool IsWaterAtPoint(float wx, float wz)
        {
            float gx = wx + N * 0.5f, gz = wz + N * 0.5f;
            int vx = Mathf.RoundToInt(gx), vz = Mathf.RoundToInt(gz);
            float u = gx - (vx - 0.5f), v = gz - (vz - 0.5f);
            bool sw = IsWaterTile(vx - 1, vz - 1);
            bool se = IsWaterTile(vx, vz - 1);
            bool ne = IsWaterTile(vx, vz);
            bool nw = IsWaterTile(vx - 1, vz);
            int cnt = (sw ? 1 : 0) + (se ? 1 : 0) + (ne ? 1 : 0) + (nw ? 1 : 0);
            if (cnt == 0) return false;
            if (cnt == 4) return true;
            if (cnt == 1)
            {
                float cx = (se || ne) ? 1f : 0f;
                float cy = (ne || nw) ? 1f : 0f;
                return (u - cx) * (u - cx) + (v - cy) * (v - cy) < 0.40f * 0.40f;
            }
            if (cnt == 3)
            {
                float gx0 = !sw ? 0f : (!se ? 1f : (!ne ? 1f : 0f));
                float gy0 = !sw ? 0f : (!se ? 0f : (!ne ? 1f : 1f));
                return (u - gx0) * (u - gx0) + (v - gy0) * (v - gy0) > 0.60f * 0.60f;
            }
            if (sw && se && !nw && !ne) return v < 0.44f;
            if (nw && ne && !sw && !se) return v > 0.56f;
            if (sw && nw && !se && !ne) return u < 0.44f;
            if (se && ne && !sw && !nw) return u > 0.56f;
            if (sw && ne)
                return (u * u + v * v < 0.40f * 0.40f) || ((u - 1f) * (u - 1f) + (v - 1f) * (v - 1f) < 0.40f * 0.40f);
            return ((u - 1f) * (u - 1f) + v * v < 0.40f * 0.40f) || (u * u + (v - 1f) * (v - 1f) < 0.40f * 0.40f);
        }

        /// <summary>Honest per-object foot-level hitbox so walking behind trees/props feels crisp and never snags.</summary>
        public bool BlocksPoint(float wx, float wz, bool includeWater = true)
        {
            Vector2Int c = Cfg.CellOf(new Vector3(wx, 0f, wz));
            if (!InPlay(c.x, c.y)) return true;
            if (includeWater && IsWaterAtPoint(wx, wz)) return true;
            if (WorldBiomes.IsMonolithCell(c.x, c.y))
            {
                Vector3 cc = Cfg.CellCenter(c.x, c.y);
                return Mathf.Abs(wx - cc.x) < 0.42f && Mathf.Abs(wz - cc.z) < 0.36f;
            }
            ObjType o = obj[Idx(c.x, c.y)];
            if (o == ObjType.None || o == ObjType.Stump || o == ObjType.RockSmall || o == ObjType.Bush || o == ObjType.BushPicked) return false;
            Vector3 center = Cfg.CellCenter(c.x, c.y);
            float lx = Mathf.Abs(wx - center.x), lz = Mathf.Abs(wz - center.z);
            switch (o)
            {
                case ObjType.Tree: return lx < 0.24f && lz < 0.20f;
                case ObjType.Lantern:
                case ObjType.Sprinkler: return lx < 0.20f && lz < 0.18f;
                case ObjType.Rock:
                case ObjType.Crate:
                case ObjType.Campfire:
                case ObjType.Planter:
                case ObjType.Bench: return lx < 0.34f && lz < 0.28f;
                case ObjType.Fence: return lx < 0.44f && lz < 0.28f;
                case ObjType.Well: return lx < 0.40f && lz < 0.34f;
                case ObjType.Tent:
                case ObjType.Cabin:
                case ObjType.Farmhouse:
                case ObjType.CaveEntrance:
                case ObjType.Workbench: return lx < 0.46f && lz < 0.42f;
                default: return false;
            }
        }

        public bool CanStand(Vector3 p, float r = 0.20f)
        {
            // Props use full foot box r; water uses tight boot circle rw so narrow sandy banks & 1-tile bridges are smoothly walkable
            float rw = Mathf.Min(r, 0.06f);
            bool propOk = !BlocksPoint(p.x, p.z, false)
                && !BlocksPoint(p.x - r, p.z - r, false)
                && !BlocksPoint(p.x + r, p.z - r, false)
                && !BlocksPoint(p.x - r, p.z + r, false)
                && !BlocksPoint(p.x + r, p.z + r, false);
            if (!propOk) return false;
            return !IsWaterAtPoint(p.x, p.z)
                && !IsWaterAtPoint(p.x - rw, p.z - rw)
                && !IsWaterAtPoint(p.x + rw, p.z - rw)
                && !IsWaterAtPoint(p.x - rw, p.z + rw)
                && !IsWaterAtPoint(p.x + rw, p.z + rw);
        }

        // ------------------------------------------------------------ yukseklik / rampalar (TASK-04A: flat open valley)
        public float CellLocalY(int ix, int iz, float lx, float lz)
        {
            return 0f;
        }

        public float CellTopY(int ix, int iz)
        {
            return 0f;
        }

        public float HeightAt(float wx, float wz)
        {
            return 0f;
        }

        public bool CanStep(int x0, int z0, int x1, int z1)
        {
            if (!InBounds(x0, z0) || !InBounds(x1, z1)) return false;
            if (!InPlay(x0, z0) || !InPlay(x1, z1)) return false;
            if (IsSolid(x0, z0) || IsSolid(x1, z1)) return false;
            if (terrain[Idx(x1, z1)] == Terrain.Water) return false;
            return true;
        }

        public bool CanMove(Vector3 from, Vector3 to, float r)
        {
            if (!CanStand(to, r)) return false;
            Vector3 d = to - from; d.y = 0f;
            if (d.sqrMagnitude > 0.35f * 0.35f)
            {
                Vector3 mid = (from + to) * 0.5f;
                if (!CanStand(mid, r)) return false;
            }
            return true;
        }

        public void Generate(int seed)
        {
            WorldBiomes.Generate(this, seed);
        }

        public DayResult NewDay(int day, List<int> changed)
        {
            var res = new DayResult();
            for (int i = 0; i < N * N; i++)
            {
                bool ch = false;
                if (crop[i] > 0 && crop[i] < 4)
                {
                    if (watered[i])
                    {
                        crop[i]++;
                        if (crop[i] >= 4) res.matured++; else res.grown++;
                    }
                    else res.dry++;
                    ch = true;
                }
                if (watered[i]) { watered[i] = false; ch = true; }

                if (regrowDay[i] > 0 && day >= regrowDay[i])
                {
                    regrowDay[i] = 0;
                    if (obj[i] == ObjType.Stump) { obj[i] = ObjType.Tree; hp[i] = 3; }
                    else if (obj[i] == ObjType.BushPicked) obj[i] = ObjType.Bush;
                    else if (obj[i] == ObjType.RockSmall) { obj[i] = ObjType.Rock; hp[i] = 3; }
                    res.regrown++;
                    ch = true;
                }
                if (ch) changed.Add(i);
            }
            // LIFE-01: Sprinklers automatically water all surrounding 3x3 tilled tiles every morning!
            for (int iz = Cfg.Border; iz < N - Cfg.Border; iz++)
                for (int ix = Cfg.Border; ix < N - Cfg.Border; ix++)
                {
                    if (obj[Idx(ix, iz)] != ObjType.Sprinkler) continue;
                    for (int dz = -1; dz <= 1; dz++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = ix + dx, nz = iz + dz;
                            if (!InPlay(nx, nz)) continue;
                            int ni = Idx(nx, nz);
                            if (terrain[ni] == Terrain.Tilled && !watered[ni])
                            {
                                watered[ni] = true;
                                res.sprinkled++;
                                if (!changed.Contains(ni)) changed.Add(ni);
                            }
                        }
                }
            return res;
        }
    }
}
