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
            public Renderer flame;
            public Light light;
            public float phase;
            public bool isLantern;
            public PixelFxAsset.Clip clip;
            public MaterialPropertyBlock mpb;
        }
        class RippleFx { public Renderer r; public MaterialPropertyBlock mpb = new MaterialPropertyBlock(); public float phase; }
        readonly List<CampfireFx> fires = new List<CampfireFx>();
        readonly List<RippleFx> ripples = new List<RippleFx>(8);
        PixelFxAsset.Clip rippleClip;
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
            Grid = grid; Clock = clock; Game = game; worldSeed = seed;
            root = new GameObject("World").transform;
            Camera cam = Camera.main;
            if (cam == null) cam = FindObjectOfType<Camera>();
            if (cam != null) cam.backgroundColor = H("293d1f");
            BuildLandmarks(seed);
            chunkView = new ChunkWorldView();
            chunkView.Build(this, grid, clock, game, root, seed);
            chunkView.EnsureImmediateAround(Cfg.CampCenter);
            treeFade = gameObject.AddComponent<TreeOcclusionFade>();
            treeFade.Init(game, chunkView);
            BuildFireflies();
            BuildRipples();
        }

        void BuildLandmarks(int seed)
        {
            var holder = new GameObject("AncientStoneCircle").transform;
            holder.SetParent(root, false);
            for (int k = 0; k < WorldBiomes.MonolithCount; k++)
            {
                Vector3 mp = WorldBiomes.MonolithWorldPos(k);
                mp.y = 0f;
                GameObject go = PixelSprites.CreateCard("Monolith" + k, holder, PixelSprites.Camp, 2 + (k & 1), 1, 4, 2, 2.6f, 2.6f, true, true, 0.72f, true);
                go.transform.localPosition = mp;
            }
        }

        public void EnsureChunksAround(Vector3 pos) { if (chunkView != null) chunkView.EnsureImmediateAround(pos); }
        public void RefreshCell(int ix, int iz) { if (chunkView != null) chunkView.RefreshCell(ix, iz); }
        public bool HasCropVisual(int ix, int iz) { return chunkView != null && chunkView.HasCropVisual(ix, iz); }

        public void RebuildAll()
        {
            for (int i = 0; i < fires.Count; i++) fires[i] = null;
            fires.Clear();
            Vector3 focus = Game != null && Game.Player != null ? Game.Player.Pos : Cfg.CampCenter;
            if (chunkView != null) chunkView.RebuildAll(focus);
        }

        public void NotifyObjectCreated(GameObject go, int ix, int iz, ObjType o)
        {
            if (go == null) return;
            if (o == ObjType.Campfire) AddCampfireFx(go, ix, iz);
            else if (o == ObjType.Lantern) AddLanternFx(go, ix, iz);
        }

        public void NotifyObjectRemoved(GameObject go) { if (go != null) RemoveFireFx(go); }

        void AddCampfireFx(GameObject go, int ix, int iz)
        {
            var fx = new CampfireFx { root = go.transform, phase = (ix * 13 + iz * 7) * 0.73f };
            var lgo = new GameObject("FireLight");
            lgo.transform.SetParent(go.transform, false);
            lgo.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            Light l = lgo.AddComponent<Light>();
            l.type = LightType.Point; l.range = 8.5f; l.intensity = 2.4f;
            l.color = new Color(1f, 0.62f, 0.28f); l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel;
            fx.light = l;
            fx.clip = PixelFxAsset.Get("fire/campfire");
            if (fx.clip != null)
            {
                fx.mpb = new MaterialPropertyBlock();
                GameObject flameGo = PixelSprites.CreateCard("Flame", go.transform, fx.clip.tex, 0, 0, 1, 1, 1.32f, 1.32f, false, false);
                flameGo.transform.localPosition = new Vector3(0f, 0.24f, 0f);
                fx.flame = flameGo.transform.Find("Sprite").GetComponent<Renderer>();
            }
            else
            {
                GameObject flameGo = PixelSprites.CreateCard("Flame", go.transform, PixelSprites.Flame, 0, 0, 4, 1, 0.85f, 0.85f, false, false);
                flameGo.transform.localPosition = new Vector3(0f, 0.22f, 0f);
                fx.flame = flameGo.transform.Find("Sprite").GetComponent<Renderer>();
                PixelSprites.SetCell(fx.flame, 0, 0, 4, 1, false, Color.white, new Color(1f, 0.65f, 0.3f) * 0.85f);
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
            l.type = LightType.Point; l.range = 6.5f; l.intensity = 1.6f;
            l.color = new Color(1f, 0.76f, 0.42f); l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel;
            fx.light = l;
            fires.Add(fx);
        }

        void RemoveFireFx(GameObject go)
        {
            for (int i = fires.Count - 1; i >= 0; i--)
                if (fires[i] == null || fires[i].root == go.transform) fires.RemoveAt(i);
        }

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
                fireflies[i] = MeshKit.MeshObject("ff", ffRoot, MeshKit.Quad, Vector3.zero, MatLib.Unlit, Color.black, H("eeff8a"), false);
                fireflies[i].transform.localScale = new Vector3(0.18f, 1f, 0.18f);
                fireflies[i].SetActive(false);
                ffPhase[i] = Random.value * 10f; ffSpeed[i] = Random.Range(0.5f, 1.1f); ffWob[i] = Random.Range(0.6f, 1.4f);
                ffPos[i] = RandomAround(focus, 2f, 7.5f); ffTarget[i] = RandomAround(focus, 2f, 7.5f);
            }
        }

        static bool FarFrom(List<Vector2Int> list, int ix, int iz, float minD)
        {
            float d2 = minD * minD;
            for (int i = 0; i < list.Count; i++)
            {
                float dx = list[i].x - ix, dz = list[i].y - iz;
                if (dx * dx + dz * dz < d2) return false;
            }
            return true;
        }

        void BuildRipples()
        {
            rippleClip = PixelFxAsset.Get("water/ripples");
            if (rippleClip == null || Grid == null) return;
            var cells = new List<Vector2Int>(12);
            Vector2Int main = WorldBiomes.PondCenterCell;
            for (int k = 0; k < 14 && cells.Count < 5; k++)
            {
                float a = k * 137f * Mathf.Deg2Rad;
                int r = 6 + (k % 3) * 3;
                int ix = main.x + Mathf.RoundToInt(Mathf.Cos(a) * r), iz = main.y + Mathf.RoundToInt(Mathf.Sin(a) * r);
                if (Grid.InPlay(ix, iz) && Grid.terrain[Grid.Idx(ix, iz)] == Terrain.Water && FarFrom(cells, ix, iz, 4.5f)) cells.Add(new Vector2Int(ix, iz));
            }
            for (int iz = Cfg.Border + 4; iz < Cfg.N - Cfg.Border - 4 && cells.Count < 12; iz += 3)
                for (int ix = Cfg.Border + 4; ix < Cfg.N - Cfg.Border - 4 && cells.Count < 12; ix += 3)
                {
                    if (Grid.terrain[Grid.Idx(ix, iz)] != Terrain.Water) continue;
                    if (Cfg.Hash01(ix, iz, 911) > 0.35f || !FarFrom(cells, ix, iz, 7.5f)) continue;
                    cells.Add(new Vector2Int(ix, iz));
                }
            var rrRoot = new GameObject("PondRipples").transform;
            rrRoot.SetParent(root, false);
            for (int k = 0; k < cells.Count; k++)
            {
                Vector3 c = Cfg.CellCenter(cells[k].x, cells[k].y);
                GameObject go = PixelSprites.CreateFlatCard("Ripple", rrRoot, rippleClip.tex, 0, 0, 1, 1, 1.65f, 0.70f, false, (k * 37f) % 360f);
                go.transform.localPosition = new Vector3(c.x, 0.03f, c.z);
                ripples.Add(new RippleFx { r = go.GetComponent<Renderer>(), phase = k * 0.37f });
            }
        }

        Vector3 GetFocus()
        {
            if (Game != null && Game.State != GameState.Title && Game.Player != null) return Game.Player.Pos;
            return Cfg.CampCenter;
        }

        Vector3 RandomAround(Vector3 center, float minR, float maxR)
        {
            float a = Random.value * Mathf.PI * 2f, r = Random.Range(minR, maxR), lim = Cfg.N * 0.5f - 3.5f;
            float x = Mathf.Clamp(center.x + Mathf.Cos(a) * r, -lim, lim);
            float z = Mathf.Clamp(center.z + Mathf.Sin(a) * r, -lim, lim);
            return new Vector3(x, Grid != null ? Grid.HeightAt(x, z) : 0f, z);
        }

        void Update()
        {
            if (root == null || Clock == null) return;
            float dt = Time.deltaTime, night = Clock.NightAmount, now = Time.time;
            Vector3 focus = GetFocus();
            if (chunkView != null) { chunkView.Tick(focus); chunkView.AnimateWater(now); }

            for (int f = 0; f < fires.Count; f++)
            {
                CampfireFx fx = fires[f];
                if (fx == null || fx.root == null || !fx.root.gameObject.activeInHierarchy) continue;
                float t = now + fx.phase;
                if (fx.isLantern)
                {
                    if (fx.light != null) fx.light.intensity = Mathf.Lerp(0.25f, 2.3f, night) * (0.94f + 0.06f * Mathf.PerlinNoise(t * 2.3f, 0.4f));
                    continue;
                }
                if (fx.light != null) fx.light.intensity = Mathf.Lerp(0.7f, 3.0f, night) * (0.86f + 0.16f * Mathf.PerlinNoise(t * 3.1f, 0.5f));
                float fl = 0.82f + 0.18f * Mathf.PerlinNoise(t * 7.3f, 0.7f);
                if (fx.flame != null && Game != null && Game.Cam != null)
                    fx.flame.transform.rotation = Quaternion.LookRotation(Game.Cam.transform.forward, Vector3.up);
                if (fx.clip != null && fx.flame != null)
                {
                    int frame = PixelFxAsset.PlaybackFrame(fx.clip, t);
                    fx.mpb.SetTexture("_MainTex", fx.clip.tex);
                    fx.mpb.SetVector("_MainTex_ST", PixelFxAsset.FrameST(fx.clip, frame));
                    fx.mpb.SetColor("_BaseColor", Color.white);
                    fx.mpb.SetColor("_Emission", new Color(1f, 0.62f, 0.3f) * (0.5f + 0.5f * fl));
                    fx.flame.SetPropertyBlock(fx.mpb);
                }
                else if (fx.flame != null)
                {
                    int frame = ((int)(t * 10f)) & 3;
                    PixelSprites.SetCell(fx.flame, frame, 0, 4, 1, false, Color.white, new Color(1f, 0.65f, 0.3f) * fl);
                }
                if (Random.value < dt * 2.2f * Mathf.Lerp(0.4f, 1f, night))
                    Particles.Emit(fx.root.position + new Vector3(0f, 0.45f, 0f), H("ffb23c"), 1, 0.25f, 1.1f, 0.065f, -0.9f, 1.2f);
            }

            if (rippleClip != null)
            {
                for (int i = 0; i < ripples.Count; i++)
                {
                    RippleFx rp = ripples[i];
                    if (rp.r == null) continue;
                    int frame = PixelFxAsset.PlaybackFrame(rippleClip, now + rp.phase);
                    rp.mpb.SetTexture("_MainTex", rippleClip.tex);
                    rp.mpb.SetVector("_MainTex_ST", PixelFxAsset.FrameST(rippleClip, frame));
                    rp.mpb.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.72f));
                    rp.mpb.SetColor("_Emission", new Color(0.08f, 0.16f, 0.22f, 0f));
                    rp.r.SetPropertyBlock(rp.mpb);
                }
            }

            bool show = night > 0.15f;
            if (ffRoot != null && ffRoot.gameObject.activeSelf != show) ffRoot.gameObject.SetActive(show);
            if (!show) return;
            float alpha = Mathf.Clamp01((night - 0.15f) * 3f);
            for (int i = 0; i < fireflies.Length; i++)
            {
                Vector3 to = ffTarget[i] - ffPos[i]; to.y = 0f;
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
