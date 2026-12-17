using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    public class WorldView : MonoBehaviour
    {
        public WorldGrid Grid;
        public DayNight Clock;
        public GameBootstrap Game;

        Transform root;
        int worldSeed;
        readonly Dictionary<int, GameObject> objViews = new Dictionary<int, GameObject>();
        readonly Dictionary<int, GameObject> cropViews = new Dictionary<int, GameObject>();
        readonly Dictionary<int, GameObject> soilViews = new Dictionary<int, GameObject>();
        readonly Dictionary<int, GameObject> decorViews = new Dictionary<int, GameObject>();

        class CampfireFx
        {
            public Transform root;
            public Renderer[] flames;
            public Color[] flameCols;
            public Vector3[] flameBasePos;
            public Vector3[] flameBaseScale;
            public Light light;
            public float phase;
            public bool isLantern;
        }
        readonly List<CampfireFx> fires = new List<CampfireFx>();

        Renderer waterR;
        Transform shimmerRoot;
        Renderer[] shimmerR;
        Vector3[] shimmerBasePos;
        Color[] shimmerCol;
        float[] shimmerPhase;

        GameObject[] fireflies;
        Vector3[] ffPos, ffTarget;
        float[] ffPhase, ffSpeed, ffWob;
        Transform ffRoot;

        static Color H(string s) { return Cfg.Hex(s); }

        public Transform Root { get { return root; } }

        public void Build(WorldGrid grid, DayNight clock, GameBootstrap game, int seed)
        {
            Grid = grid;
            Clock = clock;
            Game = game;
            worldSeed = seed;
            root = new GameObject("World").transform;

            BuildGround(seed);
            BuildWater(seed);
            BuildLandmarks(seed);
            BuildBorder(seed);
            BuildDecor(seed);

            for (int iz = 0; iz < Cfg.N; iz++)
            {
                for (int ix = 0; ix < Cfg.N; ix++)
                {
                    int i = Grid.Idx(ix, iz);
                    if (Grid.obj[i] != ObjType.None || Grid.crop[i] > 0 || Grid.terrain[i] == Terrain.Tilled)
                        RefreshCell(ix, iz);
                }
            }
            BuildFireflies();
        }

        // ------------------------------------------------------------------ zemin
        Color GroundColor(int ix, int iz)
        {
            Vector3 c = Cfg.CellCenter(ix, iz);
            float n = Mathf.PerlinNoise(c.x * 0.16f + 40.3f, c.z * 0.16f + 12.7f);
            float n2 = Mathf.PerlinNoise(c.x * 0.55f + 7.1f, c.z * 0.55f + 3.4f);
            float n3 = Cfg.Hash01(ix, iz, 11);
            Terrain ter = Grid.terrain[Grid.Idx(ix, iz)];
            Color col = WorldBiomes.BiomeColor(ix, iz, ter);

            if (ter == Terrain.Grass)
            {
                float dx = c.x - Cfg.CampCenter.x, dz = c.z - Cfg.CampCenter.z;
                float dd = Mathf.Sqrt(dx * dx + dz * dz);
                float edge = dd + (n - 0.5f) * 1.9f + (n3 - 0.5f) * 0.45f + (n2 - 0.5f) * 0.7f;
                if (edge < 2.75f)
                {
                    float dt = Mathf.Clamp01((2.75f - edge) * 0.85f + (n3 - 0.5f) * 0.5f);
                    Color dirt = Color.Lerp(Cfg.DirtDark, Cfg.DirtLight, n2);
                    col = Color.Lerp(col, dirt, dt);
                }
            }
            if (!Grid.InPlay(ix, iz)) col = Cfg.Mul(col, 0.5f);
            return col;
        }

        void BuildGround(int seed)
        {
            var b = new MeshKit.Builder();
            var pb = new MeshKit.Builder();
            for (int iz = 0; iz < Cfg.N; iz++)
            {
                for (int ix = 0; ix < Cfg.N; ix++)
                {
                    Vector3 c = Cfg.CellCenter(ix, iz);
                    Color gc = GroundColor(ix, iz);
                    if (Grid.terrain[Grid.Idx(ix, iz)] == Terrain.Path) pb.QuadY(c, 1.0f, 1.0f, gc);
                    else b.QuadY(c, 1.0f, 1.0f, gc);
                }
            }
            Mesh gm = b.Build("Ground", true);
            MeshKit.MeshObject("Ground", root, gm, Vector3.zero, MatLib.OpaqueGrass);
            if (!pb.IsEmpty)
                MeshKit.MeshObject("GroundPaths", root, pb.Build("GroundPaths", true), Vector3.zero, MatLib.OpaqueSoil);

            var ub = new MeshKit.Builder();
            ub.QuadY(Vector3.zero, 600f, 600f, Cfg.UnderPlane);
            Mesh um = ub.Build("UnderPlane");
            MeshKit.MeshObject("UnderPlane", root, um, new Vector3(0f, -0.05f, 0f), MatLib.Opaque, null, null, false);
        }

        // ------------------------------------------------------------------ canli su yuzeyi + niluferler
        void BuildWater(int seed)
        {
            var b = new MeshKit.Builder();
            var cells = new List<int>();
            for (int iz = 0; iz < Cfg.N; iz++)
                for (int ix = 0; ix < Cfg.N; ix++)
                {
                    if (Grid.terrain[Grid.Idx(ix, iz)] != Terrain.Water) continue;
                    Vector3 c = Cfg.CellCenter(ix, iz);
                    float n = Mathf.PerlinNoise(c.x * 0.42f + 9.2f, c.z * 0.42f + 2.8f);
                    b.QuadY(new Vector3(c.x, 0.035f, c.z), 1.01f, 1.01f, Color.Lerp(H("2f73a2"), H("58a9d4"), n));
                    cells.Add(Grid.Idx(ix, iz));
                }
            if (cells.Count == 0) return;
            Mesh wm = b.Build("Water", true);
            waterR = MeshKit.MeshObject("Water", root, wm, Vector3.zero, MatLib.OpaqueWater).GetComponent<Renderer>();

            shimmerRoot = new GameObject("WaterShimmer").transform;
            shimmerRoot.SetParent(root, false);
            var sr = new List<Renderer>(); var sb = new List<Vector3>(); var scol = new List<Color>(); var sph = new List<float>();
            var lb = new MeshKit.Builder();
            bool hasLily = false;
            for (int k = 0; k < cells.Count; k++)
            {
                int ci = cells[k], ix = ci % Cfg.N, iz = ci / Cfg.N;
                Vector3 c = Cfg.CellCenter(ix, iz);
                float h = Cfg.Hash01(ix, iz, seed + 700);
                if (h < 0.10f)
                {
                    float ox = (Cfg.Hash01(ix, iz, seed + 701) - 0.5f) * 0.5f, oz = (Cfg.Hash01(ix, iz, seed + 702) - 0.5f) * 0.5f;
                    float sz = 0.22f + Cfg.Hash01(ix, iz, seed + 703) * 0.12f;
                    lb.QuadY(new Vector3(c.x + ox, 0.068f, c.z + oz), sz, sz, Color.Lerp(H("3f8245"), H("6cb35a"), h * 8f));
                    if (h < 0.03f) lb.QuadY(new Vector3(c.x + ox + 0.04f, 0.074f, c.z + oz), 0.09f, 0.09f, H("f4b6cf"));
                    hasLily = true;
                }
                float r = Cfg.Hash01(ix, iz, seed + 411);
                if (r < 0.11f && sr.Count < 42)
                {
                    Color sc = Color.Lerp(H("9fe0ff"), H("f2fbff"), Cfg.Hash01(ix, iz, seed + 517));
                    Vector3 pos = new Vector3(c.x, 0.062f, c.z);
                    GameObject ws = MeshKit.BoxObject("ws", shimmerRoot, pos, new Vector3(0.46f, 0.015f, 0.07f), Color.black, Cfg.Hash01(ix, iz, seed + 611) * 40f, sc, false, MatLib.Unlit);
                    sr.Add(ws.GetComponent<Renderer>()); sb.Add(pos); scol.Add(sc); sph.Add(Cfg.Hash01(ix, iz, seed + 809) * 6.28f);
                }
            }
            if (hasLily) MeshKit.MeshObject("Lilies", root, lb.Build("Lilies"), Vector3.zero, MatLib.OpaqueFoliage);
            shimmerR = sr.ToArray(); shimmerBasePos = sb.ToArray(); shimmerCol = scol.ToArray(); shimmerPhase = sph.ToArray();
        }

        // ------------------------------------------------------------------ kadim tas halkasi (NE)
        void BuildLandmarks(int seed)
        {
            var holder = new GameObject("AncientStoneCircle").transform;
            holder.SetParent(root, false);
            for (int k = 0; k < WorldBiomes.MonolithCount; k++)
            {
                Color stone = Color.Lerp(H("7d8280"), H("a6a08e"), Cfg.Hash01(k, seed, 5));
                Color dark = Cfg.Mul(stone, 0.72f), light = Cfg.Mul(stone, 1.14f);
                var b = new MeshKit.Builder();
                b.Box(new Vector3(0f, 0.28f, 0f), new Vector3(0.98f, 0.56f, 0.82f), dark, 8f);
                b.Box(new Vector3(0f, 1.55f, 0f), new Vector3(0.72f, 2.6f, 0.58f), stone, Cfg.Hash01(k, seed, 6) * 18f - 9f);
                b.Box(new Vector3(0.02f, 3.03f, 0.01f), new Vector3(0.58f, 0.42f, 0.46f), light, Cfg.Hash01(k, seed, 7) * 22f - 11f);
                b.Box(new Vector3(-0.1f, 1.72f, 0.30f), new Vector3(0.18f, 0.62f, 0.03f), H("5fd8d0"));
                b.Box(new Vector3(0.12f, 1.42f, 0.30f), new Vector3(0.12f, 0.34f, 0.03f), H("5fd8d0"), 28f);
                GameObject go = MeshKit.MeshObject("Monolith" + k, holder, b.Build("Monolith" + k), WorldBiomes.MonolithWorldPos(k), MatLib.OpaqueStone);
                go.transform.localRotation = Quaternion.Euler((Cfg.Hash01(k, seed, 8) - 0.5f) * 7f, Cfg.Hash01(k, seed, 9) * 360f, (Cfg.Hash01(k, seed, 10) - 0.5f) * 7f);
            }
        }

        // ------------------------------------------------------------------ sinir ormani
        void BuildBorder(int seed)
        {
            var holder = new GameObject("Border").transform;
            holder.SetParent(root, false);
            for (int iz = 0; iz < Cfg.N; iz++)
            {
                for (int ix = 0; ix < Cfg.N; ix++)
                {
                    if (Grid.InPlay(ix, iz)) continue;
                    float r = Cfg.Hash01(ix, iz, seed + 91);
                    if (r > 0.48f) continue;
                    Vector3 c = Cfg.CellCenter(ix, iz);
                    int ts = ix * 131 + iz * 57 + 11;
                    GameObject t = Props.Create(ObjType.Tree, ts);
                    t.transform.SetParent(holder, false);
                    t.transform.localPosition = c + new Vector3((Cfg.Hash01(ix, iz, 3) - 0.5f) * 0.35f, 0f, (Cfg.Hash01(ix, iz, 4) - 0.5f) * 0.35f);
                    float sc = 0.95f + Cfg.Hash01(ix, iz, 21) * 0.32f;
                    t.transform.localScale = new Vector3(sc, sc * (0.95f + Cfg.Hash01(ix, iz, 22) * 0.25f), sc);
                    t.transform.localRotation = Quaternion.Euler(0f, Cfg.Hash01(ix, iz, 23) * 360f, 0f);
                    float dark = 0.62f + Cfg.Hash01(ix, iz, 24) * 0.15f;
                    foreach (var rr in t.GetComponentsInChildren<Renderer>()) MatLib.Set(rr, new Color(dark, dark * 1.07f, dark * 1.03f, 1f));
                    if (r < 0.13f)
                    {
                        GameObject rk = Props.Create(ObjType.Rock, ts + 7);
                        rk.transform.SetParent(holder, false);
                        rk.transform.localPosition = c + new Vector3(0.15f, 0f, 0.2f);
                        rk.transform.localScale = Vector3.one * 0.95f;
                        foreach (var rr in rk.GetComponentsInChildren<Renderer>()) MatLib.Set(rr, new Color(dark, dark * 1.04f, dark, 1f));
                    }
                }
            }
        }

        // ------------------------------------------------------------------ dekor (Ã§im tutamlari, Ã§iÃ§ekler)
        void BuildDecor(int seed)
        {
            Color[] petals = { H("f6efdc"), H("f6d35e"), H("ef94b0"), H("9fd0f5"), H("f6a85e") };
            var holder = new GameObject("Decor").transform;
            holder.SetParent(root, false);
            for (int iz = Cfg.Border; iz < Cfg.N - Cfg.Border; iz++)
            {
                for (int ix = Cfg.Border; ix < Cfg.N - Cfg.Border; ix++)
                {
                    int i = Grid.Idx(ix, iz);
                    if (Grid.obj[i] != ObjType.None || Grid.crop[i] > 0 || Grid.terrain[i] != Terrain.Grass) continue;
                    if (WorldBiomes.IsMonolithCell(ix, iz)) continue;
                    Biome bio = WorldBiomes.BiomeAt(ix, iz);
                    Vector3 c0 = Cfg.CellCenter(ix, iz);
                    float dxc = c0.x - Cfg.CampCenter.x, dzc = c0.z - Cfg.CampCenter.z;
                    float dc = Mathf.Sqrt(dxc * dxc + dzc * dzc);
                    float r = Cfg.Hash01(ix, iz, seed + 201);
                    float density = dc < 4.6f ? 0.20f : (bio == Biome.Wildflower ? 0.34f : bio == Biome.PineGrove ? 0.20f : bio == Biome.Highland ? 0.13f : bio == Biome.Pond ? 0.22f : 0.21f);
                    if (r > density) continue;
                    float rr = Cfg.Hash01(ix, iz, seed + 307);
                    float ox = (Cfg.Hash01(ix, iz, 7) - 0.5f) * 0.66f, oz = (Cfg.Hash01(ix, iz, 8) - 0.5f) * 0.66f;
                    var b = new MeshKit.Builder();
                    bool shore = bio == Biome.Pond && WorldBiomes.IsShore(ix, iz);
                    if (shore && rr < 0.58f)
                    {
                        int nr = 2 + (int)(Cfg.Hash01(ix, iz, 16) * 2f);
                        for (int k = 0; k < nr; k++)
                        {
                            float rx = (k - 0.5f) * 0.09f + (Cfg.Hash01(ix, iz, 70 + k) - 0.5f) * 0.12f;
                            float rz = (Cfg.Hash01(ix, iz, 76 + k) - 0.5f) * 0.22f;
                            float rh = 0.38f + Cfg.Hash01(ix, iz, 80 + k) * 0.34f;
                            b.Box(new Vector3(rx, rh * 0.5f, rz), new Vector3(0.045f, rh, 0.045f), (k % 2 == 0) ? H("5f9a54") : H("8a9a55"), k * 17f);
                            if (k == 0) b.Box(new Vector3(rx, rh + 0.02f, rz), new Vector3(0.09f, 0.13f, 0.09f), H("7a5a3a"), 20f);
                        }
                    }
                    else if (dc < 2.9f)
                    {
                        // kamp topraginda cakil taslari
                        b.Box(new Vector3(0f, 0.03f, 0f), new Vector3(0.12f, 0.06f, 0.1f), (rr < 0.5f) ? H("9a8f80") : H("7d838c"), rr * 90f);
                        b.Box(new Vector3(0.1f, 0.02f, 0.06f), new Vector3(0.07f, 0.04f, 0.06f), H("b0a695"), rr * 40f);
                    }
                    else if (rr < (bio == Biome.PineGrove ? 0.28f : 0.09f))
                    {
                        // mantar
                        Color cap = (rr < 0.12f) ? H("d95a4a") : H("c98a4a");
                        b.Box(new Vector3(0f, 0.07f, 0f), new Vector3(0.07f, 0.14f, 0.07f), H("f0e6d0"));
                        b.Box(new Vector3(0f, 0.16f, 0f), new Vector3(0.2f, 0.09f, 0.2f), cap, 15f);
                        b.Box(new Vector3(0f, 0.21f, 0f), new Vector3(0.12f, 0.03f, 0.12f), Cfg.Mul(cap, 1.25f), 15f);
                        b.Box(new Vector3(-0.065f, 0.17f, 0.1f), new Vector3(0.04f, 0.04f, 0.02f), H("f6efdc"));
                        b.Box(new Vector3(0.06f, 0.16f, 0.095f), new Vector3(0.04f, 0.04f, 0.02f), H("f6efdc"));
                    }
                    else if (rr < (bio == Biome.Wildflower ? 0.78f : bio == Biome.Highland ? 0.24f : 0.38f))
                    {
                        // cicek kumesi (1-3 cicek)
                        int nf = 1 + (int)(Cfg.Hash01(ix, iz, 14) * 3f);
                        for (int k = 0; k < nf; k++)
                        {
                            float fx = (k == 0 ? 0f : (k == 1 ? 0.18f : -0.16f));
                            float fz = (k == 0 ? 0f : (k == 1 ? -0.1f : 0.14f));
                            Color pc = petals[(int)(Cfg.Hash01(ix, iz, 30 + k) * petals.Length) % petals.Length];
                            float hgt = 0.16f + Cfg.Hash01(ix, iz, 40 + k) * 0.1f;
                            b.Box(new Vector3(fx, hgt * 0.5f, fz), new Vector3(0.035f, hgt, 0.035f), H("4a8a3f"));
                            b.Box(new Vector3(fx, hgt + 0.04f, fz), new Vector3(0.12f, 0.08f, 0.12f), pc, 25f + k * 20f);
                            b.Box(new Vector3(fx, hgt + 0.085f, fz), new Vector3(0.055f, 0.04f, 0.055f), H("ffd95e"));
                        }
                    }
                    else
                    {
                        // cim tutami (3-5 ince yaprak)
                        int nb = 3 + (int)(Cfg.Hash01(ix, iz, 15) * 3f);
                        for (int k = 0; k < nb; k++)
                        {
                            float a = k * 2.1f + Cfg.Hash01(ix, iz, 50 + k) * 0.8f;
                            float bx = Mathf.Cos(a) * 0.09f, bz = Mathf.Sin(a) * 0.09f;
                            float hgt = 0.15f + Cfg.Hash01(ix, iz, 60 + k) * 0.16f;
                            b.Box(new Vector3(bx, hgt * 0.5f, bz), new Vector3(0.05f, hgt, 0.05f), (k % 2 == 0) ? H("5c9a48") : H("4a8840"), k * 33f);
                        }
                    }
                    var go = MeshKit.MeshObject("D", holder, b.Build("Decor"), c0 + new Vector3(ox, 0f, oz), MatLib.OpaqueFoliage, null, null, false);
                    go.transform.localRotation = Quaternion.Euler(0f, Cfg.Hash01(ix, iz, 17) * 360f, 0f);
                    decorViews[i] = go;
                }
            }
        }

        // ------------------------------------------------------------------ hÃ¼cre gÃ¶rÃ¼nÃ¼mÃ¼
        void DestroyView(Dictionary<int, GameObject> dict, int i)
        {
            GameObject go;
            if (dict.TryGetValue(i, out go))
            {
                if (go != null)
                {
                    RemoveFireFx(go);
                    Destroy(go);
                }
                dict.Remove(i);
            }
        }

        public void RefreshCell(int ix, int iz)
        {
            if (!Grid.InBounds(ix, iz)) return;
            int i = Grid.Idx(ix, iz);
            Grid.changes++;
            DestroyView(objViews, i);
            DestroyView(cropViews, i);

            bool needSoil = Grid.terrain[i] == Terrain.Tilled;
            GameObject soil;
            soilViews.TryGetValue(i, out soil);
            Vector3 c = Cfg.CellCenter(ix, iz);
            if (needSoil && soil == null)
            {
                soil = MeshKit.MeshObject("Soil", root, MeshKit.Quad, new Vector3(c.x, 0.015f, c.z), MatLib.OpaqueSoil, Grid.watered[i] ? Cfg.SoilWet : Cfg.SoilDry, null, false);
                soil.transform.localScale = new Vector3(0.92f, 1f, 0.92f);
                soilViews[i] = soil;
            }
            else if (!needSoil && soil != null)
            {
                Destroy(soil);
                soilViews.Remove(i);
            }
            else if (needSoil && soil != null)
            {
                MatLib.Set(soil.GetComponent<Renderer>(), Grid.watered[i] ? Cfg.SoilWet : Cfg.SoilDry);
            }

            ObjType o = Grid.obj[i];
            if (o != ObjType.None)
            {
                GameObject go = Props.Create(o, ix * 31 + iz * 17 + 5);
                if (go != null)
                {
                    go.transform.SetParent(root, false);
                    go.transform.localPosition = c;
                    objViews[i] = go;
                    if (o == ObjType.Campfire) AddCampfireFx(go, ix, iz);
                    else if (o == ObjType.Lantern) AddLanternFx(go, ix, iz);
                }
            }
            if (Grid.crop[i] > 0)
            {
                GameObject cg = Props.CreateCrop(Grid.crop[i]);
                cg.transform.SetParent(root, false);
                cg.transform.localPosition = c + new Vector3(0f, 0.012f, 0f);
                cg.transform.localScale = Vector3.one * 1.18f;
                cropViews[i] = cg;
            }

            GameObject deco;
            if (decorViews.TryGetValue(i, out deco) && (needSoil || o != ObjType.None || Grid.crop[i] > 0))
            {
                Destroy(deco);
                decorViews.Remove(i);
            }
        }

        public bool HasCropVisual(int ix, int iz)
        {
            GameObject go;
            return cropViews.TryGetValue(Grid.Idx(ix, iz), out go) && go != null;
        }

        /// <summary>Kayit yuklendikten sonra tüm nesne/ekin/toprak/dekor görünümlerini sifirdan kurar.</summary>
        public void RebuildAll()
        {
            foreach (var kv in objViews) if (kv.Value != null) Destroy(kv.Value);
            objViews.Clear();
            fires.Clear();
            foreach (var kv in cropViews) if (kv.Value != null) Destroy(kv.Value);
            cropViews.Clear();
            foreach (var kv in soilViews) if (kv.Value != null) Destroy(kv.Value);
            soilViews.Clear();
            foreach (var kv in decorViews) if (kv.Value != null) Destroy(kv.Value);
            decorViews.Clear();
            BuildDecor(worldSeed);
            for (int iz = 0; iz < Cfg.N; iz++)
                for (int ix = 0; ix < Cfg.N; ix++)
                    RefreshCell(ix, iz);
        }

        // ------------------------------------------------------------------ kampi atesi
        void AddCampfireFx(GameObject go, int ix, int iz)
        {
            var fx = new CampfireFx { root = go.transform, phase = (ix * 13 + iz * 7) * 0.73f };
            var lgo = new GameObject("FireLight");
            lgo.transform.SetParent(go.transform, false);
            lgo.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            Light l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 8.5f;
            l.intensity = 2.4f;
            l.color = new Color(1f, 0.62f, 0.28f);
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForcePixel;
            fx.light = l;

            Vector3[] fpos = { new Vector3(0f, 0.32f, 0f), new Vector3(0.05f, 0.44f, 0.03f), new Vector3(-0.04f, 0.5f, -0.04f), new Vector3(0.02f, 0.26f, 0.06f) };
            Vector3[] fscale = { new Vector3(0.26f, 0.28f, 0.26f), new Vector3(0.18f, 0.32f, 0.18f), new Vector3(0.12f, 0.3f, 0.12f), new Vector3(0.16f, 0.16f, 0.16f) };
            Color[] fcol = { H("ff7a2a"), H("ffb23c"), H("ffe27a"), H("ff9a3c") };
            fx.flames = new Renderer[4];
            fx.flameCols = fcol;
            fx.flameBasePos = fpos;
            fx.flameBaseScale = fscale;
            for (int i = 0; i < 4; i++)
            {
                var fg = MeshKit.BoxObject("flame" + i, go.transform, fpos[i], fscale[i], Color.black, (i * 23f) % 40f - 20f, fcol[i], false, MatLib.Unlit);
                fx.flames[i] = fg.GetComponent<Renderer>();
            }
            fires.Add(fx);
        }

        void AddLanternFx(GameObject go, int ix, int iz)
        {
            var fx = new CampfireFx { root = go.transform, phase = (ix * 5 + iz * 11) * 0.31f, isLantern = true };
            var lgo = new GameObject("LanternLight");
            lgo.transform.SetParent(go.transform, false);
            lgo.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            Light l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 6.5f;
            l.intensity = 1.6f;
            l.color = new Color(1f, 0.76f, 0.42f);
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForcePixel;
            fx.light = l;
            var fg = MeshKit.BoxObject("lanternGlow", go.transform, new Vector3(0f, 0.97f, 0f), new Vector3(0.26f, 0.2f, 0.26f), Color.black, 0f, H("ffdc86"), false, MatLib.Unlit);
            fx.flames = new Renderer[1];
            fx.flames[0] = fg.GetComponent<Renderer>();
            fx.flameCols = new[] { H("ffdc86") };
            fx.flameBasePos = new[] { new Vector3(0f, 0.97f, 0f) };
            fx.flameBaseScale = new[] { new Vector3(0.26f, 0.2f, 0.26f) };
            fires.Add(fx);
        }

        void RemoveFireFx(GameObject go)
        {
            for (int i = fires.Count - 1; i >= 0; i--)
            {
                if (fires[i].root == go.transform) fires.RemoveAt(i);
            }
        }

        // ------------------------------------------------------------------ ates bÃ¶cekleri
        void BuildFireflies()
        {
            ffRoot = new GameObject("Fireflies").transform;
            ffRoot.SetParent(root, false);
            int n = 38;
            fireflies = new GameObject[n];
            ffPos = new Vector3[n];
            ffTarget = new Vector3[n];
            ffPhase = new float[n];
            ffSpeed = new float[n];
            ffWob = new float[n];
            for (int i = 0; i < n; i++)
            {
                fireflies[i] = MeshKit.BoxObject("ff", ffRoot, Vector3.zero, Vector3.one * 0.15f, Color.black, 0f, H("eeff8a"), false, MatLib.Unlit);
                fireflies[i].SetActive(false);
                ffPhase[i] = Random.value * 10f;
                ffSpeed[i] = Random.Range(0.5f, 1.1f);
                ffWob[i] = Random.Range(0.6f, 1.4f);
                ffPos[i] = RandomAround(GetFocus(), 2f, 7.5f);
                ffTarget[i] = RandomAround(GetFocus(), 2f, 7.5f);
            }
        }

        Vector3 GetFocus()
        {
            if (Game != null && Game.State != GameState.Title && Game.Player != null) return Game.Player.Pos;
            return Cfg.CampCenter;
        }

        static Vector3 RandomAround(Vector3 center, float minR, float maxR)
        {
            float a = Random.value * Mathf.PI * 2f;
            float r = Random.Range(minR, maxR);
            float lim = Cfg.N * 0.5f - 3.5f;
            return new Vector3(Mathf.Clamp(center.x + Mathf.Cos(a) * r, -lim, lim), 0f, Mathf.Clamp(center.z + Mathf.Sin(a) * r, -lim, lim));
        }

        // ------------------------------------------------------------------ gÃ¼ncelleme
        void Update()
        {
            if (root == null || Clock == null) return;
            float dt = Time.deltaTime;
            float night = Clock.NightAmount;
            float now = Time.time;

            // canli su yuzeyi + piksel dalga parildamasi
            if (waterR != null)
            {
                float p = 0.5f + 0.5f * Mathf.Sin(now * 1.7f);
                MatLib.Set(waterR, new Color(0.86f + 0.14f * p, 0.92f + 0.08f * p, 1f, 1f));
            }
            if (shimmerR != null)
            {
                for (int i = 0; i < shimmerR.Length; i++)
                {
                    if (shimmerR[i] == null) continue;
                    float ph = now * 1.9f + shimmerPhase[i];
                    shimmerR[i].transform.localPosition = shimmerBasePos[i] + new Vector3(Mathf.Sin(ph) * 0.28f, 0.004f * Mathf.Sin(ph * 2.2f), Mathf.Cos(ph * 0.7f) * 0.1f);
                    shimmerR[i].transform.localScale = new Vector3(0.36f + 0.14f * (0.5f + 0.5f * Mathf.Sin(ph * 1.3f)), 0.015f, 0.07f);
                    float a = 0.55f + 0.45f * Mathf.Sin(ph * 1.5f);
                    MatLib.Set(shimmerR[i], Color.black, shimmerCol[i] * a);
                }
            }

            for (int f = 0; f < fires.Count; f++)
            {
                CampfireFx fx = fires[f];
                if (fx.root == null) continue;
                float t = now + fx.phase;
                if (fx.isLantern)
                {
                    fx.light.intensity = Mathf.Lerp(0.25f, 2.3f, night) * (0.94f + 0.06f * Mathf.PerlinNoise(t * 2.3f, 0.4f));
                    Color lc = fx.flameCols[0] * (0.8f + 0.2f * Mathf.Sin(t * 3.1f));
                    MatLib.Set(fx.flames[0], Color.black, lc);
                    continue;
                }
                fx.light.intensity = Mathf.Lerp(0.7f, 3.0f, night) * (0.86f + 0.16f * Mathf.PerlinNoise(t * 3.1f, 0.5f));
                for (int i = 0; i < fx.flames.Length; i++)
                {
                    float k = 1f + 0.2f * Mathf.Sin(t * (9f + i * 2.3f)) + 0.1f * Mathf.Sin(t * (15f + i * 1.7f));
                    Vector3 sc = fx.flameBaseScale[i];
                    sc.y *= k;
                    sc.x *= 1f + 0.1f * Mathf.Sin(t * (11f + i));
                    fx.flames[i].transform.localScale = sc;
                    fx.flames[i].transform.localPosition = fx.flameBasePos[i] + new Vector3(0.02f * Mathf.Sin(t * (6f + i)), 0.03f * Mathf.Sin(t * (7.3f + i * 1.3f)), 0f);
                    Color fc = fx.flameCols[i] * (0.78f + 0.22f * Mathf.Sin(t * (10f + i * 2.1f)));
                    MatLib.Set(fx.flames[i], Color.black, fc);
                }
                if (Random.value < dt * 2.2f * Mathf.Lerp(0.4f, 1f, night))
                {
                    Particles.Emit(fx.root.position + new Vector3(0f, 0.45f, 0f), H("ffb23c"), 1, 0.25f, 1.1f, 0.065f, -0.9f, 1.2f);
                }
            }

            // ates bÃ¶cekleri
            bool show = night > 0.15f;
            if (ffRoot != null && ffRoot.gameObject.activeSelf != show) ffRoot.gameObject.SetActive(show);
            if (show)
            {
                Vector3 focus = GetFocus();
                float alpha = Mathf.Clamp01((night - 0.15f) * 3f);
                for (int i = 0; i < fireflies.Length; i++)
                {
                    Vector3 to = ffTarget[i] - ffPos[i];
                    to.y = 0f;
                    if (to.sqrMagnitude < 0.36f) ffTarget[i] = RandomAround(focus, 2f, 7.5f);
                    to = ffTarget[i] - ffPos[i];
                    to.y = 0f;
                    Vector3 dir = to.sqrMagnitude > 0.001f ? to.normalized : Vector3.zero;
                    ffPos[i] += dir * ffSpeed[i] * dt;
                    float ph = now * ffWob[i] + ffPhase[i];
                    Vector3 p = ffPos[i] + new Vector3(Mathf.Sin(ph * 1.7f) * 0.45f, 0.55f + Mathf.Sin(ph * 2.3f) * 0.3f, Mathf.Cos(ph * 1.3f) * 0.45f);
                    fireflies[i].transform.position = p;
                    float blink = 0.62f + 0.38f * Mathf.Max(0f, Mathf.Sin(ph * 2.9f));
                    MatLib.Set(fireflies[i].GetComponent<Renderer>(), Color.black, H("eeff8a") * (blink * alpha * 1.4f));
                }
            }
        }
    }
}
