using UnityEngine;

namespace Filiz
{
    /// <summary>Sculpted 3D low-poly props with point-filtered pixel textures and real sun shadows.</summary>
    public static class LowPolyProps
    {
        static Color H(string s) { return Cfg.Hex(s); }

        public static GameObject Create(ObjType type, int seed, int fenceMask = 0)
        {
            switch (type)
            {
                case ObjType.Tree: return Tree(seed);
                case ObjType.Stump: return Stump(seed);
                case ObjType.Rock: return Rock(seed, 1f);
                case ObjType.RockSmall: return Rock(seed, 0.56f);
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
            bool pine = ((s * 7 + 3) % 5) < 2;
            var root = new GameObject("Tree");

            var trunk = new MeshKit.Builder();
            float th = pine ? 1.15f : 1.42f;
            LowPolyMesh.TaperedPrism(trunk, Vector3.zero, 0.36f, 0.16f, th, 8, H("4e311d"), H("7a4f30"), false, true, 0.09f, s + 11, (s % 6) * 15f);
            LowPolyMesh.TaperedPrism(trunk, Vector3.zero, 0.50f, 0.28f, 0.28f, 8, H("3e2514"), H("634128"), true, true, 0.14f, s + 23, 10f);
            if (!pine)
                LowPolyMesh.BevelBox(trunk, new Vector3(0.24f, 1.05f, 0.06f), new Vector3(0.40f, 0.12f, 0.12f), 0.015f, H("664227"), Quaternion.Euler(0f, 18f, 34f));
            MeshKit.MeshObject("Trunk", root.transform, trunk.Build("TreeTrunk"), Vector3.zero, MatLib.OpaqueWood);

            var leaves = new MeshKit.Builder();
            if (pine)
            {
                Color cBot = H("214e2e"), cMid = H("337341"), cTop = H("56a352");
                float yaw = (s % 9) * 12f;
                LowPolyMesh.TaperedPrism(leaves, new Vector3(0f, 0.72f, 0f), 1.40f, 0.42f, 0.96f, 10, cBot, cMid, true, true, 0.12f, s + 31, yaw);
                LowPolyMesh.TaperedPrism(leaves, new Vector3(0f, 1.34f, 0f), 1.18f, 0.32f, 0.94f, 10, cBot, cMid, true, true, 0.12f, s + 41, yaw + 18f);
                LowPolyMesh.TaperedPrism(leaves, new Vector3(0f, 1.96f, 0f), 0.92f, 0.22f, 0.90f, 9, cMid, cTop, true, true, 0.11f, s + 51, yaw + 36f);
                LowPolyMesh.TaperedPrism(leaves, new Vector3(0f, 2.58f, 0f), 0.62f, 0.04f, 0.86f, 8, cMid, LowPolyMesh.Lift(cTop, 1.12f), true, true, 0.09f, s + 61, yaw + 54f);
            }
            else
            {
                Color cBot = H("2d6230"), cMid = H("4b8d3c"), cTop = H("73b94e");
                LowPolyMesh.FacetedDome(leaves, new Vector3(0f, 2.02f, 0f), 1.32f, 1.02f, 1.24f, 4, 10, cBot, cMid, 0.08f, s + 61);
                LowPolyMesh.FacetedDome(leaves, new Vector3(-0.72f, 1.66f, 0.38f), 0.82f, 0.68f, 0.78f, 3, 8, cBot, cMid, 0.09f, s + 71);
                LowPolyMesh.FacetedDome(leaves, new Vector3(0.74f, 1.68f, -0.32f), 0.78f, 0.64f, 0.76f, 3, 8, cBot, cMid, 0.09f, s + 81);
                LowPolyMesh.FacetedDome(leaves, new Vector3(-0.24f, 1.72f, -0.68f), 0.74f, 0.62f, 0.72f, 3, 8, cBot, cMid, 0.08f, s + 85);
                LowPolyMesh.FacetedDome(leaves, new Vector3(0.32f, 1.76f, 0.66f), 0.72f, 0.60f, 0.72f, 3, 8, cBot, cMid, 0.08f, s + 89);
                LowPolyMesh.FacetedDome(leaves, new Vector3(0.10f, 2.58f, 0.12f), 0.86f, 0.68f, 0.82f, 3, 9, cMid, cTop, 0.07f, s + 91);
            }
            MeshKit.MeshObject("Leaves", root.transform, leaves.Build("TreeLeaves"), Vector3.zero, MatLib.OpaqueFoliage);
            return root;
        }

        static GameObject Stump(int seed)
        {
            var root = new GameObject("Stump");
            var b = new MeshKit.Builder();
            LowPolyMesh.TaperedPrism(b, Vector3.zero, 0.42f, 0.25f, 0.42f, 7, H("563722"), H("b88b58"), true, true, 0.12f, seed, 12f);
            LowPolyMesh.TaperedPrism(b, new Vector3(0f, 0.40f, 0f), 0.22f, 0.20f, 0.03f, 7, H("cfa06b"), H("e5bc84"), true, false, 0f, seed, 12f);
            MeshKit.MeshObject("Body", root.transform, b.Build("Stump"), Vector3.zero, MatLib.OpaqueWood);
            return root;
        }

        static GameObject Rock(int seed, float sc)
        {
            var root = new GameObject(sc < 0.8f ? "RockSmall" : "Rock");
            var b = new MeshKit.Builder();
            LowPolyMesh.FacetedDome(b, new Vector3(0f, 0.12f * sc, 0f), 0.60f * sc, 0.44f * sc, 0.54f * sc, 3, 7, H("5f656e"), H("9ca4ad"), 0.16f, seed + 3, -0.35f);
            LowPolyMesh.FacetedDome(b, new Vector3(0.28f * sc, 0.09f * sc, -0.20f * sc), 0.34f * sc, 0.25f * sc, 0.32f * sc, 2, 6, H("565c64"), H("88909a"), 0.14f, seed + 9, -0.35f);
            MeshKit.MeshObject("Body", root.transform, b.Build("Rock"), Vector3.zero, MatLib.OpaqueStone);
            return root;
        }

        static GameObject Bush(int seed, bool hasBerries)
        {
            var root = new GameObject(hasBerries ? "Bush" : "BushPicked");
            var f = new MeshKit.Builder();
            Color cBot = H("2f6834"), cTop = H("579c4b");
            LowPolyMesh.FacetedDome(f, new Vector3(0f, 0.32f, 0f), 0.56f, 0.42f, 0.54f, 3, 7, cBot, cTop, 0.10f, seed + 1, -0.55f);
            LowPolyMesh.FacetedDome(f, new Vector3(-0.28f, 0.22f, 0.16f), 0.36f, 0.28f, 0.35f, 2, 6, cBot, cTop, 0.10f, seed + 5, -0.55f);
            LowPolyMesh.FacetedDome(f, new Vector3(0.28f, 0.24f, -0.14f), 0.34f, 0.27f, 0.34f, 2, 6, cBot, cTop, 0.10f, seed + 9, -0.55f);
            MeshKit.MeshObject("Foliage", root.transform, f.Build("BushFoliage"), Vector3.zero, MatLib.OpaqueFoliage);
            if (hasBerries)
            {
                var br = new MeshKit.Builder();
                Color red = H("e23c42");
                Vector3[] pts = { new Vector3(-0.22f, 0.44f, 0.36f), new Vector3(0.18f, 0.52f, 0.30f), new Vector3(0.36f, 0.34f, -0.12f), new Vector3(-0.34f, 0.32f, -0.18f), new Vector3(0.05f, 0.62f, -0.15f) };
                for (int i = 0; i < pts.Length; i++)
                    LowPolyMesh.FacetedDome(br, pts[i], 0.08f, 0.08f, 0.08f, 2, 5, H("b8222a"), red);
                MeshKit.MeshObject("Berries", root.transform, br.Build("Berries"), Vector3.zero, MatLib.OpaqueCloth);
            }
            return root;
        }

        // Auto-connecting crisp white farm fence (N=1, E=2, S=4, W=8) like Farm to Fortune
        static GameObject Fence(int mask)
        {
            var root = new GameObject("Fence");
            var b = new MeshKit.Builder();
            Color cream = H("ebe6da"), cap = H("f7f3eb");
            LowPolyMesh.BevelBox(b, new Vector3(0f, 0.40f, 0f), new Vector3(0.20f, 0.80f, 0.20f), 0.025f, cream);
            LowPolyMesh.TaperedPrism(b, new Vector3(0f, 0.80f, 0f), 0.11f, 0.02f, 0.07f, 4, cream, cap, true, false, 0f, 0, 45f);
            if (mask == 0) mask = 2 | 8; // single isolated fence shows classic horizontal rail
            if ((mask & 1) != 0) AddFenceRails(b, new Vector3(0f, 0f, 0.26f), new Vector3(0.075f, 0.10f, 0.52f), cream);
            if ((mask & 4) != 0) AddFenceRails(b, new Vector3(0f, 0f, -0.26f), new Vector3(0.075f, 0.10f, 0.52f), cream);
            if ((mask & 2) != 0) AddFenceRails(b, new Vector3(0.26f, 0f, 0f), new Vector3(0.52f, 0.10f, 0.075f), cream);
            if ((mask & 8) != 0) AddFenceRails(b, new Vector3(-0.26f, 0f, 0f), new Vector3(0.52f, 0.10f, 0.075f), cream);
            MeshKit.MeshObject("Wood", root.transform, b.Build("Fence"), Vector3.zero, MatLib.OpaqueWood);
            return root;
        }

        static void AddFenceRails(MeshKit.Builder b, Vector3 xzOff, Vector3 size, Color col)
        {
            LowPolyMesh.BevelBox(b, xzOff + new Vector3(0f, 0.28f, 0f), size, 0.01f, col);
            LowPolyMesh.BevelBox(b, xzOff + new Vector3(0f, 0.56f, 0f), size, 0.01f, col);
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

        // Cozy shingled homestead cabin/barn replacing bare triangle tent
        static GameObject Tent()
        {
            var root = new GameObject("Tent");
            var stone = new MeshKit.Builder();
            LowPolyMesh.BevelBox(stone, new Vector3(0f, 0.06f, 0f), new Vector3(1.94f, 0.12f, 2.02f), 0.03f, H("7a808a"));
            LowPolyMesh.BevelBox(stone, new Vector3(0.76f, 1.12f, 0.48f), new Vector3(0.34f, 1.56f, 0.34f), 0.02f, H("6e747e")); // chimney
            MeshKit.MeshObject("Base", root.transform, stone.Build("CabinStone"), Vector3.zero, MatLib.OpaqueStone);

            var walls = new MeshKit.Builder();
            LowPolyMesh.BevelBox(walls, new Vector3(0f, 0.64f, 0.06f), new Vector3(1.74f, 1.04f, 1.72f), 0.02f, H("b94736")); // barn-red wood walls
            // White corner pillars & front porch step
            Color trim = H("efe9db");
            float[] cx = { -0.85f, 0.85f }, cz = { -0.78f, 0.90f };
            foreach (float x in cx) foreach (float z in cz)
                LowPolyMesh.BevelBox(walls, new Vector3(x, 0.64f, z), new Vector3(0.14f, 1.08f, 0.14f), 0.01f, trim);
            LowPolyMesh.BevelBox(walls, new Vector3(0f, 0.08f, -0.96f), new Vector3(1.06f, 0.10f, 0.34f), 0.015f, H("9c6a42")); // step
            // Wooden front barn door + white X frame
            LowPolyMesh.BevelBox(walls, new Vector3(0f, 0.48f, -0.82f), new Vector3(0.68f, 0.78f, 0.08f), 0.01f, H("6d4528"));
            LowPolyMesh.BevelBox(walls, new Vector3(-0.34f, 0.49f, -0.84f), new Vector3(0.08f, 0.82f, 0.08f), 0.008f, trim);
            LowPolyMesh.BevelBox(walls, new Vector3(0.34f, 0.49f, -0.84f), new Vector3(0.08f, 0.82f, 0.08f), 0.008f, trim);
            LowPolyMesh.BevelBox(walls, new Vector3(0f, 0.88f, -0.84f), new Vector3(0.76f, 0.08f, 0.08f), 0.008f, trim);
            LowPolyMesh.BevelBox(walls, new Vector3(0f, 0.48f, -0.85f), new Vector3(0.64f, 0.07f, 0.04f), 0.005f, trim, Quaternion.Euler(0f, 0f, 42f));
            LowPolyMesh.BevelBox(walls, new Vector3(0f, 0.48f, -0.85f), new Vector3(0.64f, 0.07f, 0.04f), 0.005f, trim, Quaternion.Euler(0f, 0f, -42f));
            MeshKit.MeshObject("Walls", root.transform, walls.Build("CabinWalls"), Vector3.zero, MatLib.OpaqueWood);

            var roof = new MeshKit.Builder();
            LowPolyMesh.GablePrism(roof, new Vector3(0f, 1.12f, 0.06f), 2.16f, 0.82f, 2.04f, H("56464e"), H("ede6d8"), 0f);
            MeshKit.MeshObject("Roof", root.transform, roof.Build("CabinRoof"), Vector3.zero, MatLib.OpaqueShingle);

            // Cozy glowing amber side window facing southeast
            var win = new MeshKit.Builder();
            LowPolyMesh.BevelBox(win, new Vector3(-0.88f, 0.66f, -0.05f), new Vector3(0.06f, 0.36f, 0.40f), 0.008f, H("ffe28a"));
            LowPolyMesh.BevelBox(win, new Vector3(0f, 0.66f, -0.83f), new Vector3(0.18f, 0.14f, 0.04f), 0.004f, H("ffe28a"));
            MeshKit.MeshObject("WindowGlow", root.transform, win.Build("CabinWin"), Vector3.zero, MatLib.Unlit, Color.white, H("ffb23c") * 0.75f, false);
            return root;
        }

        static GameObject Workbench()
        {
            var root = new GameObject("Workbench");
            var wd = new MeshKit.Builder();
            Color leg = H("664226"), top = H("a67449");
            float[] lx = { -0.58f, 0.58f }, lz = { -0.32f, 0.32f };
            foreach (float x in lx) foreach (float z in lz) LowPolyMesh.BevelBox(wd, new Vector3(x, 0.32f, z), new Vector3(0.14f, 0.64f, 0.14f), 0.015f, leg);
            LowPolyMesh.BevelBox(wd, new Vector3(0f, 0.22f, 0f), new Vector3(1.18f, 0.06f, 0.52f), 0.01f, leg);
            LowPolyMesh.BevelBox(wd, new Vector3(0f, 0.69f, 0f), new Vector3(1.42f, 0.12f, 0.84f), 0.02f, top);
            LowPolyMesh.BevelBox(wd, new Vector3(0.24f, 0.78f, -0.05f), new Vector3(0.42f, 0.06f, 0.14f), 0.01f, H("d4a46a"), Quaternion.Euler(0f, -18f, 0f));
            MeshKit.MeshObject("Wood", root.transform, wd.Build("BenchWood"), Vector3.zero, MatLib.OpaqueWood);

            var tools = new MeshKit.Builder();
            LowPolyMesh.BevelBox(tools, new Vector3(-0.32f, 0.79f, 0.10f), new Vector3(0.32f, 0.04f, 0.12f), 0.005f, H("aeb6bf"), Quaternion.Euler(0f, 24f, 0f));
            LowPolyMesh.BevelBox(tools, new Vector3(-0.18f, 0.79f, -0.14f), new Vector3(0.18f, 0.08f, 0.12f), 0.01f, H("7c838c"), Quaternion.Euler(0f, -12f, 0f));
            MeshKit.MeshObject("Tools", root.transform, tools.Build("BenchTools"), Vector3.zero, MatLib.OpaqueStone);
            return root;
        }

        static GameObject Lantern()
        {
            var root = new GameObject("Lantern");
            var wd = new MeshKit.Builder();
            LowPolyMesh.TaperedPrism(wd, Vector3.zero, 0.09f, 0.07f, 1.38f, 6, H("563722"), H("744c2f"), true, false);
            LowPolyMesh.BevelBox(wd, new Vector3(0.16f, 1.32f, 0f), new Vector3(0.40f, 0.07f, 0.08f), 0.01f, H("684227"));
            MeshKit.MeshObject("Post", root.transform, wd.Build("LanternPost"), Vector3.zero, MatLib.OpaqueWood);
            var st = new MeshKit.Builder();
            LowPolyMesh.BevelBox(st, new Vector3(0.30f, 1.24f, 0f), new Vector3(0.18f, 0.06f, 0.18f), 0.02f, H("343942"));
            LowPolyMesh.BevelBox(st, new Vector3(0.30f, 1.02f, 0f), new Vector3(0.18f, 0.05f, 0.18f), 0.01f, H("343942"));
            MeshKit.MeshObject("Cap", root.transform, st.Build("LanternCap"), Vector3.zero, MatLib.OpaqueStone);
            var gl = new MeshKit.Builder();
            LowPolyMesh.BevelBox(gl, new Vector3(0.30f, 1.13f, 0f), new Vector3(0.14f, 0.16f, 0.14f), 0.01f, H("ffd46e"));
            MeshKit.MeshObject("Glass", root.transform, gl.Build("LanternGlass"), Vector3.zero, MatLib.Unlit, Color.white, H("ffb23c") * 0.9f, false);
            return root;
        }

        static GameObject Crate()
        {
            var root = new GameObject("Crate");
            var wd = new MeshKit.Builder();
            LowPolyMesh.BevelBox(wd, new Vector3(-0.14f, 0.30f, 0.04f), new Vector3(0.62f, 0.60f, 0.62f), 0.025f, H("a37246"), Quaternion.Euler(0f, 12f, 0f));
            LowPolyMesh.TaperedPrism(wd, new Vector3(0.32f, 0f, -0.14f), 0.22f, 0.20f, 0.56f, 8, H("7c5230"), H("9c6a42"), true, true);
            MeshKit.MeshObject("Wood", root.transform, wd.Build("Crate"), Vector3.zero, MatLib.OpaqueWood);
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
            // Stage 3 or 4: leafy mound (low cushion for stage 4 so orange pumpkin sits proudly on top)
            float ly = stage == 4 ? 0.09f : 0.18f;
            float lry = stage == 4 ? 0.10f : 0.22f;
            LowPolyMesh.FacetedDome(f, new Vector3(0f, ly, 0f), 0.36f, lry, 0.34f, 2, 6, leafD, leafL, 0.1f, stage * 7, -0.45f);
            MeshKit.MeshObject("Leaves", root.transform, f.Build("CropLeaves"), Vector3.zero, MatLib.OpaqueFoliage);
            if (stage == 3)
            {
                var fl = new MeshKit.Builder();
                LowPolyMesh.FacetedDome(fl, new Vector3(0.10f, 0.36f, -0.08f), 0.09f, 0.09f, 0.09f, 2, 5, H("e69d2c"), H("ffe066"));
                LowPolyMesh.FacetedDome(fl, new Vector3(-0.14f, 0.30f, 0.10f), 0.08f, 0.08f, 0.08f, 2, 5, H("e69d2c"), H("ffe066"));
                MeshKit.MeshObject("Buds", root.transform, fl.Build("CropBuds"), Vector3.zero, MatLib.OpaqueCloth);
            }
            else
            {
                var pk = new MeshKit.Builder();
                LowPolyMesh.FacetedDome(pk, new Vector3(0f, 0.29f, 0f), 0.31f, 0.23f, 0.30f, 3, 8, H("cc5c1b"), H("ff9428"), 0.04f, 44, -0.55f);
                MeshKit.MeshObject("Fruit", root.transform, pk.Build("Pumpkin"), Vector3.zero, MatLib.OpaqueCloth);
                var st = new MeshKit.Builder();
                LowPolyMesh.TaperedPrism(st, new Vector3(0f, 0.48f, 0f), 0.06f, 0.03f, 0.14f, 5, H("446e2b"), H("5c8e38"), true, false, 0f, 0, 12f);
                MeshKit.MeshObject("Stem", root.transform, st.Build("PumpkinStem"), Vector3.zero, MatLib.OpaqueFoliage);
            }
            return root;
        }
    }
}
