using UnityEngine;
using UnityEngine.Rendering;

namespace Filiz
{
    /// <summary>Crisp 2-layer parallax diagonal rain streaks (single dynamic mesh, 1 draw call, zero blocky pixel-upscale artifacts).</summary>
    public sealed class RainDropLayer
    {
        const int DropCount = 128;
        const int ForeCount = 76;

        struct Drop
        {
            public float lx, lz, h;
            public float speed, len, width, alpha;
        }

        readonly Drop[] drops = new Drop[DropCount];
        readonly Vector3[] verts = new Vector3[DropCount * 4];
        readonly Vector2[] uvs = new Vector2[DropCount * 4];
        readonly Color[] cols = new Color[DropCount * 4];
        readonly int[] tris = new int[DropCount * 6];

        Mesh mesh;
        MeshRenderer mr;
        Material mat;
        Texture2D tex;

        public void Init(Transform parent)
        {
            tex = BuildStreakTex();
            Shader sh = Resources.Load<Shader>("Shaders/FilizSkySprite");
            mat = new Material(sh) { name = "RainStreakMat" };
            mat.SetTexture("_MainTex", tex);
            mat.SetVector("_MainTex_ST", new Vector4(1f, 1f, 0f, 0f));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_Emission", new Color(0.08f, 0.14f, 0.22f, 0f));

            mesh = new Mesh { name = "RainDropsMesh" };
            mesh.MarkDynamic();
            for (int i = 0; i < DropCount; i++)
            {
                int v = i * 4, t = i * 6;
                uvs[v + 0] = new Vector2(0f, 0f);
                uvs[v + 1] = new Vector2(0f, 1f);
                uvs[v + 2] = new Vector2(1f, 1f);
                uvs[v + 3] = new Vector2(1f, 0f);
                tris[t + 0] = v + 0; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
                tris[t + 3] = v + 0; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
                ResetDrop(ref drops[i], i < ForeCount, true);
            }
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = cols;
            mesh.triangles = tris;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200f);

            var go = new GameObject("RainDrops");
            go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.enabled = false;
        }

        public void Destroy()
        {
            if (mesh != null) Object.Destroy(mesh);
            if (mat != null) Object.Destroy(mat);
            if (tex != null) Object.Destroy(tex);
        }

        static Texture2D BuildStreakTex()
        {
            const int w = 8, h = 48;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "RainStreakTex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color[w * h];
            float cx = (w - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1); // 0 = bottom head, 1 = top tail
                // Bright droplet tip near v=0.08 fading smoothly up the tail
                float vFade = v < 0.08f ? (v / 0.08f) : Mathf.Pow(1f - (v - 0.08f) / 0.92f, 1.45f);
                Color baseCol = Color.Lerp(new Color(0.92f, 0.97f, 1f, 1f), new Color(0.62f, 0.80f, 0.96f, 1f), v);
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x - cx) / 2.1f;
                    float hFade = Mathf.Clamp01(1f - dx * dx);
                    float a = vFade * hFade * hFade;
                    px[y * w + x] = new Color(baseCol.r, baseCol.g, baseCol.b, a);
                }
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        static void ResetDrop(ref Drop d, bool fore, bool randomHeight)
        {
            d.lx = Random.Range(-15.5f, 15.5f);
            d.lz = Random.Range(-9.5f, 9.5f);
            d.h = randomHeight ? Random.Range(0.1f, 11.5f) : Random.Range(9.5f, 12.0f);
            d.speed = fore ? Random.Range(21f, 27f) : Random.Range(15f, 20f);
            d.len = fore ? Random.Range(0.78f, 1.18f) : Random.Range(0.52f, 0.78f);
            d.width = fore ? Random.Range(0.052f, 0.068f) : Random.Range(0.034f, 0.046f);
            d.alpha = fore ? Random.Range(0.68f, 0.92f) : Random.Range(0.36f, 0.54f);
        }

        public void Tick(bool active, bool stormy, Vector3 focus, Camera cam, float dt)
        {
            if (mr == null || mesh == null) return;
            if (!active || cam == null)
            {
                if (mr.enabled) mr.enabled = false;
                return;
            }
            if (!mr.enabled) mr.enabled = true;

            float windSlope = stormy ? 0.42f : 0.27f;
            float speedMul = stormy ? 1.38f : 1.0f;
            float alphaMul = stormy ? 1.12f : 0.92f;

            // Camera-aligned axes tilted slightly for diagonal falling rain
            Vector3 camRight = cam.transform.right;
            Vector3 camUp = cam.transform.up;
            Vector3 streakDir = (camUp + camRight * windSlope).normalized;
            Vector3 streakPerp = Vector3.Cross(streakDir, cam.transform.forward).normalized;

            for (int i = 0; i < DropCount; i++)
            {
                bool fore = i < ForeCount;
                float spd = drops[i].speed * speedMul;
                drops[i].h -= spd * dt;
                drops[i].lx -= spd * windSlope * dt * 0.45f;
                if (drops[i].h <= 0.02f || drops[i].lx < -16f)
                    ResetDrop(ref drops[i], fore, false);

                float len = drops[i].len * (stormy ? 1.25f : 1f);
                float hw = drops[i].width * 0.5f;
                Vector3 basePos = new Vector3(focus.x + drops[i].lx, drops[i].h, focus.z + drops[i].lz);
                Vector3 side = streakPerp * hw;
                Vector3 tip = basePos;
                Vector3 tail = basePos + streakDir * len;

                int v = i * 4;
                verts[v + 0] = tip - side;
                verts[v + 1] = tail - side;
                verts[v + 2] = tail + side;
                verts[v + 3] = tip + side;

                float groundFade = Mathf.Clamp01(drops[i].h * 1.4f);
                float a = Mathf.Clamp01(drops[i].alpha * alphaMul * groundFade);
                Color c = new Color(1f, 1f, 1f, a);
                cols[v + 0] = c; cols[v + 1] = c; cols[v + 2] = c; cols[v + 3] = c;
            }

            mesh.vertices = verts;
            mesh.colors = cols;
            mesh.bounds = new Bounds(focus + Vector3.up * 5f, new Vector3(45f, 20f, 35f));
        }
    }
}
