using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Filiz
{
    /// <summary>TASK-04A: shared PNG sprite-sheet cache, card builder and UV atlas helpers.</summary>
    public static class PixelSprites
    {
        static readonly string[] SheetNames = { "player", "rot", "trees", "nature", "camp", "flame", "crops", "decor", "tiles", "path_auto", "water_auto", "shadow", "homestead", "npcs", "crops_multi", "tractor" };
        static readonly Dictionary<string, Texture2D> sheets = new Dictionary<string, Texture2D>(12);
        static readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        static Mesh unitSpriteQuad, unitGroundQuad;
        static bool inited;

        public static bool AllLoaded { get; private set; }

        public static void Init() { Ensure(); }

        public static void Ensure()
        {
            if (inited) return;
            inited = true;
            AllLoaded = true;
            for (int i = 0; i < SheetNames.Length; i++)
            {
                string n = SheetNames[i];
                Texture2D t = Resources.Load<Texture2D>("Sprites/" + n);
                if (t != null)
                {
                    t.filterMode = FilterMode.Point;
                    t.wrapMode = TextureWrapMode.Clamp;
                    t.anisoLevel = 0;
                }
                else AllLoaded = false;
                sheets[n] = t;
            }
        }

        public static Texture2D Sheet(string name)
        {
            Ensure();
            Texture2D t;
            return sheets.TryGetValue(name, out t) ? t : null;
        }

        public static Texture2D Player { get { return Sheet("player"); } }
        public static Texture2D Rot { get { return Sheet("rot"); } }
        public static Texture2D Trees { get { return Sheet("trees"); } }
        public static Texture2D Nature { get { return Sheet("nature"); } }
        public static Texture2D Camp { get { return Sheet("camp"); } }
        public static Texture2D Flame { get { return Sheet("flame"); } }
        public static Texture2D Crops { get { return Sheet("crops"); } }
        public static Texture2D Decor { get { return Sheet("decor"); } }
        public static Texture2D Tiles { get { return Sheet("tiles"); } }
        public static Texture2D PathAuto { get { return Sheet("path_auto"); } }
        public static Texture2D WaterAuto { get { return Sheet("water_auto"); } }
        public static Texture2D Shadow { get { return Sheet("shadow"); } }
        public static Texture2D Homestead { get { return Sheet("homestead"); } }
        public static Texture2D Npcs { get { return Sheet("npcs"); } }
        public static Texture2D CropsMulti { get { return Sheet("crops_multi"); } }
        public static Texture2D Tractor { get { return Sheet("tractor"); } }

        public static Mesh UnitSpriteQuad { get { Ensure(); return unitSpriteQuad; } }
        public static Mesh UnitGroundQuad { get { Ensure(); return unitGroundQuad; } }

        public static Material MatLit(Texture2D tex) { return MatLib.SpriteLit(tex); }
        public static Material MatBlend(Texture2D tex) { return MatLib.SpriteBlend(tex); }

        static void EnsureQuad()
        {
            if (unitSpriteQuad != null && unitGroundQuad != null) return;
            unitSpriteQuad = new Mesh { name = "UnitSpriteQuad" };
            unitSpriteQuad.SetVertices(new List<Vector3> {
                new Vector3(-0.5f, 0f, 0f), new Vector3(-0.5f, 1f, 0f),
                new Vector3(0.5f, 1f, 0f), new Vector3(0.5f, 0f, 0f) });
            unitSpriteQuad.SetUVs(0, new List<Vector2> {
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) });
            unitSpriteQuad.SetNormals(new List<Vector3> { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
            unitSpriteQuad.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white });
            unitSpriteQuad.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            unitSpriteQuad.RecalculateBounds();

            unitGroundQuad = new Mesh { name = "UnitGroundQuad" };
            unitGroundQuad.SetVertices(new List<Vector3> {
                new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f),
                new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) });
            unitGroundQuad.SetUVs(0, new List<Vector2> {
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) });
            unitGroundQuad.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            unitGroundQuad.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white });
            unitGroundQuad.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            unitGroundQuad.RecalculateBounds();
        }

        /// <summary>PNG top-origin cell UV slice via MaterialPropertyBlock (0.002 atlas inset).</summary>
        public static void SetCell(Renderer r, int col, int row, int cols, int rows, bool flipX, Color tint, Color? emission = null)
        {
            if (r == null) return;
            float sx = 1f / cols, sy = 1f / rows;
            float ox = col * sx, oy = 1f - (row + 1) * sy;
            const float inset = 0.002f;
            float x0 = ox + inset, x1 = ox + sx - inset;
            float y0 = oy + inset, y1 = oy + sy - inset;
            float sw = x1 - x0, sh = y1 - y0;
            Vector4 st = flipX ? new Vector4(-sw, sh, x1, y0) : new Vector4(sw, sh, x0, y0);
            mpb.Clear();
            mpb.SetVector("_MainTex_ST", st);
            mpb.SetColor("_BaseColor", tint);
            mpb.SetColor("_Emission", emission ?? Color.black);
            r.SetPropertyBlock(mpb);
        }

        public static GameObject CreateCard(string name, Transform parent, Texture2D tex, int col, int row, int cols, int rows,
            float w, float h, bool lit = true, bool addShadow = true, float shadowScale = 1f, bool castShadow = true)
        {
            Ensure();
            EnsureQuad();
            var root = new GameObject(name);
            if (parent != null) root.transform.SetParent(parent, false);

            var sp = new GameObject("Sprite");
            sp.transform.SetParent(root.transform, false);
            sp.transform.localRotation = Quaternion.Euler(Cfg.TopDownPitch, 0f, 0f);
            sp.transform.localScale = new Vector3(w, h, 1f);
            var mf = sp.AddComponent<MeshFilter>();
            mf.sharedMesh = unitSpriteQuad;
            var mr = sp.AddComponent<MeshRenderer>();
            mr.sharedMaterial = lit ? MatLib.SpriteLit(tex) : MatLib.SpriteBlend(tex);
            mr.shadowCastingMode = (lit && castShadow) ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
            mr.receiveShadows = lit;
            SetCell(mr, col, row, cols, rows, false, Color.white);

            Texture2D shTex = Sheet("shadow");
            if (addShadow && shTex != null)
            {
                var sh = new GameObject("Shadow");
                sh.transform.SetParent(root.transform, false);
                sh.transform.localPosition = new Vector3(0f, 0.014f, 0f);
                sh.transform.localScale = new Vector3(w * 0.82f * shadowScale, 1f, w * 0.52f * shadowScale);
                var smf = sh.AddComponent<MeshFilter>();
                smf.sharedMesh = unitGroundQuad;
                var smr = sh.AddComponent<MeshRenderer>();
                smr.sharedMaterial = MatLib.SpriteBlend(shTex);
                smr.shadowCastingMode = ShadowCastingMode.Off;
                smr.receiveShadows = false;
                mpb.Clear();
                mpb.SetVector("_MainTex_ST", new Vector4(1f, 1f, 0f, 0f));
                mpb.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.42f));
                mpb.SetColor("_Emission", Color.black);
                smr.SetPropertyBlock(mpb);
            }
            return root;
        }

        /// <summary>Flat-on-ground sprite cell (lilies, pebbles, ground decals).</summary>
        public static GameObject CreateFlatCard(string name, Transform parent, Texture2D tex, int col, int row, int cols, int rows,
            float w, float d, bool lit = true, float yaw = 0f)
        {
            Ensure();
            EnsureQuad();
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = new Vector3(w, 1f, d);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = unitGroundQuad;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = lit ? MatLib.SpriteLit(tex) : MatLib.SpriteBlend(tex);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = lit;
            SetCell(mr, col, row, cols, rows, false, Color.white);
            return go;
        }
    }
}
