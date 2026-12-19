using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Filiz
{
    /// <summary>Loads, caches, normalizes, and applies CelPixel/CelCutout materials to CC0 Quaternius & KayKit FBX models.</summary>
    public static class ModelKit
    {
        static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Material> matCache = new Dictionary<string, Material>();
        static Shader celOpaque, celCutout, celCutoutFade;

        static void EnsureShaders()
        {
            if (celOpaque == null) celOpaque = Resources.Load<Shader>("Shaders/FilizVertexColor");
            if (celCutout == null) celCutout = Resources.Load<Shader>("Shaders/FilizCelCutout");
            if (celCutoutFade == null) celCutoutFade = Resources.Load<Shader>("Shaders/FilizCelCutoutFade");
        }

        public static GameObject LoadPrefab(string resPath)
        {
            GameObject p;
            if (prefabs.TryGetValue(resPath, out p)) return p;
            p = Resources.Load<GameObject>(resPath);
            prefabs[resPath] = p;
            return p;
        }

        public static Texture2D LoadTex(string resPath)
        {
            Texture2D t;
            if (textures.TryGetValue(resPath, out t)) return t;
            t = Resources.Load<Texture2D>(resPath);
            if (t != null) t.filterMode = FilterMode.Point;
            textures[resPath] = t;
            return t;
        }

        public static Material GetMat(string key, Texture2D tex, bool cutout, bool fade = false, Color? modelTint = null)
        {
            EnsureShaders();
            Color mt = modelTint ?? Color.white;
            string mk = key + (fade ? "_fade" : cutout ? "_cut" : "_op") + (modelTint.HasValue ? "_" + ColorUtility.ToHtmlStringRGB(mt) : "");
            Material m;
            if (matCache.TryGetValue(mk, out m) && m != null) return m;
            Shader sh = fade ? celCutoutFade : (cutout ? celCutout : celOpaque);
            m = new Material(sh) { name = "MK_" + mk };
            m.SetTexture("_MainTex", tex != null ? tex : Texture2D.whiteTexture);
            m.SetColor("_BaseColor", fade ? new Color(mt.r, mt.g, mt.b, 0.32f) : Color.white);
            if (!fade) m.SetColor("_Tint", mt);
            if (cutout && !fade) m.SetFloat("_Cutoff", 0.38f);
            matCache[mk] = m;
            return m;
        }

        public static GameObject Spawn(string name, string prefabPath, float targetSize, bool sizeByHeight,
            string mainTexPath, string leafTexPath = null, float yawDeg = 0f, bool shadow = true, Color? leafTint = null, Color? bodyTint = null)
        {
            GameObject prefab = LoadPrefab(prefabPath);
            if (prefab == null) return null;

            var root = new GameObject(name);
            var inst = Object.Instantiate(prefab, root.transform, false);
            inst.name = "Model";
            inst.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);

            Texture2D mainTex = string.IsNullOrEmpty(mainTexPath) ? null : LoadTex(mainTexPath);
            Texture2D leafTex = string.IsNullOrEmpty(leafTexPath) ? null : LoadTex(leafTexPath);

            var renderers = inst.GetComponentsInChildren<Renderer>(true);
            for (int ri = 0; ri < renderers.Length; ri++)
            {
                Renderer r = renderers[ri];
                r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.receiveShadows = true;
                Material[] mats = r.sharedMaterials;
                bool hasLeaf = false;
                for (int mi = 0; mi < mats.Length; mi++)
                {
                    string mn = mats[mi] != null ? mats[mi].name.ToLowerInvariant() : "";
                    bool isLeaf = leafTex != null && (mn.Contains("leaf") || mn.Contains("leaves") || mn.Contains("foliage") || mn.Contains("bush"));
                    if (isLeaf) hasLeaf = true;
                    Texture2D tx = isLeaf ? leafTex : mainTex;
                    mats[mi] = GetMat(isLeaf ? leafTexPath : (mainTexPath ?? "white"), tx, isLeaf, false, isLeaf ? leafTint : bodyTint);
                }
                r.sharedMaterials = mats;
                if (hasLeaf && r.gameObject.name != "Leaves")
                {
                    // Tag renderer gameobject if dedicated leaf mesh
                    if (mats.Length == 1) r.gameObject.name = "Leaves";
                }
            }

            // Compute world bounds at origin to normalize exact height/width and ground y=0
            Bounds b = new Bounds(Vector3.zero, Vector3.zero);
            bool hasB = false;
            for (int ri = 0; ri < renderers.Length; ri++)
            {
                if (!renderers[ri].enabled) continue;
                if (!hasB) { b = renderers[ri].bounds; hasB = true; }
                else b.Encapsulate(renderers[ri].bounds);
            }
            if (hasB)
            {
                float cur = sizeByHeight ? b.size.y : Mathf.Max(b.size.x, b.size.z);
                float sc = cur > 0.0001f ? targetSize / cur : 1f;
                inst.transform.localScale = Vector3.one * sc;
                // Re-anchor bottom to y = 0 and center XZ
                Vector3 c = b.center * sc;
                float minY = b.min.y * sc;
                inst.transform.localPosition = new Vector3(-c.x, -minY, -c.z);
            }
            return root;
        }
    }
}
