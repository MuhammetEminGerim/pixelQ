using UnityEngine;

namespace Filiz
{
    public static class Props
    {
        static Color H(string s) { return Cfg.Hex(s); }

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
            GameObject go;
            switch (type)
            {
                case ObjType.Tree: go = Tree(seed); break;
                case ObjType.Stump: go = Stump(); break;
                case ObjType.Rock: go = Rock(seed); break;
                case ObjType.RockSmall: go = RockSmall(); break;
                case ObjType.Bush: go = Bush(seed, false); break;
                case ObjType.BushPicked: go = Bush(seed, true); break;
                case ObjType.Fence: go = Fence(); break;
                case ObjType.Campfire: go = Campfire(); break;
                case ObjType.Tent: go = Tent(); break;
                case ObjType.Workbench: go = Workbench(); break;
                case ObjType.Lantern: go = Lantern(); break;
                case ObjType.Crate: go = Crate(); break;
                default: return null;
            }
            if (go != null) go.name = type.ToString();
            if (overrideMat != null) ApplyOverride(go, overrideMat, tint ?? new Color(1f, 1f, 1f, 0.55f));
            return go;
        }

        public static void ApplyOverride(GameObject root, Material mat, Color tint)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = mat;
                MatLib.Set(r, tint);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        static GameObject MakeRoot(string name)
        {
            return new GameObject(name);
        }

        static void Part(GameObject root, string name, MeshKit.Builder b, Material mat)
        {
            if (b.IsEmpty) return;
            MeshKit.MeshObject(name, root.transform, b.Build(name), Vector3.zero, mat);
        }

        // ------------------------------------------------------------------ agaclar (meşe + cam)
        static GameObject Tree(int seed)
        {
            var wood = new MeshKit.Builder();
            var leaf = new MeshKit.Builder();
            int s = Mathf.Abs(seed);
            bool pine = ((s * 7 + 3) % 5) < 2;
            if (pine)
            {
                Color[] pineCols = { H("2f6a48"), H("357450"), H("2b6044") };
                Color pc = pineCols[s % pineCols.Length];
                wood.Box(new Vector3(0f, 0.7f, 0f), new Vector3(0.28f, 1.4f, 0.28f), H("5e4029"));
                wood.Box(new Vector3(0f, 0.1f, 0f), new Vector3(0.42f, 0.2f, 0.42f), H("4c3320"));
                leaf.Box(new Vector3(0f, 1.42f, 0f), new Vector3(1.52f, 0.62f, 1.52f), Cfg.Mul(pc, 0.84f), 6f);
                leaf.Box(new Vector3(0.03f, 1.95f, -0.02f), new Vector3(1.2f, 0.56f, 1.2f), pc, -8f);
                leaf.Box(new Vector3(-0.02f, 2.44f, 0.02f), new Vector3(0.9f, 0.5f, 0.9f), Cfg.Mul(pc, 1.16f), 5f);
                leaf.Box(new Vector3(0f, 2.9f, 0f), new Vector3(0.58f, 0.46f, 0.58f), Cfg.Mul(pc, 1.32f), -6f);
                leaf.Box(new Vector3(0f, 3.26f, 0f), new Vector3(0.3f, 0.36f, 0.3f), Cfg.Mul(pc, 1.48f), 10f);
            }
            else
            {
                Color[] greens = { H("35733c"), H("3d7c40"), H("2f6b3a"), H("44843f") };
                Color g = greens[s % greens.Length];
                float yaw = (Cfg.Hash01(seed, 3, 5) - 0.5f) * 24f;
                wood.Box(new Vector3(0f, 0.6f, 0f), new Vector3(0.3f, 1.2f, 0.3f), H("6b4a2f"));
                wood.Box(new Vector3(0f, 0.1f, 0f), new Vector3(0.46f, 0.2f, 0.46f), H("573a25"));
                leaf.Box(new Vector3(0f, 1.62f, 0f), new Vector3(1.5f, 0.74f, 1.5f), Cfg.Mul(g, 0.86f), yaw);
                leaf.Box(new Vector3(0.1f, 2.12f, -0.06f), new Vector3(1.22f, 0.62f, 1.22f), g, yaw + 8f);
                leaf.Box(new Vector3(-0.58f, 1.78f, 0.22f), new Vector3(0.72f, 0.56f, 0.72f), Cfg.Mul(g, 0.8f), yaw - 12f);
                leaf.Box(new Vector3(0.52f, 1.86f, -0.44f), new Vector3(0.64f, 0.5f, 0.64f), Cfg.Mul(g, 0.92f), yaw + 14f);
                leaf.Box(new Vector3(-0.05f, 2.56f, 0.02f), new Vector3(0.84f, 0.52f, 0.84f), Cfg.Mul(g, 1.22f), yaw - 6f);
                leaf.Box(new Vector3(0.04f, 2.9f, -0.04f), new Vector3(0.46f, 0.3f, 0.46f), H("6fae52"), yaw + 18f);
            }
            var go = MakeRoot("Tree");
            Part(go, "Wood", wood, MatLib.OpaqueWood);
            Part(go, "Leaves", leaf, MatLib.OpaqueFoliage);
            return go;
        }

