using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Filiz
{
    public static class MatLib
    {
        public static Material Opaque, Unlit, Ghost, Blit, FoliageFade;
        public static Material OpaqueGrass, OpaqueSoil, OpaqueWater, OpaqueWood, OpaqueFoliage, OpaqueStone, OpaqueCloth, OpaqueShingle, OpaqueStraw, OpaqueFace;
        static bool inited;
        static readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();

        static Material TexMat(Shader sh, string name, Texture2D tex)
        {
            var m = new Material(sh) { name = name };
            m.SetTexture("_MainTex", tex);
            return m;
        }

        public static void Init()
        {
            if (inited) return;
            inited = true;
            PixelTextures.Ensure();
            Shader sh = Resources.Load<Shader>("Shaders/FilizVertexColor");
            OpaqueCloth = TexMat(sh, "FilizCloth", PixelTextures.Cloth);
            Opaque = OpaqueCloth;
            OpaqueGrass = TexMat(sh, "FilizGrass", PixelTextures.Grass);
            OpaqueSoil = TexMat(sh, "FilizSoil", PixelTextures.Soil);
            OpaqueWater = TexMat(sh, "FilizWater", PixelTextures.Water);
            OpaqueWood = TexMat(sh, "FilizWood", PixelTextures.Wood);
            OpaqueFoliage = TexMat(sh, "FilizFoliage", PixelTextures.Foliage);
            OpaqueStone = TexMat(sh, "FilizStone", PixelTextures.Stone);
            OpaqueShingle = TexMat(sh, "FilizShingle", PixelTextures.Shingle);
            OpaqueStraw = TexMat(sh, "FilizStraw", PixelTextures.Straw);
            OpaqueFace = TexMat(sh, "FilizFace", PixelTextures.FarmerFace);
            Unlit = new Material(Resources.Load<Shader>("Shaders/FilizUnlit")) { name = "FilizUnlit" };
            Ghost = new Material(Resources.Load<Shader>("Shaders/FilizGhost")) { name = "FilizGhost" };
            FoliageFade = new Material(Ghost) { name = "FilizFoliageFade" };
            FoliageFade.SetTexture("_MainTex", PixelTextures.Foliage);
            FoliageFade.SetFloat("_Alpha", 0.26f);
            Blit = new Material(Resources.Load<Shader>("Shaders/FilizPixelBlit")) { name = "FilizPixelBlit" };
        }

        static readonly Dictionary<Texture2D, Material> spriteLitCache = new Dictionary<Texture2D, Material>();
        static readonly Dictionary<Texture2D, Material> spriteBlendCache = new Dictionary<Texture2D, Material>();
        static readonly Dictionary<Texture2D, Material> waterCache = new Dictionary<Texture2D, Material>();
        static Shader spriteLitShader, spriteBlendShader, waterShader;

        public static Material WaterSurface(Texture2D tex)
        {
            if (tex == null) return Opaque;
            Material m;
            if (waterCache.TryGetValue(tex, out m) && m != null) return m;
            if (waterShader == null) waterShader = Resources.Load<Shader>("Shaders/FilizWater");
            if (waterShader == null) return SpriteBlend(tex);
            m = new Material(waterShader) { name = "Water_" + tex.name };
            m.SetTexture("_MainTex", tex);
            m.SetVector("_MainTex_ST", new Vector4(1f, 1f, 0f, 0f));
            m.SetColor("_BaseColor", Color.white);
            m.renderQueue = 2990;
            waterCache[tex] = m;
            return m;
        }

        public static Material SpriteLit(Texture2D tex)
        {
            if (tex == null) return Opaque;
            Material m;
            if (spriteLitCache.TryGetValue(tex, out m) && m != null) return m;
            if (spriteLitShader == null) spriteLitShader = Resources.Load<Shader>("Shaders/FilizSpriteLit");
            m = new Material(spriteLitShader) { name = "SpriteLit_" + tex.name };
            m.SetTexture("_MainTex", tex);
            m.SetVector("_MainTex_ST", new Vector4(1f, 1f, 0f, 0f));
            m.SetColor("_BaseColor", Color.white);
            spriteLitCache[tex] = m;
            return m;
        }

        public static Material SpriteBlend(Texture2D tex)
        {
            if (tex == null) return Opaque;
            Material m;
            if (spriteBlendCache.TryGetValue(tex, out m) && m != null) return m;
            if (spriteBlendShader == null) spriteBlendShader = Resources.Load<Shader>("Shaders/FilizSpriteBlend");
            m = new Material(spriteBlendShader) { name = "SpriteBlend_" + tex.name };
            m.SetTexture("_MainTex", tex);
            m.SetVector("_MainTex_ST", new Vector4(1f, 1f, 0f, 0f));
            m.SetColor("_BaseColor", Color.white);
            spriteBlendCache[tex] = m;
            return m;
        }

        public static void Set(Renderer r, Color baseCol, Color? emission = null)
        {
            if (r == null) return;
            mpb.Clear();
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", baseCol);
            if (emission.HasValue) mpb.SetColor("_Emission", emission.Value);
            r.SetPropertyBlock(mpb);
        }
    }

    public static class MeshKit
    {
        static Mesh cube;
        static Mesh quad;

        public static Mesh Cube
        {
            get
            {
                if (cube == null)
                {
                    var b = new Builder();
                    b.Box(Vector3.zero, Vector3.one, Color.white);
                    cube = b.Build("UnitCube");
                }
                return cube;
            }
        }

        public static Mesh Quad
        {
            get
            {
                if (quad == null)
                {
                    var b = new Builder();
                    b.QuadY(Vector3.zero, 1f, 1f, Color.white);
                    quad = b.Build("UnitQuad");
                }
                return quad;
            }
        }

        public static GameObject BoxObject(string name, Transform parent, Vector3 localPos, Vector3 size, Color color,
            float yaw = 0f, Color? emission = null, bool shadows = true, Material matOverride = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = size;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = Cube;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = matOverride != null ? matOverride : MatLib.Opaque;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = shadows;
            MatLib.Set(mr, color, emission);
            return go;
        }

        public static GameObject MeshObject(string name, Transform parent, Mesh mesh, Vector3 localPos, Material mat,
            Color? baseCol = null, Color? emission = null, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = shadows;
            MatLib.Set(mr, baseCol ?? Color.white, emission);
            return go;
        }

        public class Builder
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<int> t = new List<int>();
            readonly List<Color> c = new List<Color>();
            readonly List<Vector3> n = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();

            public bool IsEmpty { get { return v.Count == 0; } }

            public void Box(Vector3 center, Vector3 size, Color color, float yaw = 0f)
            {
                Box(center, size, color, Quaternion.Euler(0f, yaw, 0f));
            }

            public void Box(Vector3 center, Vector3 size, Color color, Quaternion rot)
            {
                Color top = Lift(color, 1.08f), side = Lift(color, 0.92f), front = Lift(color, 0.97f), bottom = Lift(color, 0.8f);
                Face(v, t, c, uv, n, center, rot, Vector3.right, Vector3.up, Vector3.forward, size, side);
                Face(v, t, c, uv, n, center, rot, Vector3.left, Vector3.up, Vector3.back, size, side);
                Face(v, t, c, uv, n, center, rot, Vector3.up, Vector3.forward, Vector3.right, size, top);
                Face(v, t, c, uv, n, center, rot, Vector3.down, Vector3.forward, Vector3.left, size, bottom);
                Face(v, t, c, uv, n, center, rot, Vector3.forward, Vector3.right, Vector3.up, size, front);
                Face(v, t, c, uv, n, center, rot, Vector3.back, Vector3.right, Vector3.down, size, front);
            }

            public void QuadY(Vector3 center, float sizeX, float sizeZ, Color color)
            {
                Face(v, t, c, uv, n, center, Quaternion.identity, Vector3.up, Vector3.forward, Vector3.right, new Vector3(sizeX, 0f, sizeZ), color);
            }

            /// <summary>Yatay zemin dortgeni, ozel UV dikdortgeni ile (tile / auto-tile atlas).</summary>
            public void QuadY_UV(Vector3 center, float sizeX, float sizeZ, Rect uvRect, Color color)
            {
                int b = v.Count;
                float hx = sizeX * 0.5f, hz = sizeZ * 0.5f;
                v.Add(center + new Vector3(-hx, 0f, -hz));
                v.Add(center + new Vector3(-hx, 0f, hz));
                v.Add(center + new Vector3(hx, 0f, hz));
                v.Add(center + new Vector3(hx, 0f, -hz));
                uv.Add(new Vector2(uvRect.xMin, uvRect.yMin));
                uv.Add(new Vector2(uvRect.xMin, uvRect.yMax));
                uv.Add(new Vector2(uvRect.xMax, uvRect.yMax));
                uv.Add(new Vector2(uvRect.xMax, uvRect.yMin));
                for (int i = 0; i < 4; i++) { n.Add(Vector3.up); c.Add(color); }
                t.Add(b); t.Add(b + 1); t.Add(b + 2);
                t.Add(b); t.Add(b + 2); t.Add(b + 3);
            }

            /// <summary>Serbest dortgen (p0->p1->p2->p3 sirasi, verilen normal) + dunya oranli UV.</summary>
            public void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 normal, Color color)
            {
                int b = v.Count;
                v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3);
                float wu = Vector3.Distance(p0, p1), wv = Vector3.Distance(p0, p3);
                uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(wu, 0f)); uv.Add(new Vector2(wu, wv)); uv.Add(new Vector2(0f, wv));
                for (int i = 0; i < 4; i++) { n.Add(normal); c.Add(color); }
                t.Add(b); t.Add(b + 1); t.Add(b + 2);
                t.Add(b); t.Add(b + 2); t.Add(b + 3);
            }

            public void QuadUV(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 normal, Color color,
                Vector2 u0, Vector2 u1, Vector2 u2, Vector2 u3)
            {
                int b = v.Count;
                v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3);
                uv.Add(u0); uv.Add(u1); uv.Add(u2); uv.Add(u3);
                for (int i = 0; i < 4; i++) { n.Add(normal); c.Add(color); }
                t.Add(b); t.Add(b + 1); t.Add(b + 2);
                t.Add(b); t.Add(b + 2); t.Add(b + 3);
            }

            public void Tri(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 normal, Color color, Vector2 u0, Vector2 u1, Vector2 u2)
            {
                int b = v.Count;
                v.Add(p0); v.Add(p1); v.Add(p2);
                uv.Add(u0); uv.Add(u1); uv.Add(u2);
                for (int i = 0; i < 3; i++) { n.Add(normal); c.Add(color); }
                t.Add(b); t.Add(b + 1); t.Add(b + 2);
            }

            public Mesh Build(string name, bool forceUInt32 = false)
            {
                var m = new Mesh { name = name };
                if (forceUInt32 || v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(v);
                m.SetNormals(n);
                m.SetColors(c);
                m.SetUVs(0, uv);
                m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            }

            static Color Lift(Color col, float f)
            {
                return new Color(Mathf.Clamp01(col.r * f), Mathf.Clamp01(col.g * f), Mathf.Clamp01(col.b * f), 1f);
            }

            internal static void Face(List<Vector3> v, List<int> t, List<Color> c, List<Vector2> uv, List<Vector3> n,
                Vector3 center, Quaternion rot, Vector3 ln, Vector3 lu, Vector3 lw, Vector3 size, Color col)
            {
                float hn = Mathf.Abs(Vector3.Dot(ln, size)) * 0.5f;
                float hu = Mathf.Abs(Vector3.Dot(lu, size)) * 0.5f;
                float hw = Mathf.Abs(Vector3.Dot(lw, size)) * 0.5f;
                Vector3 nc = center + rot * (ln * hn);
                Vector3 u = rot * lu, w = rot * lw, nn = rot * ln;
                int b = v.Count;
                v.Add(nc + (-u * hu - w * hw));
                v.Add(nc + (u * hu - w * hw));
                v.Add(nc + (u * hu + w * hw));
                v.Add(nc + (-u * hu + w * hw));
                float wu = hu * 2f, wv = hw * 2f;
                uv.Add(new Vector2(0f, 0f));
                uv.Add(new Vector2(wu, 0f));
                uv.Add(new Vector2(wu, wv));
                uv.Add(new Vector2(0f, wv));
                for (int i = 0; i < 4; i++) { n.Add(nn); c.Add(col); }
                t.Add(b); t.Add(b + 1); t.Add(b + 2);
                t.Add(b); t.Add(b + 2); t.Add(b + 3);
            }
        }
    }
}
