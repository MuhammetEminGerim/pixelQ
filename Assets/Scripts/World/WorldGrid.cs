using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    public struct DayResult
    {
        public int grown, matured, dry, regrown;
    }

    public class WorldGrid
    {
        public const int N = Cfg.N;
        public Terrain[] terrain = new Terrain[N * N];
        public bool[] watered = new bool[N * N];
        public byte[] crop = new byte[N * N];      // 0 yok, 1..3 buyuyor, 4 olgun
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
            if (terrain[i] == Terrain.Water) return true;
            ObjType o = obj[i];
            return o == ObjType.Tree || o == ObjType.Rock || o == ObjType.Fence || o == ObjType.Campfire || o == ObjType.Tent
                || o == ObjType.Workbench || o == ObjType.Lantern || o == ObjType.Crate;
        }

        public bool IsSolidAt(Vector3 p)
        {
            Vector2Int c = Cfg.CellOf(p);
            return IsSolid(c.x, c.y);
        }

        public bool CanStand(Vector3 p, float r = 0.3f)
        {
            return !IsSolidAt(new Vector3(p.x - r, 0f, p.z - r))
                && !IsSolidAt(new Vector3(p.x + r, 0f, p.z - r))
                && !IsSolidAt(new Vector3(p.x - r, 0f, p.z + r))
                && !IsSolidAt(new Vector3(p.x + r, 0f, p.z + r));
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
            Vector2Int a = Cfg.CellOf(from), b = Cfg.CellOf(to);
            if (a != b && !CanStep(a.x, a.y, b.x, b.y)) return false;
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
            return res;
        }
    }
}
