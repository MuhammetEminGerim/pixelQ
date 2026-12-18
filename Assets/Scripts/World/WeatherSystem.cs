using UnityEngine;
using UnityEngine.Rendering;
namespace Filiz
{
    public enum WeatherKind : byte { Sunny = 0, Breezy = 1, Rainy = 2, Stormy = 3 }
    /// <summary>TASK-04B: Sunny/Breezy/Rainy/Stormy weather with rain auto-watering + 2D PixelFX layers.</summary>
    public class WeatherSystem : MonoBehaviour
    {
        public static WeatherSystem I;
        public WeatherKind Current { get; private set; }
        public float LightningFlash { get; private set; }
        public int LastWatered { get; private set; }
        public bool IsRaining { get { return Current == WeatherKind.Rainy || Current == WeatherKind.Stormy; } }
        const int SplashCount = 10, RippleCount = 4, ButterflyCount = 6;
        class Slot { public Transform tr; public MeshRenderer mr; public MaterialPropertyBlock mpb = new MaterialPropertyBlock(); public bool active; public float t, life; }
        GameBootstrap game;
        DayNight clock;
        WorldGrid grid;
        Material mat;
        Mesh quad, groundQuad;
        Transform overlayTr, nightTr;
        MeshRenderer overlayMr, nightMr;
        MaterialPropertyBlock overlayMpb = new MaterialPropertyBlock(), nightMpb = new MaterialPropertyBlock();
        PixelFxAsset.Clip leavesClip, rainClip, stormClip, firefliesClip, splashClip, rippleClip, butterflyClip;
        readonly Slot[] splashes = new Slot[SplashCount];
        readonly Slot[] ripples = new Slot[RippleCount];
        readonly Slot[] butterflies = new Slot[ButterflyCount];
        float splashTimer, lightningTimer;
        bool lightningWasOn;
        int tick;
        public void Init(GameBootstrap g)
        {
            I = this; game = g;
            clock = g != null ? g.Clock : null;
            grid = g != null ? g.Grid : null;
            gameObject.name = "Weather";
            mat = new Material(Resources.Load<Shader>("Shaders/FilizSkySprite")) { name = "WeatherFxMat" };
            quad = BuildQuad(false); groundQuad = BuildQuad(true);
            leavesClip = PixelFxAsset.Get("weather/falling-leaves");
            rainClip = PixelFxAsset.Get("weather/rain");
            stormClip = PixelFxAsset.Get("weather/storm");
            firefliesClip = PixelFxAsset.Get("weather/fireflies");
            splashClip = PixelFxAsset.Get("water/rain-splash");
            rippleClip = PixelFxAsset.Get("water/ripples");
            butterflyClip = PixelFxAsset.Get("critters/butterfly");
            overlayTr = MakeQuad("WeatherOverlay", quad, out overlayMr);
            nightTr = MakeQuad("WeatherFireflies", quad, out nightMr);
            nightMr.gameObject.SetActive(false);
            for (int i = 0; i < SplashCount; i++) splashes[i] = MakeSlot("RainSplash" + i, quad, 0.85f, 0.38f, false);
            for (int i = 0; i < RippleCount; i++) ripples[i] = MakeSlot("WeatherRipple" + i, groundQuad, 1.55f, 0.66f, true);
            for (int i = 0; i < ButterflyCount; i++) butterflies[i] = MakeSlot("Butterfly" + i, quad, 0.62f, 0.43f, false);
            SetWeather(WeatherKind.Sunny, true);
        }
        void OnDestroy()
        {
            if (mat != null) Destroy(mat);
            if (quad != null) Destroy(quad);
            if (groundQuad != null) Destroy(groundQuad);
            if (I == this) I = null;
        }
        static Mesh BuildQuad(bool ground)
        {
            var m = new Mesh { name = ground ? "WeatherGroundQuad" : "WeatherQuad" };
            m.vertices = ground
                ? new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) }
                : new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f) };
            m.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateBounds();
            return m;
        }
        Transform MakeQuad(string name, Mesh mesh, out MeshRenderer mr)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var mf = go.AddComponent<MeshFilter>(); mf.sharedMesh = mesh;
            mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.SetPropertyBlock(overlayMpb);
            return go.transform;
        }
        Slot MakeSlot(string name, Mesh mesh, float w, float h, bool ground)
        {
            var s = new Slot();
            s.tr = MakeQuad(name, mesh, out s.mr);
            s.tr.localScale = ground ? new Vector3(w, 1f, h) : new Vector3(w, h, 1f);
            s.mr.gameObject.SetActive(false);
            return s;
        }
        public WeatherKind RollDailyWeather(int seed, int day)
        {
            if (day <= 1) return WeatherKind.Sunny;
            float r = Cfg.Hash01(seed, day, 977);
            if (r < 0.40f) return WeatherKind.Sunny;
            if (r < 0.65f) return WeatherKind.Breezy;
            if (r < 0.90f) return WeatherKind.Rainy;
            return WeatherKind.Stormy;
        }
        public void OnNewDay(int seed, int day) { SetWeather(RollDailyWeather(seed, day)); }
        public void SetWeather(WeatherKind kind, bool silent = false)
        {
            Current = kind;
            ApplyTint();
            if (kind == WeatherKind.Rainy || kind == WeatherKind.Stormy)
            {
                int n = AutoWater();
                if (n > 0 && !silent && game != null) game.Toast(Loc.T("t_rain_water"));
            }
            if (kind != WeatherKind.Stormy)
            {
                LightningFlash = 0f; lightningTimer = 0f;
                if (clock != null) { clock.LightningFlash = 0f; clock.Apply(); }
            }
            else if (lightningTimer <= 0f) lightningTimer = 2.4f;
        }
        void ApplyTint()
        {
            if (clock == null) return;
            float overcast = Current == WeatherKind.Rainy ? 0.42f : Current == WeatherKind.Stormy ? 0.62f : 0f;
            clock.WeatherAmbientTint = new Color(0.84f, 0.89f, 0.98f);
            clock.WeatherOvercast = overcast;
            clock.LightningFlash = Current == WeatherKind.Stormy ? LightningFlash : 0f;
            clock.Apply();
        }
        int AutoWater()
        {
            if (grid == null) return 0;
            int n = 0;
            for (int i = 0; i < grid.terrain.Length; i++)
            {
                if (grid.terrain[i] != Terrain.Tilled || grid.watered[i]) continue;
                grid.watered[i] = true; n++;
                if (game != null && game.View != null) game.View.RefreshCell(i % Cfg.N, i / Cfg.N);
            }
            LastWatered = n;
            return n;
        }
        public void Tick(float dt)
        {
            if (mat == null) return;
            tick++;
            float now = Time.time;
            Camera cam = game != null ? game.Cam : null;
            if (cam == null) return;
            Vector3 focus = game != null ? game.Focus : Cfg.CampCenter;
            if (Current == WeatherKind.Stormy)
            {
                lightningTimer -= dt;
                if (lightningTimer <= 0f) { LightningFlash = 1f; lightningTimer = Random.Range(3.2f, 6.0f); }
            }
            if (LightningFlash > 0f || lightningWasOn)
            {
                LightningFlash = Mathf.Max(0f, LightningFlash - dt * 4.6f);
                if (clock != null) { clock.LightningFlash = LightningFlash; clock.Apply(); }
                lightningWasOn = LightningFlash > 0f;
            }
            float w = cam.orthographicSize * 2.25f * cam.aspect, h = cam.orthographicSize * 2.25f;
            Vector3 op = cam.transform.position + cam.transform.forward * 6f;
            Quaternion orot = cam.transform.rotation;
            overlayTr.SetPositionAndRotation(op, orot); overlayTr.localScale = new Vector3(w, h, 1f);
            nightTr.SetPositionAndRotation(op, orot); nightTr.localScale = new Vector3(w, h, 1f);
            PixelFxAsset.Clip primary = null;
            float primaryAlpha = 0f, primarySpeed = 1f;
            if (Current == WeatherKind.Breezy) { primary = leavesClip; primaryAlpha = 0.78f; }
            else if (Current == WeatherKind.Rainy) { primary = rainClip; primaryAlpha = 0.85f; }
            else if (Current == WeatherKind.Stormy) { primary = stormClip; primaryAlpha = 0.92f; primarySpeed = 1.25f; }
            SetOverlay(overlayMr, overlayMpb, primary, primaryAlpha, now, primarySpeed);
            float night = clock != null ? clock.NightAmount : 0f;
            bool showNight = night > 0.25f && Current != WeatherKind.Stormy;
            SetOverlay(nightMr, nightMpb, showNight ? firefliesClip : null, showNight ? Mathf.Clamp01(night * 0.9f) : 0f, now, 1f);
            UpdateButterflies(focus, orot, now);
            UpdateRain(focus, orot, now, dt);
        }
        void SetOverlay(MeshRenderer mr, MaterialPropertyBlock mpb, PixelFxAsset.Clip clip, float alpha, float time, float speed)
        {
            bool on = clip != null && alpha > 0.01f;
            if (mr.gameObject.activeSelf != on) mr.gameObject.SetActive(on);
            if (!on) return;
            int f = PixelFxAsset.PlaybackFrame(clip, time * speed);
            mpb.SetTexture("_MainTex", clip.tex);
            mpb.SetVector("_MainTex_ST", PixelFxAsset.FrameST(clip, f));
            mpb.SetColor("_BaseColor", new Color(1f, 1f, 1f, alpha));
            mpb.SetColor("_Emission", Color.black);
            mr.SetPropertyBlock(mpb);
        }
        void ApplySlot(Slot s, PixelFxAsset.Clip clip, int frame, float mirror, float alpha)
        {
            s.mpb.SetTexture("_MainTex", clip.tex);
            s.mpb.SetVector("_MainTex_ST", PixelFxAsset.FrameST(clip, frame, mirror));
            s.mpb.SetColor("_BaseColor", new Color(1f, 1f, 1f, alpha));
            s.mpb.SetColor("_Emission", new Color(0.12f, 0.14f, 0.16f, 0f));
            s.mr.SetPropertyBlock(s.mpb);
        }
        void UpdateButterflies(Vector3 focus, Quaternion camRot, float now)
        {
            bool on = Current == WeatherKind.Breezy && butterflyClip != null;
            for (int i = 0; i < butterflies.Length; i++)
            {
                Slot s = butterflies[i];
                if (s.mr.gameObject.activeSelf != on) s.mr.gameObject.SetActive(on);
                if (!on) continue;
                float ph = now * (0.55f + (i % 3) * 0.12f) + i * 1.7f, r = 2.4f + (i % 4) * 1.15f, baseA = i * 1.05f + now * 0.18f;
                float x = focus.x + Mathf.Cos(baseA) * r + Mathf.Sin(ph * 1.3f) * 0.55f;
                float z = focus.z + Mathf.Sin(baseA) * r + Mathf.Cos(ph * 1.1f) * 0.55f;
                s.tr.SetPositionAndRotation(new Vector3(x, 0.75f + Mathf.Sin(ph * 2.1f) * 0.34f, z), camRot);
                int f = PixelFxAsset.PlaybackFrame(butterflyClip, now + i * 0.17f);
                ApplySlot(s, butterflyClip, f, (i & 1) == 0 ? 1f : -1f, 0.96f);
            }
        }
        Slot FindInactive(Slot[] arr)
        {
            for (int i = 0; i < arr.Length; i++) if (!arr[i].active && !arr[i].mr.gameObject.activeSelf) return arr[i];
            return null;
        }
        void UpdateRain(Vector3 focus, Quaternion camRot, float now, float dt)
        {
            bool raining = IsRaining && splashClip != null, storm = Current == WeatherKind.Stormy;
            if (raining)
            {
                splashTimer -= dt;
                if (splashTimer <= 0f)
                {
                    splashTimer = storm ? 0.055f : 0.095f;
                    Slot s = FindInactive(splashes);
                    Vector3 p;
                    if (s != null && TryPickGround(focus, out p))
                    {
                        s.active = true; s.t = 0f; s.life = storm ? 0.24f : 0.36f;
                        s.tr.SetPositionAndRotation(p, camRot);
                        s.mr.gameObject.SetActive(true);
                    }
                }
            }
            for (int i = 0; i < splashes.Length; i++)
            {
                Slot s = splashes[i];
                if (!s.active) continue;
                s.t += dt;
                if (!raining || s.t >= s.life) { s.active = false; s.mr.gameObject.SetActive(false); continue; }
                int f = Mathf.Clamp((int)((s.t / s.life) * splashClip.frames), 0, splashClip.frames - 1);
                ApplySlot(s, splashClip, f, 1f, 0.92f);
            }
            UpdateRipples(focus, now, raining && rippleClip != null);
        }
        void UpdateRipples(Vector3 focus, float now, bool on)
        {
            for (int i = 0; i < ripples.Length; i++)
            {
                Slot s = ripples[i];
                if (!on) { s.active = false; if (s.mr.gameObject.activeSelf) s.mr.gameObject.SetActive(false); continue; }
                if (!s.active || Vector3.Distance(s.tr.position, focus) > 26f)
                {
                    Vector3 p;
                    s.active = TryPickWater(focus, i, out p);
                    if (s.active) s.tr.position = p;
                }
                if (!s.active) { if (s.mr.gameObject.activeSelf) s.mr.gameObject.SetActive(false); continue; }
                if (!s.mr.gameObject.activeSelf) s.mr.gameObject.SetActive(true);
                int f = PixelFxAsset.PlaybackFrame(rippleClip, now + i * 0.43f);
                ApplySlot(s, rippleClip, f, 1f, 0.72f);
            }
        }
        bool TryPickGround(Vector3 focus, out Vector3 p)
        {
            p = Vector3.zero;
            if (grid == null) return false;
            for (int k = 0; k < 10; k++)
            {
                float a = Random.value * Mathf.PI * 2f, r = Random.Range(1.6f, 7.0f);
                float x = focus.x + Mathf.Cos(a) * r, z = focus.z + Mathf.Sin(a) * r;
                Vector2Int c = Cfg.CellOf(new Vector3(x, 0f, z));
                if (!grid.InPlay(c.x, c.y)) continue;
                Terrain t = grid.terrain[grid.Idx(c.x, c.y)];
                if (t != Terrain.Grass && t != Terrain.Path) continue;
                p = new Vector3(x, 0.07f, z);
                return true;
            }
            return false;
        }
        bool TryPickWater(Vector3 focus, int seed, out Vector3 p)
        {
            p = Vector3.zero;
            if (grid == null) return false;
            Vector2Int fc = Cfg.CellOf(focus);
            for (int k = 0; k < 36; k++)
            {
                float a = Cfg.Hash01(tick + k, seed, 71) * Mathf.PI * 2f, r = 1.5f + Cfg.Hash01(seed, tick + k, 173) * 8.5f;
                int ix = fc.x + Mathf.RoundToInt(Mathf.Cos(a) * r), iz = fc.y + Mathf.RoundToInt(Mathf.Sin(a) * r);
                if (!grid.InPlay(ix, iz) || grid.terrain[grid.Idx(ix, iz)] != Terrain.Water) continue;
                p = Cfg.CellCenter(ix, iz); p.y = 0.03f;
                return true;
            }
            return false;
        }
    }
}
