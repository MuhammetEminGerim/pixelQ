using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    /// <summary>Ambient swimming pond fish silhouettes, leaping fish arcs, and expanding ripple/wake trails (also serves as future fishing hotspots).</summary>
    public class PondFishSystem : MonoBehaviour
    {
        public static PondFishSystem I { get; private set; }

        sealed class Fish
        {
            public Transform root;
            public Renderer shadowR, jumpR;
            public Vector3 pos, target;
            public float speed, heading, phase, wakeCd, jumpCd, jumpT, jumpDur;
            public bool jumping, active;
            public Vector3 jumpStart, jumpEnd;
            public readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        }

        sealed class Wake
        {
            public Transform tr;
            public Renderer r;
            public float t, dur, scale;
            public bool active;
            public readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        }

        const int MaxFish = 6;
        const int MaxWakes = 18;
        const float ScanRange = 22f;

        GameBootstrap game;
        WorldGrid grid;
        Transform root;
        Texture2D shadowTex, jumpTex;
        PixelFxAsset.Clip rippleClip;
        readonly List<Fish> fishPool = new List<Fish>(MaxFish);
        readonly List<Wake> wakePool = new List<Wake>(MaxWakes);
        readonly List<Vector2Int> deepCells = new List<Vector2Int>(128);
        float scanCd;
        int fishCount;

        public int ActiveCount { get { return fishCount; } }
        public int Capacity { get { return MaxFish; } }
        public bool Ready { get { return shadowTex != null && jumpTex != null && fishPool.Count == MaxFish; } }

        public void Init(GameBootstrap g)
        {
            I = this;
            game = g;
            grid = g.Grid;
            root = new GameObject("PondFishRoot").transform;
            root.SetParent(transform, false);
            rippleClip = PixelFxAsset.Get("water/ripples");
            shadowTex = BuildShadowFishTex();
            jumpTex = BuildJumpFishTex();
            Material shMat = new Material(MatLib.SpriteBlend(shadowTex)) { name = "FishShadowMat", renderQueue = 3010 };
            Material jpMat = new Material(MatLib.SpriteBlend(jumpTex)) { name = "FishJumpMat", renderQueue = 3025 };
            Material rpMat = rippleClip != null ? new Material(MatLib.SpriteBlend(rippleClip.tex)) { name = "FishWakeMat", renderQueue = 3015 } : shMat;

            for (int i = 0; i < MaxFish; i++)
            {
                var fr = new GameObject("Fish" + i).transform;
                fr.SetParent(root, false);
                var sh = NewQuad("Shadow", fr, PixelSprites.UnitGroundQuad, shMat, new Vector3(0.76f, 1f, 0.46f));
                sh.transform.localPosition = new Vector3(0f, 0.024f, 0f);
                var jp = NewQuad("Jump", fr, PixelSprites.UnitSpriteQuad, jpMat, new Vector3(0.54f, 0.38f, 1f));
                jp.gameObject.SetActive(false);
                fr.gameObject.SetActive(false);
                fishPool.Add(new Fish { root = fr, shadowR = sh, jumpR = jp });
            }

            for (int i = 0; i < MaxWakes; i++)
            {
                var w = NewQuad("Wake" + i, root, PixelSprites.UnitGroundQuad, rpMat, Vector3.one);
                w.gameObject.SetActive(false);
                wakePool.Add(new Wake { tr = w.transform, r = w });
            }
            Rescan(Cfg.CampCenter);
        }

        static Renderer NewQuad(string name, Transform parent, Mesh mesh, Material mat, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }

        static bool IsDeepWater(WorldGrid g, int ix, int iz)
        {
            if (g == null || !g.InPlay(ix, iz) || g.terrain[g.Idx(ix, iz)] != Terrain.Water) return false;
            return g.terrain[g.Idx(ix + 1, iz)] == Terrain.Water
                && g.terrain[g.Idx(ix - 1, iz)] == Terrain.Water
                && g.terrain[g.Idx(ix, iz + 1)] == Terrain.Water
                && g.terrain[g.Idx(ix, iz - 1)] == Terrain.Water;
        }

        public void Rescan(Vector3 center)
        {
            deepCells.Clear();
            if (grid == null) return;
            Vector2Int cc = Cfg.CellOf(center);
            int r = Mathf.RoundToInt(ScanRange);
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int ix = cc.x + dx, iz = cc.y + dz;
                    if (IsDeepWater(grid, ix, iz)) deepCells.Add(new Vector2Int(ix, iz));
                }
        }

        /// <summary>Future fishing hook: finds an active swimming/jumping fish spot within range.</summary>
        public bool TryGetActiveFishSpot(Vector3 nearPos, float maxDist, out Vector3 fishPos)
        {
            fishPos = Vector3.zero;
            float best = maxDist * maxDist;
            bool found = false;
            for (int i = 0; i < fishPool.Count; i++)
            {
                Fish f = fishPool[i];
                if (!f.active) continue;
                float d2 = (f.pos.x - nearPos.x) * (f.pos.x - nearPos.x) + (f.pos.z - nearPos.z) * (f.pos.z - nearPos.z);
                if (d2 < best) { best = d2; fishPos = f.pos; found = true; }
            }
            return found;
        }

        /// <summary>Triggers a visible fish jump + ripple ring near a point (used by showcases and weather bursts).</summary>
        public bool ForceJumpNear(Vector3 center)
        {
            Rescan(center);
            if (deepCells.Count == 0) return false;
            Vector2Int best = deepCells[0];
            float bestD = float.MaxValue;
            for (int i = 0; i < deepCells.Count; i++)
            {
                Vector3 p = Cfg.CellCenter(deepCells[i].x, deepCells[i].y);
                float d = (p.x - center.x) * (p.x - center.x) + (p.z - center.z) * (p.z - center.z);
                if (d < bestD) { bestD = d; best = deepCells[i]; }
            }
            Fish f = fishPool[0];
            f.active = true;
            f.pos = Cfg.CellCenter(best.x, best.y);
            f.root.gameObject.SetActive(true);
            StartJump(f);
            SpawnWake(f.pos, 1.35f, 0.95f);
            return true;
        }

        void SpawnWake(Vector3 p, float scale = 1.0f, float dur = 0.85f)
        {
            if (rippleClip == null) return;
            for (int i = 0; i < wakePool.Count; i++)
            {
                Wake w = wakePool[i];
                if (w.active) continue;
                w.active = true;
                w.t = 0f;
                w.dur = dur;
                w.scale = scale;
                w.tr.position = new Vector3(p.x, 0.028f, p.z);
                w.tr.localScale = new Vector3(scale, 1f, scale * 0.58f);
                w.tr.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                w.r.gameObject.SetActive(true);
                return;
            }
        }

        void StartJump(Fish f)
        {
            Vector3 dir = new Vector3(Mathf.Cos(f.heading * Mathf.Deg2Rad), 0f, Mathf.Sin(f.heading * Mathf.Deg2Rad));
            Vector3 end = f.pos + dir * Random.Range(0.7f, 1.25f);
            Vector2Int ec = Cfg.CellOf(end);
            if (!IsDeepWater(grid, ec.x, ec.y)) end = f.pos - dir * 0.4f;
            if (!IsDeepWater(grid, Cfg.CellOf(end).x, Cfg.CellOf(end).y)) end = f.pos;
            f.jumping = true;
            f.jumpT = 0f;
            f.jumpDur = 0.62f;
            f.jumpStart = f.pos;
            f.jumpEnd = end;
            f.shadowR.gameObject.SetActive(false);
            f.jumpR.gameObject.SetActive(true);
            SpawnWake(f.pos, 1.25f, 0.9f);
        }

        Vector3 PickTarget(Vector3 from)
        {
            if (deepCells.Count == 0) return from;
            for (int tries = 0; tries < 10; tries++)
            {
                Vector2Int c = deepCells[Random.Range(0, deepCells.Count)];
                Vector3 p = Cfg.CellCenter(c.x, c.y);
                float d = (p.x - from.x) * (p.x - from.x) + (p.z - from.z) * (p.z - from.z);
                if (d >= 2.2f && d <= 49f) return p;
            }
            Vector2Int fb = deepCells[Random.Range(0, deepCells.Count)];
            return Cfg.CellCenter(fb.x, fb.y);
        }

        public void Tick(float dt)
        {
            if (game == null || grid == null || game.Cam == null) return;
            Vector3 focus = game.State == GameState.Title ? Cfg.CampCenter : (game.Player != null ? game.Player.Pos : Cfg.CampCenter);
            scanCd -= dt;
            if (scanCd <= 0f) { scanCd = 2.0f; Rescan(focus); }

            bool rainy = game.Weather != null && (game.Weather.Current == WeatherKind.Rainy || game.Weather.Current == WeatherKind.Stormy);
            float night = game.Clock != null ? game.Clock.NightAmount : 0f;
            float speedMul = Mathf.Lerp(1f, 0.65f, night);
            float jumpInterval = rainy ? Random.Range(3.2f, 5.8f) : Mathf.Lerp(Random.Range(4.8f, 9.2f), Random.Range(7.5f, 13f), night);
            Quaternion camRot = game.Cam.transform.rotation;

            fishCount = 0;
            for (int i = 0; i < fishPool.Count; i++)
            {
                Fish f = fishPool[i];
                if (!f.active)
                {
                    if (deepCells.Count == 0) continue;
                    Vector2Int sc = deepCells[Random.Range(0, deepCells.Count)];
                    f.pos = Cfg.CellCenter(sc.x, sc.y);
                    f.target = PickTarget(f.pos);
                    f.heading = Random.Range(0f, 360f);
                    f.speed = Random.Range(0.55f, 0.92f);
                    f.phase = Random.Range(0f, 10f);
                    f.wakeCd = Random.Range(0.6f, 1.4f);
                    f.jumpCd = Random.Range(2.5f, 7.5f);
                    f.jumping = false;
                    f.active = true;
                    f.shadowR.gameObject.SetActive(true);
                    f.jumpR.gameObject.SetActive(false);
                    f.root.gameObject.SetActive(true);
                }

                float df = (f.pos.x - focus.x) * (f.pos.x - focus.x) + (f.pos.z - focus.z) * (f.pos.z - focus.z);
                if (!f.jumping && df > (ScanRange + 6f) * (ScanRange + 6f))
                {
                    f.active = false;
                    f.root.gameObject.SetActive(false);
                    continue;
                }

                fishCount++;
                f.phase += dt * 5.2f * speedMul;
                if (f.jumping)
                {
                    f.jumpT += dt;
                    float u = Mathf.Clamp01(f.jumpT / f.jumpDur);
                    Vector3 p = Vector3.Lerp(f.jumpStart, f.jumpEnd, u);
                    float y = Mathf.Sin(u * Mathf.PI) * 0.62f;
                    f.pos = p;
                    f.root.position = new Vector3(p.x, 0.02f, p.z);
                    f.jumpR.transform.position = new Vector3(p.x, 0.04f + y, p.z);
                    bool flipX = (f.jumpEnd.x - f.jumpStart.x) < -0.02f;
                    float arcTilt = Mathf.Lerp(flipX ? -42f : 42f, flipX ? 48f : -48f, u);
                    f.jumpR.transform.rotation = camRot * Quaternion.Euler(0f, 0f, arcTilt);
                    f.mpb.Clear();
                    f.mpb.SetTexture("_MainTex", jumpTex);
                    f.mpb.SetVector("_MainTex_ST", flipX ? new Vector4(-1f, 1f, 1f, 0f) : new Vector4(1f, 1f, 0f, 0f));
                    f.mpb.SetColor("_BaseColor", Color.white);
                    f.mpb.SetColor("_Emission", new Color(0.08f, 0.14f, 0.18f) * (0.4f + 0.6f * night));
                    f.jumpR.SetPropertyBlock(f.mpb);
                    if (u >= 1f)
                    {
                        f.jumping = false;
                        f.jumpR.gameObject.SetActive(false);
                        f.shadowR.gameObject.SetActive(true);
                        f.jumpCd = jumpInterval;
                        f.target = PickTarget(f.pos);
                        SpawnWake(f.pos, 1.48f, 1.0f);
                        PixelVfxSystem.Play(VfxKind.WaterSplash, f.pos + Vector3.up * 0.08f, Color.white, 0.9f, 0.36f);
                    }
                    continue;
                }

                Vector3 to = f.target - f.pos; to.y = 0f;
                if (to.sqrMagnitude < 0.25f) f.target = PickTarget(f.pos);
                else
                {
                    float want = Mathf.Atan2(to.z, to.x) * Mathf.Rad2Deg;
                    f.heading = Mathf.MoveTowardsAngle(f.heading, want, 65f * dt);
                    Vector3 step = new Vector3(Mathf.Cos(f.heading * Mathf.Deg2Rad), 0f, Mathf.Sin(f.heading * Mathf.Deg2Rad)) * f.speed * speedMul * dt;
                    Vector3 np = f.pos + step;
                    Vector2Int nc = Cfg.CellOf(np);
                    if (IsDeepWater(grid, nc.x, nc.y)) f.pos = np;
                    else f.target = PickTarget(f.pos);
                }

                f.root.position = new Vector3(f.pos.x, 0.01f, f.pos.z);
                f.shadowR.transform.localRotation = Quaternion.Euler(0f, -f.heading, 0f);
                int frame = ((int)f.phase) & 1;
                float alpha = Mathf.Lerp(0.74f, 0.46f, night);
                f.mpb.Clear();
                f.mpb.SetTexture("_MainTex", shadowTex);
                f.mpb.SetVector("_MainTex_ST", new Vector4(0.5f, 1f, frame * 0.5f, 0f));
                f.mpb.SetColor("_BaseColor", new Color(1f, 1f, 1f, alpha));
                f.shadowR.SetPropertyBlock(f.mpb);

                f.wakeCd -= dt;
                if (f.wakeCd <= 0f) { f.wakeCd = Random.Range(1.05f, 1.65f); SpawnWake(f.pos, 0.85f, 0.78f); }
                f.jumpCd -= dt;
                if (f.jumpCd <= 0f) StartJump(f);
            }

            // Update expanding wake / splash ripple pool
            if (rippleClip == null) return;
            for (int i = 0; i < wakePool.Count; i++)
            {
                Wake w = wakePool[i];
                if (!w.active) continue;
                w.t += dt;
                if (w.t >= w.dur) { w.active = false; w.r.gameObject.SetActive(false); continue; }
                float u = w.t / w.dur;
                int frame = Mathf.Clamp(Mathf.FloorToInt(u * rippleClip.frames), 0, rippleClip.frames - 1);
                float grow = Mathf.Lerp(0.55f, 1.35f, u) * w.scale;
                w.tr.localScale = new Vector3(grow, 1f, grow * 0.58f);
                w.mpb.Clear();
                w.mpb.SetTexture("_MainTex", rippleClip.tex);
                w.mpb.SetVector("_MainTex_ST", PixelFxAsset.FrameST(rippleClip, frame));
                w.mpb.SetColor("_BaseColor", new Color(1f, 1f, 1f, (1f - u) * 0.85f));
                w.mpb.SetColor("_Emission", new Color(0.08f, 0.16f, 0.22f) * (1f - u) * 0.6f);
                w.r.SetPropertyBlock(w.mpb);
            }
        }

        static Texture2D BuildShadowFishTex()
        {
            const int w = 32, h = 10;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "FishShadow" };
            var px = new Color32[w * h];
            Color32 dark = new Color32(20, 48, 68, 220);
            Color32 mid = new Color32(30, 68, 92, 185);
            for (int f = 0; f < 2; f++)
            {
                int ox = f * 16;
                int tailShift = f == 0 ? 0 : 1;
                string[] rows = {
                    "................",
                    "......##........",
                    "....######......",
                    "..##########....",
                    "##############..",
                    "###############.",
                    "..##########....",
                    "....######......",
                    "......##........",
                    "................"
                };
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        if (rows[y][x] != '#') continue;
                        int xx = x;
                        int yy = y;
                        if (x <= 3) yy = Mathf.Clamp(y + tailShift - (f == 1 ? 0 : 0), 0, h - 1);
                        if (x <= 2 && f == 1) yy = Mathf.Clamp(y - 1, 0, h - 1);
                        px[(h - 1 - yy) * w + ox + xx] = (y >= 3 && y <= 6 && x >= 5 && x <= 11) ? dark : mid;
                    }
            }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        static Texture2D BuildJumpFishTex()
        {
            const int w = 24, h = 14;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "FishJump" };
            string[] art = {
                "........................",
                "..........oooo..........",
                "........oodbbdoo........",
                "......ooodbbbbddoo......",
                ".oo..oodbbbbbccbbdoo....",
                "oddooodbbbbcckccbbbdo...",
                "odbdobbbbbbbccccbbbbdo..",
                "odbdobbbbbbccccccbbbbo..",
                "oddooodbbcccccccccbbdo..",
                ".oo..ooccccccccccbboo...",
                "......oocccccccbboo.....",
                "........ooccbooo........",
                "..........oo............",
                "........................"
            };
            Color32 o = new Color32(27, 24, 40, 255);
            Color32 d = new Color32(46, 114, 150, 255);
            Color32 b = new Color32(92, 182, 212, 255);
            Color32 c = new Color32(228, 240, 236, 255);
            Color32 k = new Color32(27, 24, 40, 255);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    char ch = art[y][x];
                    if (ch == 'o') px[(h - 1 - y) * w + x] = o;
                    else if (ch == 'd') px[(h - 1 - y) * w + x] = d;
                    else if (ch == 'b') px[(h - 1 - y) * w + x] = b;
                    else if (ch == 'c') px[(h - 1 - y) * w + x] = c;
                    else if (ch == 'k') px[(h - 1 - y) * w + x] = k;
                }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }
    }
}
