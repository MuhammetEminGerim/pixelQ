using UnityEngine;

namespace Filiz
{
    /// <summary>3D low-poly props with point-filtered pixel textures and auto-connecting fences.</summary>
    public static class Props
    {
        public static ObjType BuildToObj(BuildKind k)
        {
            switch (k)
            {
                case BuildKind.Fence: return ObjType.Fence;
                case BuildKind.Campfire: return ObjType.Campfire;
                case BuildKind.Tent: return ObjType.Tent;
                case BuildKind.Workbench: return ObjType.Workbench;
                default: return ObjType.None;
            }
        }

        public static GameObject Create(ObjType type, int seed, Material overrideMat = null, Color? tint = null)
        {
            return Create(type, seed, 0, overrideMat, tint);
        }

        public static GameObject Create(ObjType type, int seed, int fenceMask, Material overrideMat = null, Color? tint = null)
        {
            GameObject go = LowPolyProps.Create(type, seed, fenceMask);
            if (go != null) go.name = type.ToString();
            if (overrideMat != null) ApplyOverride(go, overrideMat, tint ?? new Color(1f, 1f, 1f, 0.55f));
            return go;
        }

        public static void ApplyOverride(GameObject root, Material mat, Color tint)
        {
            if (root == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (r.gameObject.name == "Shadow") { r.enabled = false; continue; }
                r.sharedMaterial = mat;
                MatLib.Set(r, tint);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        public static GameObject CreateCrop(int stage)
        {
            return LowPolyProps.CreateCrop(stage);
        }
    }
}
