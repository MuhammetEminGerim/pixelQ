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
        ChunkWorldView chunkView;
        TreeOcclusionFade treeFade;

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

        GameObject[] fireflies;
        Vector3[] ffPos, ffTarget;
        float[] ffPhase, ffSpeed, ffWob;
        Transform ffRoot;

        static Color H(string s) { return Cfg.Hex(s); }

        public Transform Root { get { return root; } }
        public ChunkWorldView Chunks { get { return chunkView; } }
        public TreeOcclusionFade TreeFade { get { return treeFade; } }

        public void Build(WorldGrid grid, DayNight clock, GameBootstrap game, int seed)
        {
            Grid = grid;
            Clock = clock;
            Game = game;
            worldSeed = seed;
            root = new GameObject("World").transform;

            BuildUnderPlane();
            BuildLandmarks(seed);

            chunkView = new ChunkWorldView();
            chunkView.Build(this, grid, clock, game, root, seed);
            chunkView.EnsureImmediateAround(Cfg.CampCenter);

            treeFade = gameObject.AddComponent<TreeOcclusionFade>();
            treeFade.Init(game, chunkView);

            BuildFireflies();
        }

        void BuildUnderPlane()
        {
            var ub = new MeshKit.Builder();
            ub.QuadY(Vector3.zero, 620f, 620f, Cfg.UnderPlane);
            Mesh um = ub.Build("UnderPlane");
            MeshKit.MeshObject("UnderPlane", root, um, new Vector3(0f, -0.92f, 0f), MatLib.Opaque, null, null, false);
        }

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
                Vector3 mp = WorldBiomes.MonolithWorldPos(k);
                mp.y = Grid.HeightAt(mp.x, mp.z);
                GameObject go = MeshKit.MeshObject("Monolith" + k, holder, b.Build("Monolith" + k), mp, MatLib.OpaqueStone);
                go.transform.localRotation = Quaternion.Euler((Cfg.Hash01(k, seed, 8) - 0.5f) * 7f, Cfg.Hash01(k, seed, 9) * 360f, (Cfg.Hash01(k, seed, 10) - 0.5f) * 7f);
            }
        }

        public void EnsureChunksAround(Vector3 pos)
        {
            if (chunkView != null) chunkView.EnsureImmediateAround(pos);
        }

        public void RefreshCell(int ix, int iz)
        {
            if (chunkView != null) chunkView.RefreshCell(ix, iz);
        }

        public bool HasCropVisual(int ix, int iz)
        {
            return chunkView != null && chunkView.HasCropVisual(ix, iz);
        }

        public void RebuildAll()
        {
            for (int i = 0; i < fires.Count; i++) fires[i] = null;
            fires.Clear();
            Vector3 focus = Game != null && Game.Player != null ? Game.Player.Pos : Cfg.CampCenter;
            if (chunkView != null) chunkView.RebuildAll(focus);
        }

        // ------------------------------------------------------------------ object FX hooklari
        public void NotifyObjectCreated(GameObject go, int ix, int iz, ObjType o)
        {
            if (go == null) return;
            if (o == ObjType.Campfire) AddCampfireFx(go, ix, iz);
            else if (o == ObjType.Lantern) AddLanternFx(go, ix, iz);
        }

        public void NotifyObjectRemoved(GameObject go)
        {
            if (go != null) RemoveFireFx(go);
        }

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
                if (fires[i] == null || fires[i].root == go.transform) fires.RemoveAt(i);
        }

        // ------------------------------------------------------------------ ates bocekleri
        void BuildFireflies()
        {
            ffRoot = new GameObject("Fireflies").transform;
            ffRoot.SetParent(root, false);
            int n = 38;
            fireflies = new GameObject[n];
            ffPos = new Vector3[n]; ffTarget = new Vector3[n];
            ffPhase = new float[n]; ffSpeed = new float[n]; ffWob = new float[n];
            Vector3 focus = GetFocus();
            for (int i = 0; i < n; i++)
            {
                fireflies[i] = MeshKit.BoxObject("ff", ffRoot, Vector3.zero, Vector3.one * 0.15f, Color.black, 0f, H("eeff8a"), false, MatLib.Unlit);
                fireflies[i].SetActive(false);
                ffPhase[i] = Random.value * 10f;
                ffSpeed[i] = Random.Range(0.5f, 1.1f);
                ffWob[i] = Random.Range(0.6f, 1.4f);
                ffPos[i] = RandomAround(focus, 2f, 7.5f);
                ffTarget[i] = RandomAround(focus, 2f, 7.5f);
            }
        }

        Vector3 GetFocus()
        {
            if (Game != null && Game.State != GameState.Title && Game.Player != null) return Game.Player.Pos;
            return Cfg.CampCenter;
        }

        Vector3 RandomAround(Vector3 center, float minR, float maxR)
        {
            float a = Random.value * Mathf.PI * 2f;
            float r = Random.Range(minR, maxR);
            float lim = Cfg.N * 0.5f - 3.5f;
            float x = Mathf.Clamp(center.x + Mathf.Cos(a) * r, -lim, lim);
            float z = Mathf.Clamp(center.z + Mathf.Sin(a) * r, -lim, lim);
            return new Vector3(x, Grid != null ? Grid.HeightAt(x, z) : 0f, z);
        }

        void Update()
        {
            if (root == null || Clock == null) return;
            float dt = Time.deltaTime;
            float night = Clock.NightAmount;
            float now = Time.time;
            Vector3 focus = GetFocus();
            if (chunkView != null)
            {
                chunkView.Tick(focus);
                chunkView.AnimateWater(now);
            }

            for (int f = 0; f < fires.Count; f++)
            {
                CampfireFx fx = fires[f];
                if (fx == null || fx.root == null) continue;
                if (!fx.root.gameObject.activeInHierarchy) continue;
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
                    Particles.Emit(fx.root.position + new Vector3(0f, 0.45f, 0f), H("ffb23c"), 1, 0.25f, 1.1f, 0.065f, -0.9f, 1.2f);
            }

            bool show = night > 0.15f;
            if (ffRoot != null && ffRoot.gameObject.activeSelf != show) ffRoot.gameObject.SetActive(show);
            if (show)
            {
                float alpha = Mathf.Clamp01((night - 0.15f) * 3f);
                for (int i = 0; i < fireflies.Length; i++)
                {
                    Vector3 to = ffTarget[i] - ffPos[i];
                    to.y = 0f;
                    if (to.sqrMagnitude < 0.36f) { ffTarget[i] = RandomAround(focus, 2f, 7.5f); to = ffTarget[i] - ffPos[i]; to.y = 0f; }
                    Vector3 dir = to.sqrMagnitude > 0.001f ? to.normalized : Vector3.zero;
                    Vector3 next = ffPos[i] + dir * ffSpeed[i] * dt;
                    next.y = Grid != null ? Grid.HeightAt(next.x, next.z) : 0f;
                    ffPos[i] = next;
                    float ph = now * ffWob[i] + ffPhase[i];
                    fireflies[i].transform.position = ffPos[i] + new Vector3(Mathf.Sin(ph * 1.7f) * 0.45f, 0.55f + Mathf.Sin(ph * 2.3f) * 0.3f, Mathf.Cos(ph * 1.3f) * 0.45f);
                    float blink = 0.62f + 0.38f * Mathf.Max(0f, Mathf.Sin(ph * 2.9f));
                    MatLib.Set(fireflies[i].GetComponent<Renderer>(), Color.black, H("eeff8a") * (blink * alpha * 1.4f));
                }
            }
        }
    }
}
