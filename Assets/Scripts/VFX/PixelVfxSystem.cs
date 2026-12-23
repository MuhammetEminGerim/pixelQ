using UnityEngine;
using UnityEngine.Rendering;

namespace Filiz
{
    /// <summary>TASK-03: havuzlanmis billboard + zemine egik piksel VFX yayici (kare ici sifir ayirma).</summary>
    public class PixelVfxSystem : MonoBehaviour
    {
        public const int PoolSize = 48;
        public static PixelVfxSystem I;

        class Item
        {
            public Transform tr;
            public MeshRenderer mr;
            public MaterialPropertyBlock mpb;
            public VfxKind kind;
            public float t, life, scale, mirror;
            public Color tint;
            public bool active, billboard;
            public Quaternion rot;
            public int frame;
            public Texture2D[] frames;
            public PixelFxAsset.Clip clip;
        }

        Item[] pool;
        Material mat;
        int nextIdx;
        int activeCount;
        int totalPlayed;

        public int ActiveCount { get { return activeCount; } }
        public int TotalPlayed { get { return totalPlayed; } }
        public int Capacity { get { return pool != null ? pool.Length : 0; } }

        public void Init(GameBootstrap game)
        {
            I = this;
            gameObject.name = "PixelVfx";
            PixelVfxLibrary.EnsureBuilt();
            mat = new Material(Resources.Load<Shader>("Shaders/FilizSkySprite")) { name = "PixelVfxMat" };
            Mesh mesh = BuildQuad();
            pool = new Item[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject("vfx" + i);
                go.transform.SetParent(transform, false);
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                go.SetActive(false);
                pool[i] = new Item { tr = go.transform, mr = mr, mpb = new MaterialPropertyBlock(), frame = -1 };
            }
            nextIdx = 0;
            activeCount = 0;
            totalPlayed = 0;
        }

        void OnDestroy()
        {
            if (mat != null) Destroy(mat);
            if (I == this) I = null;
        }

        static Mesh BuildQuad()
        {
            var m = new Mesh { name = "VfxQuad" };
            m.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
            m.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateBounds();
            return m;
        }

        public static void Play(VfxKind kind, Vector3 pos, Color tint, float scale = 1f, float duration = 0.28f)
        {
            if (I != null) I.Spawn(kind, pos, tint, scale, duration);
        }

        public static void PlayClip(string clipId, Vector3 pos, Color tint, float scale = 2.0f, float duration = 0.36f, bool mirror = false)
        {
            if (I != null) I.SpawnClip(clipId, pos, tint, scale, duration, mirror);
        }

        public static void PlaySlash(Vector3 pos, float yawDeg, bool flip, bool crit)
        {
            if (I != null) I.Slash(pos, yawDeg, flip, crit);
        }

        Item Acquire(VfxKind kind)
        {
            Item chosen = null;
            for (int i = 0; i < pool.Length; i++)
            {
                int idx = (nextIdx + i) % pool.Length;
                if (pool[idx].active) continue;
                chosen = pool[idx];
                nextIdx = (idx + 1) % pool.Length;
                break;
            }
            if (chosen == null)
            {
                chosen = pool[nextIdx];
                nextIdx = (nextIdx + 1) % pool.Length;
                activeCount--;
            }
            chosen.active = true;
            chosen.kind = kind;
            chosen.clip = null;
            chosen.frames = PixelVfxLibrary.Frames(kind);
            chosen.t = 0f;
            chosen.frame = -1;
            chosen.tr.gameObject.SetActive(true);
            activeCount++;
            totalPlayed++;
            return chosen;
        }

        void SpawnClip(string clipId, Vector3 pos, Color tint, float scale, float duration, bool mirror)
        {
            Item it = Acquire(VfxKind.HitSpark);
            it.billboard = true;
            it.mirror = mirror ? -1f : 1f;
            it.clip = PixelFxAsset.Get(clipId);
            it.scale = Mathf.Max(0.2f, scale);
            it.life = Mathf.Max(0.05f, duration);
            it.tint = tint;
            it.tr.position = pos;
            Apply(it);
        }