        static GameObject Stump()
        {
            var b = new MeshKit.Builder();
            b.Box(new Vector3(0f, 0.1f, 0f), new Vector3(0.38f, 0.2f, 0.38f), H("6b4a2f"));
            b.Box(new Vector3(0f, 0.21f, 0f), new Vector3(0.28f, 0.04f, 0.28f), H("c9a36b"));
            b.Box(new Vector3(0.2f, 0.07f, 0.14f), new Vector3(0.16f, 0.14f, 0.14f), H("573a25"), 25f);
            var go = MakeRoot("Stump");
            Part(go, "Wood", b, MatLib.OpaqueWood);
            return go;
        }

        // ------------------------------------------------------------------ kayalar (3 varyasyon, yosunlu)
        static GameObject Rock(int seed)
        {
            var b = new MeshKit.Builder();
            var mossB = new MeshKit.Builder();
            float y = 18f + (Mathf.Abs(seed) % 3) * 14f;
            Color ga = H("8a8f98"), gb = H("a6acb5"), gc = H("6f757e"), moss = H("4f8a45");
            int v = Mathf.Abs(seed) % 3;
            if (v == 0)
            {
                b.Box(new Vector3(0f, 0.32f, 0f), new Vector3(0.78f, 0.64f, 0.7f), ga, y);
                b.Box(new Vector3(0.2f, 0.66f, -0.08f), new Vector3(0.4f, 0.34f, 0.38f), gb, -y);
                b.Box(new Vector3(-0.28f, 0.14f, 0.24f), new Vector3(0.32f, 0.28f, 0.32f), gc, y + 10f);
                mossB.Box(new Vector3(-0.1f, 0.66f, 0.06f), new Vector3(0.48f, 0.06f, 0.42f), moss, y);
            }
            else if (v == 1)
            {
                b.Box(new Vector3(-0.15f, 0.36f, 0.05f), new Vector3(0.66f, 0.72f, 0.62f), gb, y + 8f);
                b.Box(new Vector3(0.26f, 0.24f, -0.18f), new Vector3(0.5f, 0.48f, 0.46f), ga, -y);
                b.Box(new Vector3(-0.3f, 0.14f, 0.22f), new Vector3(0.3f, 0.28f, 0.3f), gc, y + 20f);
                mossB.Box(new Vector3(-0.14f, 0.73f, 0.05f), new Vector3(0.4f, 0.06f, 0.38f), moss, y);
            }
            else
            {
                b.Box(new Vector3(0f, 0.3f, 0f), new Vector3(0.74f, 0.6f, 0.7f), ga, y);
                b.Box(new Vector3(-0.2f, 0.56f, -0.1f), new Vector3(0.42f, 0.3f, 0.4f), gb, -y);
                b.Box(new Vector3(0.28f, 0.18f, 0.2f), new Vector3(0.34f, 0.34f, 0.32f), gc, y + 15f);
            }
            var go = MakeRoot("Rock");
            Part(go, "Stone", b, MatLib.OpaqueStone);
            Part(go, "Moss", mossB, MatLib.OpaqueFoliage);
            return go;
        }

        static GameObject RockSmall()
        {
            var b = new MeshKit.Builder();
            b.Box(new Vector3(0f, 0.08f, 0f), new Vector3(0.28f, 0.16f, 0.24f), H("7d838c"), 25f);
            b.Box(new Vector3(0.16f, 0.05f, 0.1f), new Vector3(0.14f, 0.1f, 0.12f), H("939aa3"), -10f);
            var go = MakeRoot("Pebble");
            Part(go, "Stone", b, MatLib.OpaqueStone);
            return go;
        }

