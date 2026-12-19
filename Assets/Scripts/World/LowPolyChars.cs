using UnityEngine;

namespace Filiz
{
    /// <summary>Articulated 3D low-poly pixel characters (farmer rig + held tools + Rot spore creeps).</summary>
    public static class LowPolyChars
    {
        static Color H(string s) { return Cfg.Hex(s); }

        public sealed class FarmerRig
        {
            public Transform root, body, head, scarf, legL, legR, armL, armR, toolPivot;
            public GameObject[] tools = new GameObject[5];
            public Renderer[] hurtRenders;
            int lastTool = -1;

            public void SetTool(int idx)
            {
                if (idx == lastTool) return;
                lastTool = idx;
                for (int i = 0; i < tools.Length; i++) if (tools[i] != null) tools[i].SetActive(i == idx);
            }

            public void Animate(bool moving, float walkPhase, float swing, float hurt, bool dashing, float dt)
            {
                if (root == null) return;
                float stride = moving ? Mathf.Sin(walkPhase * 1.15f) : 0f;
                float bob = moving ? Mathf.Abs(Mathf.Cos(walkPhase * 1.15f)) * 0.045f : Mathf.Sin(Time.time * 2.4f) * 0.014f;
                float legAng = stride * (dashing ? 55f : 38f);
                legL.localRotation = Quaternion.Euler(legAng, 0f, 0f);
                legR.localRotation = Quaternion.Euler(-legAng, 0f, 0f);
                body.localPosition = new Vector3(0f, 0.34f + bob, 0f);
                body.localRotation = Quaternion.Euler(dashing ? 18f : (moving ? 5f : 0f), 0f, 0f);
                head.localRotation = Quaternion.Euler(moving ? -3f : 0f, Mathf.Sin(Time.time * 1.4f) * 3f, 0f);
                scarf.localRotation = Quaternion.Euler(moving || dashing ? 26f + Mathf.Sin(walkPhase * 2f) * 10f : 6f + Mathf.Sin(Time.time * 2.8f) * 4f, 0f, 0f);

                armL.localRotation = Quaternion.Euler(-legAng * 0.75f, 0f, -8f);
                if (swing > 0f)
                {
                    float sRot = Mathf.Sin((1f - swing) * Mathf.PI) * 95f;
                    armR.localRotation = Quaternion.Euler(-35f + sRot, 0f, 16f);
                }
                else
                {
                    armR.localRotation = Quaternion.Euler(legAng * 0.65f - 10f, 0f, 8f);
                }

                float hf = Mathf.Clamp01(hurt);
                Color em = hf > 0.01f ? new Color(hf * 0.65f, hf * 0.18f, hf * 0.15f, 0f) : Color.black;
                if (hurtRenders != null)
                    for (int i = 0; i < hurtRenders.Length; i++)
                        if (hurtRenders[i] != null) MatLib.Set(hurtRenders[i], Color.white, em);
            }
        }

