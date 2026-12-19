using UnityEngine;

namespace Filiz
{
    /// <summary>Spawns CC0 Quaternius & KayKit 3D models (normalized & pixel-shaded) with procedural fallback.</summary>
    public static class LowPolyProps
    {
        static Color H(string s) { return Cfg.Hex(s); }

        public static GameObject Create(ObjType type, int seed, int fenceMask = 0)
        {
            switch (type)
            {
                case ObjType.Tree: return Tree(seed);
                case ObjType.Stump: return Stump(seed);
                case ObjType.Rock: return Rock(seed, 1.15f);
                case ObjType.RockSmall: return Rock(seed, 0.58f);
                case ObjType.Bush: return Bush(seed, true);
                case ObjType.BushPicked: return Bush(seed, false);
                case ObjType.Fence: return Fence(fenceMask);
                case ObjType.Campfire: return Campfire();
                case ObjType.Tent: return Tent();
                case ObjType.Workbench: return Workbench();
                case ObjType.Lantern: return Lantern();
                case ObjType.Crate: return Crate();
                default: return null;
            }
        }

        public static GameObject Monolith(int seed)
        {
            var root = new GameObject("Monolith");
            var stone = new MeshKit.Builder();
            LowPolyMesh.FacetedDome(stone, new Vector3(0f, 0.14f, 0f), 0.72f, 0.24f, 0.68f, 3, 7, H("5c626a"), H("79808a"), 0.12f, seed + 1, -0.3f);
            LowPolyMesh.TaperedPrism(stone, new Vector3(0f, 0.22f, 0f), 0.42f, 0.24f, 2.05f, 6, H("596069"), H("8b949e"), true, false, 0.1f, seed + 3, 18f);
            MeshKit.MeshObject("Stone", root.transform, stone.Build("Monolith"), Vector3.zero, MatLib.OpaqueStone);
            var rune = new MeshKit.Builder();
            LowPolyMesh.BevelBox(rune, new Vector3(0f, 1.15f, -0.31f), new Vector3(0.14f, 0.64f, 0.06f), 0.01f, H("7ef5d8"));
            MeshKit.MeshObject("Rune", root.transform, rune.Build("MonolithRune"), Vector3.zero, MatLib.Unlit, Color.white, H("5ce6c8") * 0.65f, false);
            return root;
        }

        static GameObject Tree(int seed)
        {
            int s = Mathf.Abs(seed);
            float yaw = (s % 12) * 30f;
            int pick = (s * 7 + 3) % 10;
            GameObject go;
            if (pick < 4)
            {
                string m = "Models/Quaternius/PineTree_" + (1 + (s % 3));
                go = ModelKit.Spawn("Tree", m, 4.35f, true, "Models/Quaternius/Textures/PineTree_Bark", "Models/Quaternius/Textures/PineTree_Leaves",
                    yaw, true, new Color(0.42f, 0.68f, 0.44f, 1f), new Color(0.85f, 0.78f, 0.72f, 1f));
            }
            else if (pick < 8)
            {
                string m = "Models/Quaternius/NormalTree_" + (1 + (s % 3));
                go = ModelKit.Spawn("Tree", m, 4.05f, true, "Models/Quaternius/Textures/NormalTree_Bark", "Models/Quaternius/Textures/NormalTree_Leaves",
                    yaw, true, new Color(0.56f, 0.78f, 0.42f, 1f), new Color(0.86f, 0.78f, 0.72f, 1f));
            }
            else if (pick == 8)
            {
                go = ModelKit.Spawn("Tree", "Models/Quaternius/MapleTree_1", 4.10f, true, "Models/Quaternius/Textures/MapleTree_Bark", "Models/Quaternius/Textures/MapleTree_Leaves",
                    yaw, true, new Color(0.84f, 0.56f, 0.34f, 1f), new Color(0.86f, 0.78f, 0.72f, 1f));
            }
            else
            {
                go = ModelKit.Spawn("Tree", "Models/Quaternius/BirchTree_1", 4.20f, true, "Models/Quaternius/Textures/BirchTree_Bark", "Models/Quaternius/Textures/BirchTree_Leaves",
                    yaw, true, new Color(0.64f, 0.78f, 0.44f, 1f), new Color(0.88f, 0.86f, 0.82f, 1f));
            }
            if (go != null) return go;
            return new GameObject("Tree");
        }

        static GameObject Stump(int seed)
        {
            float yaw = (Mathf.Abs(seed) % 8) * 45f;
            GameObject go = ModelKit.Spawn("Stump", "Models/KayKit/tree_single_A_cut", 0.92f, false, "Models/KayKit/Textures/hexagons_medieval", null, yaw);
            return go ?? new GameObject("Stump");
        }

        static GameObject Rock(int seed, float width)
        {
            int s = Mathf.Abs(seed);
            float yaw = (s % 12) * 30f;
            string m = "Models/Quaternius/Rock_" + (1 + (s % 3));
            GameObject go = ModelKit.Spawn(width < 0.8f ? "RockSmall" : "Rock", m, width, false, "Models/Quaternius/Textures/Rocks", null, yaw);
            return go ?? new GameObject("Rock");
        }