        // ------------------------------------------------------------------ calilar
        static GameObject Bush(int seed, bool picked)
        {
            var b = new MeshKit.Builder();
            float yaw = 10f + (Mathf.Abs(seed) % 5) * 6f;
            if (!picked)
            {
                b.Box(new Vector3(0f, 0.26f, 0f), new Vector3(0.76f, 0.5f, 0.7f), H("4f8038"), yaw);
                b.Box(new Vector3(0.2f, 0.52f, 0.06f), new Vector3(0.46f, 0.32f, 0.44f), H("629646"), -yaw);
                b.Box(new Vector3(-0.22f, 0.44f, -0.08f), new Vector3(0.4f, 0.28f, 0.38f), H("568a40"), yaw * 0.5f);
                b.Box(new Vector3(-0.04f, 0.66f, 0.02f), new Vector3(0.3f, 0.16f, 0.3f), H("74a852"), 24f);
                b.Box(new Vector3(0.14f, 0.36f, 0.32f), new Vector3(0.1f, 0.1f, 0.1f), H("e85a6a"));
                b.Box(new Vector3(-0.24f, 0.3f, 0.26f), new Vector3(0.1f, 0.1f, 0.1f), H("f2c14a"));
                b.Box(new Vector3(-0.3f, 0.58f, -0.2f), new Vector3(0.09f, 0.09f, 0.09f), H("e85a6a"));
            }
            else
            {
                b.Box(new Vector3(0f, 0.16f, 0f), new Vector3(0.56f, 0.32f, 0.52f), H("3f6630"), yaw);
                b.Box(new Vector3(0.12f, 0.3f, 0.04f), new Vector3(0.3f, 0.18f, 0.28f), H("37602c"), -yaw);
                b.Box(new Vector3(-0.16f, 0.12f, 0.14f), new Vector3(0.22f, 0.16f, 0.2f), H("446c34"), 12f);
            }
            var go = MakeRoot(picked ? "BushPicked" : "Bush");
            Part(go, "Leaves", b, MatLib.OpaqueFoliage);
            return go;
        }

        static GameObject Fence()
        {
            var b = new MeshKit.Builder();
            Color w = H("96673c"), wl = H("b8834f"), wd = H("7a5330");
            b.Box(new Vector3(-0.38f, 0.36f, 0f), new Vector3(0.14f, 0.72f, 0.14f), w);
            b.Box(new Vector3(0.38f, 0.36f, 0f), new Vector3(0.14f, 0.72f, 0.14f), w);
            b.Box(new Vector3(-0.38f, 0.73f, 0f), new Vector3(0.17f, 0.06f, 0.17f), wd);
            b.Box(new Vector3(0.38f, 0.73f, 0f), new Vector3(0.17f, 0.06f, 0.17f), wd);
            b.Box(new Vector3(0f, 0.52f, 0f), new Vector3(0.96f, 0.12f, 0.07f), wl);
            b.Box(new Vector3(0f, 0.28f, 0f), new Vector3(0.96f, 0.12f, 0.07f), wl);
            var go = MakeRoot("Fence");
            Part(go, "Wood", b, MatLib.OpaqueWood);
            return go;
        }

