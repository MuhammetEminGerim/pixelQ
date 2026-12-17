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

        public int Idx(int ix, int iz) { return iz * N + ix; }

        public bool InBounds(int ix, int iz) { return ix >= 0 && iz >= 0 && ix < N && iz < N; }

        public bool InPlay(int ix, int iz)
        {
            return ix >= Cfg.Border && iz >= Cfg.Border && ix < N - Cfg.Border && iz < N - Cfg.Border;
        }

        public bool IsSolid(int ix, int iz)
        {
            if (!InPlay(ix, iz)) return true;
            ObjType o = obj[Idx(ix, iz)];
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

        public void Generate(int seed)
        {
            for (int iz = 0; iz < N; iz++)
            {
                for (int ix = 0; ix < N; ix++)
                {
                    int i = Idx(ix, iz);
                    terrain[i] = Terrain.Grass;
                    watered[i] = false;
                    crop[i] = 0;
                    obj[i] = ObjType.None;
                    hp[i] = 0;
                    regrowDay[i] = 0;
                    if (!InPlay(ix, iz)) continue;

                    Vector3 c = Cfg.CellCenter(ix, iz);
                    float dx = c.x - Cfg.CampCenter.x, dz = c.z - Cfg.CampCenter.z;
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    float r = Cfg.Hash01(ix, iz, seed);
                    if (d < 4.6f) continue; // kamp acikligi

                    if (d < 6.8f)
                    {
                        if (r < 0.022f) { obj[i] = ObjType.Tree; hp[i] = 3; }
                        else if (r < 0.036f) obj[i] = ObjType.Bush;
                        else if (r < 0.046f) { obj[i] = ObjType.Rock; hp[i] = 3; }
                        continue;
                    }
                    if (r < 0.058f) { obj[i] = ObjType.Tree; hp[i] = 3; }
                    else if (r < 0.083f) { obj[i] = ObjType.Rock; hp[i] = 3; }
                    else if (r < 0.122f) obj[i] = ObjType.Bush;
                }
            }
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