        static GameObject Bush(int seed, bool hasBerries)
        {
            int s = Mathf.Abs(seed);
            float yaw = (s % 12) * 30f;
            string m = hasBerries ? "Models/Quaternius/Bush_Flowers" : "Models/Quaternius/Bush";
            GameObject go = ModelKit.Spawn(hasBerries ? "Bush" : "BushPicked", m, hasBerries ? 1.18f : 1.02f, false,
                "Models/Quaternius/Textures/Bush_Leaves", "Models/Quaternius/Textures/Bush_Leaves", yaw, true,
                new Color(0.54f, 0.76f, 0.42f, 1f), new Color(0.54f, 0.76f, 0.42f, 1f));
            if (go != null && hasBerries)
            {
                // Add bright red berry highlights on bush flowers so gatherable bushes stand out immediately
                var br = new MeshKit.Builder();
                Color red = H("e83a44");
                Vector3[] pts = { new Vector3(-0.22f, 0.50f, 0.24f), new Vector3(0.20f, 0.56f, 0.22f), new Vector3(0.28f, 0.36f, -0.18f), new Vector3(-0.28f, 0.38f, -0.16f) };
                for (int i = 0; i < pts.Length; i++) LowPolyMesh.FacetedDome(br, pts[i], 0.08f, 0.08f, 0.08f, 2, 5, H("b8222a"), red);
                MeshKit.MeshObject("Berries", go.transform, br.Build("Berries"), Vector3.zero, MatLib.OpaqueCloth);
            }
            return go ?? new GameObject("Bush");
        }

        static GameObject Fence(int mask)
        {
            bool hasN = (mask & 1) != 0, hasE = (mask & 2) != 0, hasS = (mask & 4) != 0, hasW = (mask & 8) != 0;
            bool ns = (hasN || hasS) && !hasE && !hasW;
            bool corner = (hasN || hasS) && (hasE || hasW);
            // KayKit fence_wood_straight spans along Z natively -> 0 deg connects N/S, 90 deg connects E/W
            if (!corner)
            {
                GameObject go = ModelKit.Spawn("Fence", "Models/KayKit/fence_wood_straight", 1.05f, false, "Models/KayKit/Textures/hexagons_medieval", null, ns ? 0f : 90f);
                return go ?? new GameObject("Fence");
            }
            var root = new GameObject("Fence");
            GameObject f1 = ModelKit.Spawn("FenceNS", "Models/KayKit/fence_wood_straight", 0.64f, false, "Models/KayKit/Textures/hexagons_medieval", null, 0f);
            GameObject f2 = ModelKit.Spawn("FenceEW", "Models/KayKit/fence_wood_straight", 0.64f, false, "Models/KayKit/Textures/hexagons_medieval", null, 90f);
            if (f1 != null) { f1.transform.SetParent(root.transform, false); f1.transform.localPosition = new Vector3(0f, 0f, hasN && !hasS ? 0.20f : hasS && !hasN ? -0.20f : 0f); }
            if (f2 != null) { f2.transform.SetParent(root.transform, false); f2.transform.localPosition = new Vector3(hasE && !hasW ? 0.20f : hasW && !hasE ? -0.20f : 0f, 0f, 0f); }
            return root;
        }

        static GameObject Campfire()
        {
            var root = new GameObject("Campfire");
            var st = new MeshKit.Builder();
            for (int i = 0; i < 8; i++)
            {
                float a = i * (Mathf.PI * 2f / 8f);
                Vector3 p = new Vector3(Mathf.Cos(a) * 0.42f, 0.09f, Mathf.Sin(a) * 0.42f);
                LowPolyMesh.FacetedDome(st, p, 0.15f, 0.11f, 0.14f, 2, 5, H("5c6068"), H("8b929c"), 0.15f, i * 13, -0.35f);
            }
            MeshKit.MeshObject("Stones", root.transform, st.Build("FireStones"), Vector3.zero, MatLib.OpaqueStone);
            var wd = new MeshKit.Builder();
            for (int i = 0; i < 4; i++)
                LowPolyMesh.BevelBox(wd, new Vector3(0f, 0.11f, 0f), new Vector3(0.11f, 0.10f, 0.58f), 0.015f, H("5b3b24"), Quaternion.Euler(14f, i * 45f, 0f));
            MeshKit.MeshObject("Logs", root.transform, wd.Build("FireLogs"), Vector3.zero, MatLib.OpaqueWood);
            var em = new MeshKit.Builder();
            LowPolyMesh.FacetedDome(em, new Vector3(0f, 0.06f, 0f), 0.26f, 0.08f, 0.26f, 2, 6, H("b83814"), H("ff942e"));
            MeshKit.MeshObject("Embers", root.transform, em.Build("FireEmbers"), Vector3.zero, MatLib.Unlit, Color.white, H("ff6f1c") * 0.9f, false);
            return root;
        }