        static GameObject Campfire()
        {
            var stone = new MeshKit.Builder();
            var wood = new MeshKit.Builder();
            var fire = new MeshKit.Builder();
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f;
                stone.Box(new Vector3(Mathf.Cos(a) * 0.4f, 0.07f, Mathf.Sin(a) * 0.4f), new Vector3(0.22f, 0.14f, 0.2f),
                    (i % 2 == 0) ? H("8a8f98") : H("6f757e"), i * 37f);
            }
            wood.Box(new Vector3(0f, 0.13f, 0f), new Vector3(0.62f, 0.11f, 0.12f), H("5c3f2a"), 20f);
            wood.Box(new Vector3(0f, 0.13f, 0f), new Vector3(0.62f, 0.11f, 0.12f), H("4e3524"), -35f);
            wood.Box(new Vector3(0f, 0.15f, 0f), new Vector3(0.5f, 0.12f, 0.11f), H("6b4a2f"), 80f);
            fire.Box(new Vector3(0f, 0.13f, 0f), new Vector3(0.3f, 0.17f, 0.3f), H("ff9a3c"), 45f);
            // atesin yaninda odun yigini (dekor)
            wood.Box(new Vector3(-0.74f, 0.09f, 0.1f), new Vector3(0.42f, 0.12f, 0.13f), H("7a5330"), 12f);
            wood.Box(new Vector3(-0.74f, 0.2f, 0.08f), new Vector3(0.4f, 0.11f, 0.12f), H("8f6238"), -8f);
            var go = MakeRoot("Campfire");
            Part(go, "Stone", stone, MatLib.OpaqueStone);
            Part(go, "Wood", wood, MatLib.OpaqueWood);
            Part(go, "Fire", fire, MatLib.OpaqueCloth);
            return go;
        }

        static GameObject Tent()
        {
            // Sirti X ekseni boyunca uzanan A-kadro cadir
            var b = new MeshKit.Builder();
            var wood = new MeshKit.Builder();
            Color cream = H("ecdcb4"), creamD = H("d6c38f"), accent = H("c96a4b"), dark = H("33261f"), pole = H("7a5636"), inner = H("b9a678");
            const float tilt = 50f;
            Quaternion qL = Quaternion.Euler(-tilt, 0f, 0f);
            Quaternion qR = Quaternion.Euler(tilt, 0f, 0f);
            b.Box(new Vector3(0f, 0.58f, -0.4f), new Vector3(2.0f, 0.12f, 1.24f), creamD, qL);
            b.Box(new Vector3(0f, 0.58f, 0.4f), new Vector3(2.0f, 0.12f, 1.24f), cream, qR);
            b.Box(new Vector3(0f, 1.08f, 0f), new Vector3(2.16f, 0.12f, 0.16f), accent);
            wood.Box(new Vector3(1.02f, 0.58f, 0f), new Vector3(0.12f, 1.16f, 0.12f), pole);
            wood.Box(new Vector3(-1.02f, 0.58f, 0f), new Vector3(0.12f, 1.16f, 0.12f), pole);
            for (int i = 0; i < 5; i++)
            {
                float y = 0.11f + i * 0.21f;
                float w = 1.5f - i * 0.275f;
                b.Box(new Vector3(0.93f, y, 0f), new Vector3(0.08f, 0.21f, w), inner);
                b.Box(new Vector3(-0.93f, y, 0f), new Vector3(0.08f, 0.21f, w), inner);
            }
            b.Box(new Vector3(-0.2f, 0.48f, 0.53f), new Vector3(0.5f, 0.06f, 0.68f), dark, qR);
            b.Box(new Vector3(-0.2f, 0.78f, 0.29f), new Vector3(0.62f, 0.06f, 0.1f), accent, qR);
            b.Box(new Vector3(0.09f, 0.48f, 0.53f), new Vector3(0.08f, 0.06f, 0.7f), accent, qR);
            b.Box(new Vector3(-0.49f, 0.48f, 0.53f), new Vector3(0.08f, 0.06f, 0.7f), accent, qR);
            // yan tarafta kucuk bir heybe/çuval
            b.Box(new Vector3(0.55f, 0.13f, 0.98f), new Vector3(0.3f, 0.26f, 0.24f), H("b8925a"), 14f);
            b.Box(new Vector3(0.55f, 0.28f, 0.98f), new Vector3(0.14f, 0.06f, 0.12f), H("8a6a45"), 14f);
            var go = MakeRoot("Tent");
            Part(go, "Cloth", b, MatLib.OpaqueCloth);
            Part(go, "Poles", wood, MatLib.OpaqueWood);
            return go;
        }

        static GameObject Workbench()
        {
            var wood = new MeshKit.Builder();
            var red = new MeshKit.Builder();
            var metal = new MeshKit.Builder();
            Color w = H("8a5c38"), wl = H("b07a48"), wd = H("6e472b"), mt = H("aeb6bf"), rd = H("c25a44");
            wood.Box(new Vector3(-0.5f, 0.33f, -0.26f), new Vector3(0.12f, 0.66f, 0.12f), wd);
            wood.Box(new Vector3(0.5f, 0.33f, -0.26f), new Vector3(0.12f, 0.66f, 0.12f), wd);
            wood.Box(new Vector3(-0.5f, 0.33f, 0.26f), new Vector3(0.12f, 0.66f, 0.12f), wd);
            wood.Box(new Vector3(0.5f, 0.33f, 0.26f), new Vector3(0.12f, 0.66f, 0.12f), wd);
            wood.Box(new Vector3(0f, 0.7f, 0f), new Vector3(1.2f, 0.12f, 0.7f), wl);
            wood.Box(new Vector3(0f, 0.9f, -0.29f), new Vector3(1.1f, 0.26f, 0.06f), w);
            red.Box(new Vector3(0.3f, 0.84f, 0.02f), new Vector3(0.36f, 0.16f, 0.26f), rd);
            metal.Box(new Vector3(0.3f, 0.93f, 0.02f), new Vector3(0.2f, 0.04f, 0.06f), mt);
            metal.Box(new Vector3(-0.28f, 0.8f, 0.08f), new Vector3(0.26f, 0.1f, 0.2f), mt, 14f);
            wood.Box(new Vector3(-0.1f, 0.79f, -0.12f), new Vector3(0.44f, 0.06f, 0.08f), w, -18f);
            var go = MakeRoot("Workbench");
            Part(go, "Wood", wood, MatLib.OpaqueWood);
            Part(go, "Tool", red, MatLib.OpaqueCloth);
            Part(go, "Metal", metal, MatLib.OpaqueStone);
            return go;
        }

        static GameObject Lantern()
        {
            var wood = new MeshKit.Builder();
            var metal = new MeshKit.Builder();
            var glass = new MeshKit.Builder();
            Color w = H("6e472b"), wd = H("553620"), mt = H("9aa1aa"), md = H("5d646e"), gl = H("6a5a38");
            wood.Box(new Vector3(0f, 0.42f, 0f), new Vector3(0.13f, 0.84f, 0.13f), w);
            wood.Box(new Vector3(0f, 0.05f, 0f), new Vector3(0.26f, 0.1f, 0.26f), wd);
            metal.Box(new Vector3(0f, 0.86f, 0f), new Vector3(0.34f, 0.07f, 0.34f), md);
            glass.Box(new Vector3(0f, 0.97f, 0f), new Vector3(0.2f, 0.16f, 0.2f), gl);
            metal.Box(new Vector3(0f, 1.08f, 0f), new Vector3(0.3f, 0.07f, 0.3f), md);
            metal.Box(new Vector3(0f, 1.15f, 0f), new Vector3(0.12f, 0.08f, 0.12f), mt);
            metal.Box(new Vector3(0.14f, 0.83f, 0.14f), new Vector3(0.07f, 0.07f, 0.07f), mt);
            var go = MakeRoot("Lantern");
            Part(go, "Wood", wood, MatLib.OpaqueWood);
            Part(go, "Metal", metal, MatLib.OpaqueStone);
            Part(go, "Glass", glass, MatLib.OpaqueCloth);
            return go;
        }

        static GameObject Crate()
        {
            var wood = new MeshKit.Builder();
            var cloth = new MeshKit.Builder();
            var leaf = new MeshKit.Builder();
            Color w = H("a3763f"), wl = H("c2924f"), wd = H("7c5830");
            wood.Box(new Vector3(0f, 0.27f, 0f), new Vector3(0.66f, 0.54f, 0.62f), w);
            wood.Box(new Vector3(0f, 0.2f, 0f), new Vector3(0.7f, 0.08f, 0.66f), wd);
            wood.Box(new Vector3(0f, 0.55f, 0f), new Vector3(0.7f, 0.08f, 0.66f), wl);
            // sandigin uzerinde kabak ve çuval
            cloth.Box(new Vector3(0.17f, 0.76f, 0.08f), new Vector3(0.3f, 0.3f, 0.3f), H("e8792e"), 12f);
            leaf.Box(new Vector3(0.17f, 0.93f, 0.08f), new Vector3(0.07f, 0.1f, 0.07f), H("5a7a3a"), 12f);
            cloth.Box(new Vector3(-0.17f, 0.7f, -0.04f), new Vector3(0.28f, 0.24f, 0.26f), H("d9c690"), -10f);
            cloth.Box(new Vector3(-0.17f, 0.83f, -0.04f), new Vector3(0.12f, 0.06f, 0.1f), H("8a6a45"), -10f);
            var go = MakeRoot("Crate");
            Part(go, "Wood", wood, MatLib.OpaqueWood);
            Part(go, "Cloth", cloth, MatLib.OpaqueCloth);
            Part(go, "Stem", leaf, MatLib.OpaqueFoliage);
            return go;
        }

        // ------------------------------------------------------------------ ekinler (4 asama)
        public static GameObject CreateCrop(int stage)
        {
            var b = new MeshKit.Builder();
            var fruit = new MeshKit.Builder();
            Color stem = H("4f9a3f"), leaf = H("62b04a"), leafD = H("3f8a3f"), pump = H("e8792e"), pumpL = H("f59a45"), pumpD = H("c9641f"), sap = H("5a7a3a");
            switch (stage)
            {
                case 1:
                    b.Box(new Vector3(0f, 0.08f, 0f), new Vector3(0.07f, 0.16f, 0.07f), stem);
                    b.Box(new Vector3(0.06f, 0.13f, 0.02f), new Vector3(0.14f, 0.05f, 0.08f), leaf, 15f);
                    b.Box(new Vector3(-0.05f, 0.11f, -0.03f), new Vector3(0.1f, 0.05f, 0.12f), leafD, 30f);
                    break;
                case 2:
                    b.Box(new Vector3(0f, 0.2f, 0f), new Vector3(0.09f, 0.4f, 0.09f), stem);
                    b.Box(new Vector3(0.14f, 0.25f, 0f), new Vector3(0.22f, 0.06f, 0.1f), leaf, -8f);
                    b.Box(new Vector3(-0.14f, 0.2f, 0.02f), new Vector3(0.2f, 0.06f, 0.1f), leafD, 10f);
                    b.Box(new Vector3(0f, 0.3f, 0.13f), new Vector3(0.1f, 0.06f, 0.2f), leaf, 20f);
                    b.Box(new Vector3(0f, 0.44f, 0f), new Vector3(0.12f, 0.1f, 0.12f), H("b9c95a"), 25f);
                    break;
                case 3:
                    b.Box(new Vector3(0f, 0.3f, 0f), new Vector3(0.11f, 0.6f, 0.11f), stem);
                    b.Box(new Vector3(0.18f, 0.3f, 0f), new Vector3(0.26f, 0.07f, 0.12f), leaf, -12f);
                    b.Box(new Vector3(-0.18f, 0.24f, 0.02f), new Vector3(0.24f, 0.07f, 0.12f), leafD, 14f);
                    b.Box(new Vector3(0f, 0.36f, 0.16f), new Vector3(0.12f, 0.07f, 0.24f), leaf, 25f);
                    fruit.Box(new Vector3(0f, 0.07f, 0.02f), new Vector3(0.24f, 0.14f, 0.24f), H("d9772f"), 8f);
                    b.Box(new Vector3(0f, 0.58f, 0f), new Vector3(0.2f, 0.08f, 0.2f), leafD, 20f);
                    break;
                case 4:
                    b.Box(new Vector3(0f, 0.36f, -0.04f), new Vector3(0.12f, 0.7f, 0.12f), stem);
                    fruit.Box(new Vector3(0f, 0.2f, 0f), new Vector3(0.42f, 0.36f, 0.42f), pump, 8f);
                    fruit.Box(new Vector3(-0.11f, 0.2f, 0.21f), new Vector3(0.06f, 0.3f, 0.04f), pumpD, 0f);
                    fruit.Box(new Vector3(0.11f, 0.2f, 0.21f), new Vector3(0.06f, 0.3f, 0.04f), pumpD, 0f);
                    fruit.Box(new Vector3(0.22f, 0.14f, 0.16f), new Vector3(0.2f, 0.26f, 0.2f), pumpL, 20f);
                    b.Box(new Vector3(-0.02f, 0.42f, 0f), new Vector3(0.16f, 0.1f, 0.16f), sap, 10f);
                    b.Box(new Vector3(0.18f, 0.44f, 0f), new Vector3(0.3f, 0.07f, 0.14f), leaf, 15f);
                    b.Box(new Vector3(-0.18f, 0.46f, 0.06f), new Vector3(0.26f, 0.07f, 0.14f), leafD, -25f);
                    b.Box(new Vector3(0.02f, 0.54f, -0.02f), new Vector3(0.32f, 0.09f, 0.3f), leaf, 35f);
                    break;
            }
            string nm = "Crop" + stage;
            var go = MakeRoot(nm);
            Part(go, "Leaves", b, MatLib.OpaqueFoliage);
            Part(go, "Fruit", fruit, MatLib.OpaqueCloth);
            return go;
        }
    }
}