        void Spawn(VfxKind kind, Vector3 pos, Color tint, float scale, float duration)
        {
            if (kind == VfxKind.SlashArc)
            {
                Slash(pos, 0f, false, false);
                return;
            }
            Item it = Acquire(kind);
            it.billboard = true;
            it.mirror = 1f;
            float s = Mathf.Max(0.05f, scale);
            if (kind == VfxKind.WaterSplash) { it.clip = PixelFxAsset.Get("water/rain-splash"); if (it.clip != null) s *= 0.72f; }
            else if (kind == VfxKind.HarvestSparkle) { it.clip = PixelFxAsset.Get("holy/smite"); if (it.clip != null) s *= 1.15f; }
            else if (kind == VfxKind.RotPop) { it.clip = PixelFxAsset.Get("nature/spore-burst"); if (it.clip != null) s *= 1.12f; }
            else if (kind == VfxKind.HitSpark) { it.clip = PixelFxAsset.Get("lightning/zap-hit"); if (it.clip != null) s *= 0.92f; }
            it.scale = s;
            it.life = Mathf.Max(0.02f, duration);
            it.tint = tint;
            it.tr.position = pos;
            Apply(it);
        }

        void Slash(Vector3 pos, float yawDeg, bool flip, bool crit)
        {
            Item it = Acquire(VfxKind.SlashArc);
            it.billboard = false;
            it.mirror = flip ? -1f : 1f;
            it.clip = PixelFxAsset.Get(crit ? "melee/heavy-cleave" : "melee/sword-slash");
            it.scale = it.clip != null ? (crit ? 2.55f : 2.35f) : (crit ? 3.15f : 2.9f);
            it.life = crit ? 0.30f : 0.24f;
            it.tint = crit ? new Color(1f, 0.82f, 0.32f, 1f) : new Color(0.84f, 0.97f, 1f, 1f);
            // TASK-04A: align slash plane 1:1 with the fixed 55-deg top-down orthographic camera
            it.rot = GameBootstrap.I != null && GameBootstrap.I.Cam != null
                ? GameBootstrap.I.Cam.transform.rotation
                : Quaternion.Euler(Cfg.TopDownPitch, 0f, 0f);
            it.tr.position = pos;
            it.tr.rotation = it.rot;
            Apply(it);
        }

        public void Tick(float dt)
        {
            if (pool == null) return;
            for (int i = 0; i < pool.Length; i++)
            {
                Item it = pool[i];
                if (!it.active) continue;
                it.t += dt;
                if (it.t >= it.life)
                {
                    it.active = false;
                    it.tr.gameObject.SetActive(false);
                    activeCount--;
                    continue;
                }
                Apply(it);
            }
        }

        void Apply(Item it)
        {
            float k = Mathf.Clamp01(it.t / it.life);
            bool useClip = it.clip != null;
            bool isSlash = it.kind == VfxKind.SlashArc;
            int minF = useClip && isSlash && it.clip.frames > 8 ? 1 : 0;
            int f = useClip
                ? Mathf.Clamp(minF + (int)(k * (it.clip.frames - minF)), minF, it.clip.frames - 1)
                : Mathf.Min(it.frames.Length - 1, (int)(k * it.frames.Length));
            float pop = isSlash ? 0.92f + 0.16f * Mathf.SmoothStep(0f, 1f, k) : 0.72f + 0.46f * Mathf.SmoothStep(0f, 1f, k);
            float s = it.scale * pop;
            float aspect = useClip && it.clip.frameH > 0 ? (float)it.clip.frameW / it.clip.frameH : 1f;
            if (isSlash) it.tr.rotation = it.rot;
            else if (GameBootstrap.I != null && GameBootstrap.I.Cam != null) it.tr.rotation = GameBootstrap.I.Cam.transform.rotation;
            it.tr.localScale = new Vector3((useClip ? s : s * it.mirror) * aspect, s, 1f);
            float alpha = it.tint.a * Mathf.Clamp01((1f - k) * (isSlash ? 2.6f : 6f));
            it.frame = f;
            Color c = it.tint;
            c.a = alpha;
            Color e = new Color(it.tint.r * 0.16f, it.tint.g * 0.16f, it.tint.b * 0.16f, 0f);
            if (useClip)
            {
                it.mpb.SetTexture("_MainTex", it.clip.tex);
                it.mpb.SetVector("_MainTex_ST", PixelFxAsset.FrameST(it.clip, f, it.mirror));
            }
            else
            {
                it.mpb.SetTexture("_MainTex", it.frames[f]);
                it.mpb.SetVector("_MainTex_ST", new Vector4(1f, 1f, 0f, 0f));
            }
            it.mpb.SetColor("_BaseColor", c);
            it.mpb.SetColor("_Emission", e);
            it.mr.SetPropertyBlock(it.mpb);
        }
    }
}