        static GameObject Tent()
        {
            GameObject go = ModelKit.Spawn("Tent", "Models/KayKit/building_home_A_red", 2.25f, false, "Models/KayKit/Textures/hexagons_medieval", null, 180f);
            return go ?? new GameObject("Tent");
        }

        static GameObject Workbench()
        {
            GameObject go = ModelKit.Spawn("Workbench", "Models/KayKit/table_medium_decorated_A", 1.50f, false, "Models/KayKit/Textures/dungeon_texture", null, 0f);
            return go ?? new GameObject("Workbench");
        }

        static GameObject Lantern()
        {
            GameObject go = ModelKit.Spawn("Lantern", "Models/KayKit/post_lantern", 1.55f, true, "Models/KayKit/Textures/halloweenbits_texture", null, -30f);
            return go ?? new GameObject("Lantern");
        }

        static GameObject Crate()
        {
            var root = new GameObject("Crate");
            GameObject c = ModelKit.Spawn("CrateBox", "Models/KayKit/crate_A_big", 0.68f, false, "Models/KayKit/Textures/hexagons_medieval", null, 14f);
            GameObject b = ModelKit.Spawn("Barrel", "Models/KayKit/barrel", 0.46f, false, "Models/KayKit/Textures/hexagons_medieval", null, 0f);
            if (c != null) { c.transform.SetParent(root.transform, false); c.transform.localPosition = new Vector3(-0.14f, 0f, 0.05f); }
            if (b != null) { b.transform.SetParent(root.transform, false); b.transform.localPosition = new Vector3(0.30f, 0f, -0.14f); }
            return root;
        }

        public static GameObject CreateCrop(int stage)
        {
            var root = new GameObject("Crop" + stage);
            var f = new MeshKit.Builder();
            Color leafD = H("387d38"), leafL = H("66b44c");
            if (stage <= 1)
            {
                LowPolyMesh.BevelBox(f, new Vector3(-0.08f, 0.12f, 0f), new Vector3(0.15f, 0.05f, 0.08f), 0.01f, leafL, Quaternion.Euler(0f, 15f, -24f));
                LowPolyMesh.BevelBox(f, new Vector3(0.08f, 0.12f, 0f), new Vector3(0.15f, 0.05f, 0.08f), 0.01f, leafD, Quaternion.Euler(0f, -15f, 24f));
                MeshKit.MeshObject("Leaves", root.transform, f.Build("Crop1"), Vector3.zero, MatLib.OpaqueFoliage);
                return root;
            }
            if (stage == 2)
            {
                for (int k = 0; k < 4; k++)
                {
                    float a = k * 90f + 20f;
                    LowPolyMesh.BevelBox(f, Quaternion.Euler(0f, a, 0f) * new Vector3(0.14f, 0.15f, 0f), new Vector3(0.24f, 0.06f, 0.13f), 0.015f, k % 2 == 0 ? leafL : leafD, Quaternion.Euler(0f, a, 18f));
                }
                MeshKit.MeshObject("Leaves", root.transform, f.Build("Crop2"), Vector3.zero, MatLib.OpaqueFoliage);
                return root;
            }
            if (stage == 3)
            {
                LowPolyMesh.FacetedDome(f, new Vector3(0f, 0.18f, 0f), 0.34f, 0.20f, 0.32f, 2, 6, leafD, leafL, 0.1f, 21, -0.45f);
                MeshKit.MeshObject("Leaves", root.transform, f.Build("CropLeaves"), Vector3.zero, MatLib.OpaqueFoliage);
                var fl = new MeshKit.Builder();
                LowPolyMesh.FacetedDome(fl, new Vector3(0.10f, 0.36f, -0.08f), 0.09f, 0.09f, 0.09f, 2, 5, H("e69d2c"), H("ffe066"));
                LowPolyMesh.FacetedDome(fl, new Vector3(-0.14f, 0.30f, 0.10f), 0.08f, 0.08f, 0.08f, 2, 5, H("e69d2c"), H("ffe066"));
                MeshKit.MeshObject("Buds", root.transform, fl.Build("CropBuds"), Vector3.zero, MatLib.OpaqueCloth);
                return root;
            }
            // Stage 4: real sculpted KayKit pumpkin sitting on leaf pad!
            LowPolyMesh.FacetedDome(f, new Vector3(0f, 0.06f, 0f), 0.36f, 0.08f, 0.34f, 2, 6, leafD, leafL, 0.1f, 28, -0.45f);
            MeshKit.MeshObject("Leaves", root.transform, f.Build("CropLeaves"), Vector3.zero, MatLib.OpaqueFoliage);
            GameObject pk = ModelKit.Spawn("Pumpkin", "Models/KayKit/pumpkin_orange", 0.56f, false, "Models/KayKit/Textures/halloweenbits_texture", null, 18f);
            if (pk != null) { pk.transform.SetParent(root.transform, false); pk.transform.localPosition = new Vector3(0f, 0.08f, 0f); }
            return root;
        }
    }
}
