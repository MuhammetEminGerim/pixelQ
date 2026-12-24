using UnityEngine;
using UnityEngine.Rendering;

namespace Filiz
{
    /// <summary>Hades-style pulsing red ground danger circles and charge lanes for Boss & Elite attacks.</summary>
    public class TelegraphSystem : MonoBehaviour
    {
        const int MaxCircles = 12;
        const int MaxLanes = 6;

        class DangerCircle
        {
            public bool active;
            public bool toxic;
            public Vector3 pos;
            public float rad, t, dur;
            public Transform outerTr, fillTr;
            public MeshRenderer outerMr, fillMr;
        }

        class ChargeLane
        {
            public bool active;
            public float t, dur;
            public Transform tr;
            public MeshRenderer mr;
        }

        GameBootstrap g;
        readonly DangerCircle[] circles = new DangerCircle[MaxCircles];
        readonly ChargeLane[] lanes = new ChargeLane[MaxLanes];
        Material matOuter, matFill, matLane;
        MaterialPropertyBlock mpb;

        public int ActiveCount { get; private set; }

        public void Init(GameBootstrap game)
        {
            g = game;
            mpb = new MaterialPropertyBlock();
            Shader sh = Resources.Load<Shader>("Shaders/FilizSkySprite");
            matOuter = MakeMat(sh, MakeRingTex(), "TelOuterMat");
            matFill = MakeMat(sh, MakeDiscTex(), "TelFillMat");
            matLane = MakeMat(sh, MakeLaneTex(), "TelLaneMat");

            PixelSprites.Ensure();
            Mesh gq = PixelSprites.UnitGroundQuad;
            for (int i = 0; i < MaxCircles; i++)
            {
                var o = MakeQuad("TelRing_" + i, gq, matOuter);
                var f = MakeQuad("TelFill_" + i, gq, matFill);
                circles[i] = new DangerCircle { outerTr = o.transform, fillTr = f.transform, outerMr = o.GetComponent<MeshRenderer>(), fillMr = f.GetComponent<MeshRenderer>() };
            }
            for (int i = 0; i < MaxLanes; i++)
            {
                var l = MakeQuad("TelLane_" + i, gq, matLane);
                lanes[i] = new ChargeLane { tr = l.transform, mr = l.GetComponent<MeshRenderer>() };
            }
        }

        GameObject MakeQuad(string n, Mesh mesh, Material mat)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.SetActive(false);
            return go;
        }

        static Material MakeMat(Shader sh, Texture2D t, string n)
        {
            var m = new Material(sh) { name = n };
            m.SetTexture("_MainTex", t);
            return m;
        }

        public void ClearAll()
        {
            for (int i = 0; i < MaxCircles; i++)
            {
                circles[i].active = false;
                if (circles[i].outerTr != null) circles[i].outerTr.gameObject.SetActive(false);
                if (circles[i].fillTr != null) circles[i].fillTr.gameObject.SetActive(false);
            }
            for (int i = 0; i < MaxLanes; i++)
            {
                lanes[i].active = false;
                if (lanes[i].tr != null) lanes[i].tr.gameObject.SetActive(false);
            }
            ActiveCount = 0;
        }

        public void SpawnDangerCircle(Vector3 pos, float radius, float duration, bool toxic = false)
        {
            DangerCircle slot = null;
            for (int i = 0; i < MaxCircles; i++) if (!circles[i].active) { slot = circles[i]; break; }
            if (slot == null) slot = circles[0];
            else ActiveCount++;
            slot.active = true;
            slot.toxic = toxic;
            slot.pos = new Vector3(pos.x, 0.045f, pos.z);
            slot.rad = radius;
            slot.t = 0f;
            slot.dur = Mathf.Max(0.35f, duration);
            slot.outerTr.position = slot.pos;
            slot.outerTr.localScale = new Vector3(radius * 2f, 1f, radius * 2f);
            slot.fillTr.position = slot.pos + new Vector3(0f, 0.005f, 0f);
            slot.fillTr.localScale = new Vector3(0.2f, 1f, 0.2f);
            slot.outerTr.gameObject.SetActive(true);
            slot.fillTr.gameObject.SetActive(true);
            ApplyCircleColors(slot, 0f);
        }

        public void SpawnChargeLane(Vector3 origin, Vector3 dir, float length, float width, float duration)
        {
            ChargeLane slot = null;
            for (int i = 0; i < MaxLanes; i++) if (!lanes[i].active) { slot = lanes[i]; break; }
            if (slot == null) slot = lanes[0];
            else ActiveCount++;
            Vector3 d = new Vector3(dir.x, 0f, dir.z);
            if (d.sqrMagnitude < 0.001f) d = Vector3.forward; else d.Normalize();
            slot.active = true;
            slot.t = 0f;
            slot.dur = Mathf.Max(0.25f, duration);
            slot.tr.position = new Vector3(origin.x, 0.045f, origin.z) + d * (length * 0.5f);
            slot.tr.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
            slot.tr.localScale = new Vector3(width, 1f, length);
            slot.tr.gameObject.SetActive(true);
            ApplyLaneColor(slot, 0f);
        }

