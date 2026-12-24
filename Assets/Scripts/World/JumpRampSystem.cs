using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Filiz
{
    /// <summary>Megabonk-style grassy-stone Launch Ramps with glowing runic chevrons for soaring slide-hop aerials.</summary>
    public class JumpRampSystem : MonoBehaviour
    {
        public class Ramp
        {
            public Vector3 center;
            public Vector3 forward;
            public Vector3 right;
            public float halfW;
            public float length;
            public float topH;
            public GameObject go;
        }

        GameBootstrap g;
        public readonly List<Ramp> Ramps = new List<Ramp>(10);
        Material rampMat;

        public void Init(GameBootstrap game)
        {
            g = game;
            Shader sh = Resources.Load<Shader>("Shaders/FilizUnlit");
            if (sh == null) sh = Resources.Load<Shader>("Shaders/FilizVertexColor");
            rampMat = new Material(sh) { name = "MegabonkRampMat" };
            Texture2D tex = BuildRampTex();
            if (rampMat.HasProperty("_MainTex")) rampMat.SetTexture("_MainTex", tex);
            BuildArenaRamps();
        }

        void BuildArenaRamps()
        {
            for (int i = 0; i < Ramps.Count; i++) if (Ramps[i].go != null) Destroy(Ramps[i].go);
            Ramps.Clear();

            // 8 Launch Ramps arranged around the Sanctuary battle ring & radial highways (aligned for fluid slide-hop chains!)
            Vector3 c = Cfg.CampCenter;
            float ringR = 8.4f;
            for (int i = 0; i < 4; i++)
            {
                float ang = (i * 90f + 45f) * Mathf.Deg2Rad;
                Vector3 pos = c + new Vector3(Mathf.Cos(ang) * ringR, 0f, Mathf.Sin(ang) * ringR);
                // Tangent clockwise launch direction around the arena ring!
                Vector3 fwd = new Vector3(-Mathf.Sin(ang), 0f, Mathf.Cos(ang)).normalized;
                SpawnRamp(pos, fwd, 2.4f, 3.8f, 1.05f);
            }
            float outerR = 16.5f;
            for (int i = 0; i < 4; i++)
            {
                float ang = (i * 90f) * Mathf.Deg2Rad;
                Vector3 pos = c + new Vector3(Mathf.Cos(ang) * outerR, 0f, Mathf.Sin(ang) * outerR);
                Vector3 fwd = new Vector3(-Mathf.Cos(ang), 0f, -Mathf.Sin(ang)).normalized; // Launch back into central plaza!
                SpawnRamp(pos, fwd, 2.7f, 4.1f, 1.25f);
            }
        }

        void SpawnRamp(Vector3 pos, Vector3 fwd, float width, float length, float height)
        {
            fwd.y = 0f; fwd.Normalize();
            Vector3 rgt = Vector3.Cross(Vector3.up, fwd).normalized;
            ClearObstaclesUnder(pos, Mathf.Max(width, length) * 0.65f);

            var go = new GameObject("LaunchRamp_" + Ramps.Count);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = BuildWedgeMesh(width, length, height);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = rampMat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;

            // Add glowing glowing chevron decal strip on sloped deck so players spot jump ramps instantly!
            var chev = new GameObject("ChevronDeck");
            chev.transform.SetParent(go.transform, false);
            float slopeLen = Mathf.Sqrt(length * length + height * height);
            float slopeDeg = Mathf.Atan2(height, length) * Mathf.Rad2Deg;
            chev.transform.localPosition = new Vector3(0f, height * 0.5f + 0.03f, 0f);
            chev.transform.localRotation = Quaternion.Euler(-slopeDeg, 0f, 0f);
            chev.transform.localScale = new Vector3(width * 0.72f, 1f, slopeLen * 0.86f);
            chev.AddComponent<MeshFilter>().sharedMesh = PixelSprites.UnitGroundQuad;
            var cmr = chev.AddComponent<MeshRenderer>();
            Material cm = new Material(Resources.Load<Shader>("Shaders/FilizSkySprite")) { name = "RampChevMat" };
            cm.SetTexture("_MainTex", BuildChevronTex());
            cm.SetColor("_BaseColor", Cfg.Hex("6cf4ff"));
            cm.SetColor("_Emission", Cfg.Hex("38b8ff") * 0.55f);
            cmr.sharedMaterial = cm;
            cmr.shadowCastingMode = ShadowCastingMode.Off;
            cmr.receiveShadows = false;

            Ramps.Add(new Ramp { center = pos, forward = fwd, right = rgt, halfW = width * 0.52f, length = length, topH = height, go = go });
        }

        void ClearObstaclesUnder(Vector3 pos, float rad)
        {
            if (g == null || g.Grid == null) return;
            Vector2Int cc = Cfg.CellOf(pos);
            int r = Mathf.CeilToInt(rad) + 1;
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int ix = cc.x + dx, iz = cc.y + dz;
                    if (!g.Grid.InPlay(ix, iz)) continue;
                    int idx = g.Grid.Idx(ix, iz);
                    if (g.Grid.obj[idx] == ObjType.Tree || g.Grid.obj[idx] == ObjType.Rock || g.Grid.obj[idx] == ObjType.Bush)
                    {
                        g.Grid.obj[idx] = ObjType.None;
                        if (g.View != null) g.View.RefreshCell(ix, iz);
                    }
                }
        }

        /// <summary>Returns ramp surface elevation and whether the player is near the launch lip.</summary>
        public bool SampleRamp(Vector3 wp, out float rampY, out Vector3 launchDir, out bool atLip)
        {
            rampY = 0f;
            launchDir = Vector3.forward;
            atLip = false;
            for (int i = 0; i < Ramps.Count; i++)
            {
                Ramp r = Ramps[i];
                Vector3 d = wp - r.center;
                float lx = Vector3.Dot(d, r.right);
                if (Mathf.Abs(lx) > r.halfW) continue;
                float lz = Vector3.Dot(d, r.forward);
                float halfL = r.length * 0.5f;
                if (lz < -halfL - 0.15f || lz > halfL + 0.15f) continue;
                float u = Mathf.Clamp01((lz + halfL) / r.length);
                float h = u * r.topH;
                if (h > rampY)
                {
                    rampY = h;
                    launchDir = r.forward;
                    atLip = u >= 0.78f;
                }
            }
            return rampY > 0.01f;
        }

        static Mesh BuildWedgeMesh(float w, float l, float h)
        {
            float hw = w * 0.5f, hl = l * 0.5f;
            Color topGrass = Cfg.Hex("5da648");
            Color topRim = Cfg.Hex("78c858");
            Color stone = Cfg.Hex("8c745a");
            Color stoneDk = Cfg.Hex("685440");

            var v = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();

            System.Action<Vector3, Vector3, Vector3, Vector3, Color, Color> quad = (a, b, d, e, c0, c1) =>
            {
                int i0 = v.Count;
                v.Add(a); v.Add(b); v.Add(d); v.Add(e);
                c.Add(c0); c.Add(c0); c.Add(c1); c.Add(c1);
                t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2);
                t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 3);
            };
            System.Action<Vector3, Vector3, Vector3, Color> tri = (a, b, d, col) =>
            {
                int i0 = v.Count;
                v.Add(a); v.Add(b); v.Add(d);
                c.Add(col); c.Add(col); c.Add(col);
                t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2);
            };

            Vector3 fl = new Vector3(-hw, 0f, -hl), fr = new Vector3(hw, 0f, -hl);
            Vector3 bl = new Vector3(-hw, 0f, hl), br = new Vector3(hw, 0f, hl);
            Vector3 tl = new Vector3(-hw, h, hl), tr = new Vector3(hw, h, hl);

            // Sloped top deck
            quad(fl, tl, tr, fr, topGrass, topRim);
            // Back vertical stone face
            quad(bl, br, tr, tl, stoneDk, stone);
            // Left & right triangular stone walls
            tri(fl, bl, tl, stone);
            tri(fr, tr, br, stoneDk);

            var m = new Mesh { name = "LaunchRampWedge" };
            m.SetVertices(v);
            m.SetColors(c);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        static Texture2D BuildRampTex()
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < 2; y++) for (int x = 0; x < 2; x++) t.SetPixel(x, y, Color.white);
            t.Apply();
            return t;
        }

        static Texture2D BuildChevronTex()
        {
            var t = new Texture2D(16, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 16; x++)
                {
                    int dx = Mathf.Abs(x - 7);
                    int cy = (y + dx) % 10;
                    bool arrow = dx <= 6 && (cy == 2 || cy == 3);
                    bool edge = (x == 1 || x == 14) && (y % 4 < 2);
                    t.SetPixel(x, y, arrow ? Color.white : edge ? new Color(1f, 1f, 1f, 0.45f) : Color.clear);
                }
            t.Apply();
            return t;
        }
    }
}