        public static FarmerRig BuildFarmer(Transform parent)
        {
            var rig = new FarmerRig();
            rig.root = new GameObject("FarmerRig").transform;
            rig.root.SetParent(parent, false);

            // soft ground contact shadow under boots
            Texture2D shTex = PixelSprites.Sheet("shadow");
            if (shTex != null)
            {
                GameObject sh = PixelSprites.CreateFlatCard("Shadow", rig.root, shTex, 0, 0, 1, 1, 0.88f, 0.62f, false, 0f);
                sh.transform.localPosition = new Vector3(0f, 0.016f, 0f);
                MatLib.Set(sh.GetComponent<Renderer>(), new Color(1f, 1f, 1f, 0.42f));
            }

            // Legs pivoted at y=0.34, soles at y=0
            rig.legL = MakeLeg("LegL", rig.root, new Vector3(-0.12f, 0.34f, 0f));
            rig.legR = MakeLeg("LegR", rig.root, new Vector3(0.12f, 0.34f, 0f));

            // Body / torso
            rig.body = new GameObject("Body").transform;
            rig.body.SetParent(rig.root, false);
            rig.body.localPosition = new Vector3(0f, 0.34f, 0f);
            var tb = new MeshKit.Builder();
            LowPolyMesh.BevelBox(tb, new Vector3(0f, 0.18f, 0f), new Vector3(0.42f, 0.34f, 0.30f), 0.025f, H("2f5da8")); // overalls
            LowPolyMesh.BevelBox(tb, new Vector3(0f, 0.36f, 0f), new Vector3(0.44f, 0.18f, 0.31f), 0.025f, H("d64236")); // red shirt
            LowPolyMesh.BevelBox(tb, new Vector3(-0.13f, 0.33f, 0.14f), new Vector3(0.08f, 0.18f, 0.04f), 0.005f, H("264f91")); // straps
            LowPolyMesh.BevelBox(tb, new Vector3(0.13f, 0.33f, 0.14f), new Vector3(0.08f, 0.18f, 0.04f), 0.005f, H("264f91"));
            LowPolyMesh.BevelBox(tb, new Vector3(0f, 0.25f, -0.17f), new Vector3(0.32f, 0.28f, 0.12f), 0.02f, H("9c6c40")); // backpack
            MeshKit.MeshObject("Torso", rig.body, tb.Build("FarmerTorso"), Vector3.zero, MatLib.OpaqueCloth);

            // Flowing scarf behind neck
            rig.scarf = new GameObject("Scarf").transform;
            rig.scarf.SetParent(rig.body, false);
            rig.scarf.localPosition = new Vector3(0f, 0.44f, -0.10f);
            var sb = new MeshKit.Builder();
            LowPolyMesh.BevelBox(sb, new Vector3(0f, 0.01f, 0.08f), new Vector3(0.36f, 0.09f, 0.32f), 0.015f, H("f3ebd4"));
            LowPolyMesh.BevelBox(sb, new Vector3(0.05f, -0.09f, -0.14f), new Vector3(0.14f, 0.07f, 0.30f), 0.01f, H("e5d9bc"), Quaternion.Euler(22f, -12f, 0f));
            MeshKit.MeshObject("ScarfMesh", rig.scarf, sb.Build("FarmerScarf"), Vector3.zero, MatLib.OpaqueCloth);

            // Head + crisp 32x32 pixel face + hair locks + wide woven straw hat
            rig.head = new GameObject("Head").transform;
            rig.head.SetParent(rig.body, false);
            rig.head.localPosition = new Vector3(0f, 0.47f, 0f);
            var hb = new MeshKit.Builder();
            LowPolyMesh.BevelBox(hb, new Vector3(0f, 0.21f, 0f), new Vector3(0.43f, 0.40f, 0.40f), 0.03f, H("f4c49b"));
            LowPolyMesh.BevelBox(hb, new Vector3(0f, 0.25f, -0.04f), new Vector3(0.45f, 0.34f, 0.34f), 0.025f, H("693b24")); // hair back & side locks
            MeshKit.MeshObject("HeadBase", rig.head, hb.Build("FarmerHead"), Vector3.zero, MatLib.OpaqueCloth);

            var fb = new MeshKit.Builder();
            fb.QuadUV(
                new Vector3(-0.20f, 0.02f, 0.205f), new Vector3(-0.20f, 0.39f, 0.205f),
                new Vector3(0.20f, 0.39f, 0.205f), new Vector3(0.20f, 0.02f, 0.205f),
                Vector3.forward, Color.white,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
            MeshKit.MeshObject("Face", rig.head, fb.Build("FarmerFace"), Vector3.zero, MatLib.OpaqueFace);

            var hat = new MeshKit.Builder();
            LowPolyMesh.TaperedPrism(hat, new Vector3(0f, 0.36f, 0f), 0.49f, 0.38f, 0.055f, 12, H("d9a646"), H("f3ca6b"), true, true); // brim
            LowPolyMesh.TaperedPrism(hat, new Vector3(0f, 0.40f, 0f), 0.26f, 0.23f, 0.075f, 10, H("c4352c"), H("d84236"), false, false); // ribbon
            LowPolyMesh.TaperedPrism(hat, new Vector3(0f, 0.46f, 0f), 0.25f, 0.16f, 0.19f, 10, H("e6b858"), H("f7d77a"), true, false); // crown
            MeshKit.MeshObject("StrawHat", rig.head, hat.Build("StrawHat"), Vector3.zero, MatLib.OpaqueStraw);

            // Arms & Held Tool
            rig.armL = MakeArm("ArmL", rig.body, new Vector3(-0.27f, 0.39f, 0f));
            rig.armR = MakeArm("ArmR", rig.body, new Vector3(0.27f, 0.39f, 0f));
            rig.toolPivot = new GameObject("ToolPivot").transform;
            rig.toolPivot.SetParent(rig.armR, false);
            rig.toolPivot.localPosition = new Vector3(0.02f, -0.26f, 0.12f);
            BuildTools(rig);
            rig.SetTool(0);

            var rList = rig.root.GetComponentsInChildren<Renderer>(true);
            var hList = new System.Collections.Generic.List<Renderer>(rList.Length);
            for (int i = 0; i < rList.Length; i++) if (rList[i].gameObject.name != "Shadow") hList.Add(rList[i]);
            rig.hurtRenders = hList.ToArray();
            return rig;
        }

        static Transform MakeLeg(string name, Transform parent, Vector3 lp)
        {
            var piv = new GameObject(name).transform;
            piv.SetParent(parent, false);
            piv.localPosition = lp;
            var b = new MeshKit.Builder();
            LowPolyMesh.BevelBox(b, new Vector3(0f, -0.10f, 0f), new Vector3(0.15f, 0.20f, 0.16f), 0.01f, H("2a5296"));
            LowPolyMesh.BevelBox(b, new Vector3(0f, -0.27f, 0.02f), new Vector3(0.16f, 0.14f, 0.22f), 0.015f, H("5c3923")); // boot sole at -0.34
            MeshKit.MeshObject("Mesh", piv, b.Build(name), Vector3.zero, MatLib.OpaqueCloth);
            return piv;
        }

        static Transform MakeArm(string name, Transform parent, Vector3 lp)
        {
            var piv = new GameObject(name).transform;
            piv.SetParent(parent, false);
            piv.localPosition = lp;
            var b = new MeshKit.Builder();
            LowPolyMesh.BevelBox(b, new Vector3(0f, -0.10f, 0f), new Vector3(0.13f, 0.20f, 0.13f), 0.015f, H("d64236"));
            LowPolyMesh.BevelBox(b, new Vector3(0f, -0.23f, 0f), new Vector3(0.11f, 0.10f, 0.11f), 0.015f, H("f2c29b"));
            MeshKit.MeshObject("Mesh", piv, b.Build(name), Vector3.zero, MatLib.OpaqueCloth);
            return piv;
        }

        static void BuildTools(FarmerRig rig)
        {
            // 0: Hoe
            rig.tools[0] = MakeHandleAndHead("Hoe", rig.toolPivot, 0.56f, new Vector3(0f, 0f, 0.10f), new Vector3(0.08f, 0.06f, 0.24f), H("aeb6bf"));
            // 1: Seed pouch
            var b1 = new MeshKit.Builder();
            LowPolyMesh.FacetedDome(b1, new Vector3(0f, 0f, 0.06f), 0.13f, 0.14f, 0.12f, 2, 6, H("b88b58"), H("e3c28a"));
            rig.tools[1] = MeshKit.MeshObject("SeedBag", rig.toolPivot, b1.Build("SeedBag"), Vector3.zero, MatLib.OpaqueCloth);
            // 2: Blue Watering Can
            var b2 = new MeshKit.Builder();
            LowPolyMesh.TaperedPrism(b2, new Vector3(0f, -0.04f, 0.04f), 0.12f, 0.10f, 0.20f, 7, H("4484c4"), H("6eb2ee"));
            LowPolyMesh.BevelBox(b2, new Vector3(0f, 0.07f, 0.20f), new Vector3(0.05f, 0.05f, 0.20f), 0.008f, H("6eb2ee"), Quaternion.Euler(-28f, 0f, 0f));
            rig.tools[2] = MeshKit.MeshObject("WaterCan", rig.toolPivot, b2.Build("WaterCan"), Vector3.zero, MatLib.OpaqueCloth);
            // 3: Basket / Gather
            var b3 = new MeshKit.Builder();
            LowPolyMesh.TaperedPrism(b3, new Vector3(0f, -0.04f, 0.05f), 0.11f, 0.15f, 0.16f, 7, H("8a5d36"), H("c28c54"));
            rig.tools[3] = MeshKit.MeshObject("Basket", rig.toolPivot, b3.Build("Basket"), Vector3.zero, MatLib.OpaqueWood);
            // 4: Axe / Sword blade
            rig.tools[4] = MakeHandleAndHead("Axe", rig.toolPivot, 0.62f, new Vector3(0f, 0.02f, 0.09f), new Vector3(0.07f, 0.18f, 0.20f), H("cfd8e3"));
        }

        static GameObject MakeHandleAndHead(string name, Transform parent, float len, Vector3 hOff, Vector3 hSize, Color headCol)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var wd = new MeshKit.Builder();
            LowPolyMesh.BevelBox(wd, new Vector3(0f, 0f, len * 0.42f), new Vector3(0.06f, 0.06f, len), 0.01f, H("7c5230"));
            MeshKit.MeshObject("Handle", go.transform, wd.Build(name + "H"), Vector3.zero, MatLib.OpaqueWood);
            var mt = new MeshKit.Builder();
            LowPolyMesh.BevelBox(mt, new Vector3(0f, 0f, len * 0.88f) + hOff, hSize, 0.012f, headCol);
            MeshKit.MeshObject("Head", go.transform, mt.Build(name + "M"), Vector3.zero, MatLib.OpaqueStone);
            return go;
        }