        public void Tick(float dt)
        {
            if (g == null || g.State != GameState.Playing || (g.Run != null && g.Run.IsPausedByUI)) return;
            for (int i = 0; i < MaxCircles; i++)
            {
                DangerCircle c = circles[i];
                if (!c.active) continue;
                c.t += dt;
                float u = Mathf.Clamp01(c.t / c.dur);
                if (u >= 1f)
                {
                    DetonateCircle(c);
                    c.active = false;
                    c.outerTr.gameObject.SetActive(false);
                    c.fillTr.gameObject.SetActive(false);
                    ActiveCount = Mathf.Max(0, ActiveCount - 1);
                    continue;
                }
                float d = Mathf.Lerp(0.35f, c.rad * 2f, u);
                c.fillTr.localScale = new Vector3(d, 1f, d);
                ApplyCircleColors(c, u);
            }
            for (int i = 0; i < MaxLanes; i++)
            {
                ChargeLane l = lanes[i];
                if (!l.active) continue;
                l.t += dt;
                float u = Mathf.Clamp01(l.t / l.dur);
                if (u >= 1f)
                {
                    l.active = false;
                    l.tr.gameObject.SetActive(false);
                    ActiveCount = Mathf.Max(0, ActiveCount - 1);
                    continue;
                }
                ApplyLaneColor(l, u);
            }
        }

        void DetonateCircle(DangerCircle c)
        {
            if (c.toxic)
            {
                PixelVfxSystem.PlayClip("nature/spore-burst", c.pos + Vector3.up * 0.45f, Cfg.Hex("98ff52"), c.rad * 1.15f, 0.45f);
                if (g.Juice != null) g.Juice.SpawnDecal(c.pos, DecalKind.PoisonPool, c.rad * 1.45f);
            }
            else
            {
                PixelVfxSystem.PlayClip("fire/meteor", c.pos + Vector3.up * 0.55f, Color.white, c.rad * 1.25f, 0.48f);
                if (g.Juice != null) g.Juice.SpawnDecal(c.pos, DecalKind.Scorch, c.rad * 1.3f);
            }
            g.Sfx("fireball", 0.65f);
            if (g.Combat != null) g.Combat.AddTrauma(0.32f);

            if (g.Player != null && (g.Player.Mega == null || !g.Player.Mega.IsAirborneClear))
            {
                float dx = g.Player.Pos.x - c.pos.x, dz = g.Player.Pos.z - c.pos.z;
                if (dx * dx + dz * dz <= (c.rad + 0.25f) * (c.rad + 0.25f))
                    g.Player.TakeHit(c.pos);
            }
        }

        void ApplyCircleColors(DangerCircle c, float u)
        {
            Color rim = c.toxic ? Cfg.Hex("6cf048") : Cfg.Hex("ff364c");
            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.time * 18f);
            mpb.Clear();
            mpb.SetVector("_MainTex_ST", new Vector4(1f, 1f, 0f, 0f));
            mpb.SetColor("_BaseColor", new Color(rim.r, rim.g, rim.b, pulse));
            mpb.SetColor("_Emission", rim * 0.45f);
            c.outerMr.SetPropertyBlock(mpb);

            mpb.Clear();
            mpb.SetVector("_MainTex_ST", new Vector4(1f, 1f, 0f, 0f));
            mpb.SetColor("_BaseColor", new Color(rim.r, rim.g, rim.b, 0.22f + u * 0.34f));
            mpb.SetColor("_Emission", Color.black);
            c.fillMr.SetPropertyBlock(mpb);
        }

        void ApplyLaneColor(ChargeLane l, float u)
        {
            Color col = Cfg.Hex("ff364c");
            float a = (0.35f + u * 0.42f) * (0.75f + 0.25f * Mathf.Sin(Time.time * 24f));
            mpb.Clear();
            mpb.SetVector("_MainTex_ST", new Vector4(1f, 1f, 0f, 0f));
            mpb.SetColor("_BaseColor", new Color(col.r, col.g, col.b, a));
            mpb.SetColor("_Emission", col * 0.35f);
            l.mr.SetPropertyBlock(mpb);
        }

        static Texture2D MakeRingTex()
        {
            const int s = 64;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    t.SetPixel(x, y, (d >= 27.5f && d <= 31f) ? Color.white : Color.clear);
                }
            t.Apply();
            return t;
        }

        static Texture2D MakeDiscTex()
        {
            const int s = 32;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    t.SetPixel(x, y, d <= 15f ? Color.white : Color.clear);
                }
            t.Apply();
            return t;
        }

        static Texture2D MakeLaneTex()
        {
            var t = new Texture2D(16, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 16; x++)
                {
                    bool border = x == 0 || x == 15 || y == 0 || y == 31;
                    bool chev = ((y + Mathf.Abs(x - 7)) % 8) < 2;
                    Color c = border ? Color.white : chev ? new Color(1f, 0.85f, 0.85f, 0.85f) : new Color(1f, 1f, 1f, 0.35f);
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            return t;
        }
    }
}
