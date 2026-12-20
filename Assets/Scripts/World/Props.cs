using UnityEngine;

namespace Filiz
{
    /// <summary>Concept-1 cohesive pixel-art sprite cards with real sun cast shadows (zero mismatched 3D assets).</summary>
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
                case BuildKind.Sprinkler: return ObjType.Sprinkler;
                case BuildKind.Lantern: return ObjType.Lantern;
                case BuildKind.Planter: return ObjType.Planter;
                case BuildKind.Bench: return ObjType.Bench;
                case BuildKind.Well: return ObjType.Well;
                case BuildKind.Crate: return ObjType.Crate;
                case BuildKind.Pier: return ObjType.Pier;
                default: return ObjType.None;
            }
        }

        public static GameObject Create(ObjType type, int seed, Material overrideMat = null, Color? tint = null)
        {
            return Create(type, seed, 0, overrideMat, tint);
        }

        public static GameObject Create(ObjType type, int seed, int fenceMask, Material overrideMat = null, Color? tint = null)
        {
            GameObject go;
            switch (type)
            {
                case ObjType.Tree: go = Tree(seed); break;
                case ObjType.Stump: go = Card("Stump", PixelSprites.Nature, 0, 1, 4, 2, 1.05f, 1.05f); break;
                case ObjType.Rock: go = Rock(seed); break;
                case ObjType.RockSmall: go = Card("RockSmall", PixelSprites.Nature, 1, 1, 4, 2, 0.80f, 0.72f); break;
                case ObjType.Bush: go = Card("Bush", PixelSprites.Nature, 0, 0, 4, 2, 1.38f, 1.32f); break;
                case ObjType.BushPicked: go = Card("BushPicked", PixelSprites.Nature, 1, 0, 4, 2, 1.24f, 1.20f); break;
                case ObjType.Fence: go = Card("Fence", PixelSprites.Camp, 1, 1, 4, 2, 1.34f, 1.30f); break;
                case ObjType.Campfire: go = Card("Campfire", PixelSprites.Camp, 1, 0, 4, 2, 1.55f, 1.45f); break;
                case ObjType.Tent: go = Card("Tent", PixelSprites.Camp, 0, 0, 4, 2, 2.70f, 2.55f); break;
                case ObjType.Workbench: go = Card("Workbench", PixelSprites.Camp, 2, 0, 4, 2, 2.05f, 1.90f); break;
                case ObjType.Lantern: go = Card("Lantern", PixelSprites.Camp, 0, 1, 4, 2, 1.15f, 1.35f); break;
                case ObjType.Crate: go = Card("Crate", PixelSprites.Camp, 3, 0, 4, 2, 1.25f, 1.20f); break;
                case ObjType.Cabin: go = Card("Cabin", PixelSprites.Homestead, 0, 0, 4, 2, 3.15f, 3.05f); break;
                case ObjType.Farmhouse: go = Card("Farmhouse", PixelSprites.Homestead, 1, 0, 4, 2, 3.55f, 3.35f); break;
                case ObjType.Sprinkler: go = Card("Sprinkler", PixelSprites.Homestead, 2, 0, 4, 2, 1.12f, 1.12f); break;
                case ObjType.Planter: go = Card("Planter", PixelSprites.Homestead, 3, 0, 4, 2, 1.28f, 1.12f); break;
                case ObjType.Bench: go = Card("Bench", PixelSprites.Homestead, 0, 1, 4, 2, 1.48f, 1.22f); break;
                case ObjType.Well: go = Card("Well", PixelSprites.Homestead, 1, 1, 4, 2, 1.75f, 1.95f); break;
                case ObjType.Pier: go = PixelSprites.CreateFlatCard("Pier", null, PixelSprites.Homestead, 2, 1, 4, 2, 1.25f, 1.25f, true, 0f); break;
                case ObjType.CaveEntrance: go = Card("CaveEntrance", PixelSprites.Homestead, 3, 1, 4, 2, 3.25f, 3.05f); break;
                default: return null;
            }
            if (go != null) go.name = type.ToString();
            if (overrideMat != null) ApplyOverride(go, overrideMat, tint ?? new Color(1f, 1f, 1f, 0.55f));
            return go;
        }

        static GameObject Card(string name, Texture2D tex, int col, int row, int cols, int rows, float w, float h)
        {
            return PixelSprites.CreateCard(name, null, tex, col, row, cols, rows, w, h, true, true, 0.72f, true);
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

        static GameObject Tree(int seed)
        {
            int s = Mathf.Abs(seed);
            bool pine = ((s * 7 + 3) % 5) < 2;
            int col = pine ? 2 + (s % 2) : (s % 2);
            var go = PixelSprites.CreateCard("Tree", null, PixelSprites.Trees, col, 0, 4, 1, 3.45f, 4.25f, true, true, 0.65f, true);
            Transform leaves = go.transform.Find("Sprite");
            if (leaves != null) leaves.name = "Leaves";
            return go;
        }

        static GameObject Rock(int seed)
        {
            int s = Mathf.Abs(seed);
            return Card("Rock", PixelSprites.Nature, 2 + (s % 2), 0, 4, 2, 1.22f, 1.15f);
        }

        public static GameObject CreateCrop(int stage, int cropType = 0)
        {
            if (stage >= 4 && cropType >= 1 && cropType <= 4 && PixelSprites.CropsMulti != null)
            {
                float sz = cropType == 3 ? 1.32f : 1.18f; // Corn grows taller!
                return PixelSprites.CreateCard("CropM" + cropType, null, PixelSprites.CropsMulti, cropType - 1, 0, 4, 2, sz, sz, true, true, 0.55f, true);
            }
            int col = Mathf.Clamp(stage - 1, 0, 3);
            var go = PixelSprites.CreateCard("Crop" + stage, null, PixelSprites.Crops, col, 0, 4, 1, 1.16f, 1.16f, true, true, 0.55f, true);
            if (cropType == 4 && stage >= 2)
            {
                Transform sp = go.transform.Find("Sprite");
                if (sp != null) PixelSprites.SetCell(sp.GetComponent<Renderer>(), col, 0, 4, 1, false, Cfg.Hex("c4f4f8"));
            }
            return go;
        }
    }
}