        public static Renderer[] BuildRot(Transform parent)
        {
            Texture2D shTex = PixelSprites.Sheet("shadow");
            if (shTex != null)
            {
                GameObject sh = PixelSprites.CreateFlatCard("Shadow", parent, shTex, 0, 0, 1, 1, 0.92f, 0.68f, false, 0f);
                sh.transform.localPosition = new Vector3(0f, 0.016f, 0f);
                MatLib.Set(sh.GetComponent<Renderer>(), new Color(1f, 1f, 1f, 0.42f));
            }
            var body = new MeshKit.Builder();
            LowPolyMesh.FacetedDome(body, new Vector3(0f, 0.28f, 0f), 0.42f, 0.36f, 0.40f, 3, 8, H("3a1f4a"), H("744294"), 0.09f, 77, -0.45f);
            LowPolyMesh.TaperedPrism(body, new Vector3(0.22f, 0.48f, -0.10f), 0.09f, 0.02f, 0.24f, 5, H("4a275c"), H("a868cf"), true, false, 0f, 0, 14f);
            LowPolyMesh.TaperedPrism(body, new Vector3(-0.20f, 0.45f, -0.12f), 0.08f, 0.02f, 0.20f, 5, H("4a275c"), H("a868cf"), true, false, 0f, 0, -18f);
            GameObject bGo = MeshKit.MeshObject("RotBody", parent, body.Build("RotBody"), Vector3.zero, MatLib.OpaqueCloth);

            var eyes = new MeshKit.Builder();
            LowPolyMesh.BevelBox(eyes, new Vector3(-0.14f, 0.34f, 0.35f), new Vector3(0.09f, 0.08f, 0.06f), 0.008f, H("b6ff52"));
            LowPolyMesh.BevelBox(eyes, new Vector3(0.14f, 0.34f, 0.35f), new Vector3(0.09f, 0.08f, 0.06f), 0.008f, H("b6ff52"));
            GameObject eGo = MeshKit.MeshObject("RotEyes", parent, eyes.Build("RotEyes"), Vector3.zero, MatLib.Unlit, Color.white, H("8ef538") * 1.15f, false);
            return new[] { bGo.GetComponent<Renderer>(), eGo.GetComponent<Renderer>() };
        }
    }
}
