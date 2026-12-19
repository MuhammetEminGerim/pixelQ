using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    public enum DropKind : byte { Crop, Wood, Stone, Fiber, Seed, Berry }

    /// <summary>Bouncing 3D physics loot drops with magnetic player pickup and spring wobble for hit props.</summary>
    public class PhysicsDrops : MonoBehaviour
    {
        public static PhysicsDrops I { get; private set; }

        class Drop
        {
            public GameObject go;
            public Vector3 vel;
            public float age, spin;
            public bool active;
        }

        class WobbleItem
        {
            public Transform tr;
            public Vector3 axis;
            public float t, dur, amp;
        }

        readonly List<Drop> pool = new List<Drop>(48);
        readonly List<WobbleItem> wobbles = new List<WobbleItem>(16);
        Mesh[] dropMeshes;
        Material[] dropMats;
        Transform root;
        GameBootstrap game;

        public void Init(GameBootstrap g)
        {
            I = this;
            game = g;
            root = new GameObject("Drops").transform;
            root.SetParent(transform, false);
            BuildMeshes();
        }

        void BuildMeshes()
        {
            dropMeshes = new Mesh[6];
            dropMats = new Material[6];

            var b0 = new MeshKit.Builder();
            LowPolyMesh.FacetedDome(b0, Vector3.zero, 0.16f, 0.13f, 0.16f, 2, 6, Cfg.Hex("cc5c1b"), Cfg.Hex("ff9428"));
            dropMeshes[0] = b0.Build("DropCrop"); dropMats[0] = MatLib.OpaqueCloth;

            var b1 = new MeshKit.Builder();
            LowPolyMesh.TaperedPrism(b1, new Vector3(0f, -0.07f, 0f), 0.08f, 0.07f, 0.22f, 6, Cfg.Hex("5b3b24"), Cfg.Hex("9c6a42"));
            dropMeshes[1] = b1.Build("DropWood"); dropMats[1] = MatLib.OpaqueWood;

            var b2 = new MeshKit.Builder();
            LowPolyMesh.FacetedDome(b2, Vector3.zero, 0.13f, 0.10f, 0.12f, 2, 5, Cfg.Hex("5f656e"), Cfg.Hex("9ca4ad"));
            dropMeshes[2] = b2.Build("DropStone"); dropMats[2] = MatLib.OpaqueStone;

            var b3 = new MeshKit.Builder();
            LowPolyMesh.FacetedDome(b3, Vector3.zero, 0.13f, 0.11f, 0.13f, 2, 5, Cfg.Hex("387d38"), Cfg.Hex("66b44c"));
            dropMeshes[3] = b3.Build("DropFiber"); dropMats[3] = MatLib.OpaqueFoliage;

            var b4 = new MeshKit.Builder();
            LowPolyMesh.TaperedPrism(b4, new Vector3(0f, -0.08f, 0f), 0.09f, 0.03f, 0.18f, 5, Cfg.Hex("b88b58"), Cfg.Hex("f2d272"));
            dropMeshes[4] = b4.Build("DropSeed"); dropMats[4] = MatLib.OpaqueCloth;

            var b5 = new MeshKit.Builder();
            LowPolyMesh.FacetedDome(b5, Vector3.zero, 0.11f, 0.11f, 0.11f, 2, 5, Cfg.Hex("a82028"), Cfg.Hex("e8454e"));
            dropMeshes[5] = b5.Build("DropBerry"); dropMats[5] = MatLib.OpaqueCloth;
        }

        Drop Acquire(int kindIdx)
        {
            for (int i = 0; i < pool.Count; i++)
            {
                if (!pool[i].active)
                {
                    pool[i].active = true;
                    pool[i].go.SetActive(true);
                    pool[i].go.GetComponent<MeshFilter>().sharedMesh = dropMeshes[kindIdx];
                    pool[i].go.GetComponent<MeshRenderer>().sharedMaterial = dropMats[kindIdx];
                    return pool[i];
                }
            }
            var d = new Drop { active = true };
            d.go = MeshKit.MeshObject("Drop", root, dropMeshes[kindIdx], Vector3.zero, dropMats[kindIdx]);
            pool.Add(d);
            return d;
        }

        public static void Spawn(Vector3 worldPos, DropKind kind, int visualCount, string label = null, Color? labelCol = null)
        {
            if (I == null) return;
            I.SpawnInternal(worldPos, kind, visualCount, label, labelCol);
        }

        void SpawnInternal(Vector3 worldPos, DropKind kind, int visualCount, string label, Color? labelCol)
        {
            int idx = Mathf.Clamp((int)kind, 0, dropMeshes.Length - 1);
            int n = Mathf.Clamp(visualCount, 1, 5);
            for (int k = 0; k < n; k++)
            {
                Drop d = Acquire(idx);
                float a = Random.value * Mathf.PI * 2f;
                float spd = Random.Range(1.4f, 2.8f);
                d.go.transform.position = worldPos + new Vector3(0f, 0.35f, 0f);
                d.go.transform.localScale = Vector3.one;
                d.vel = new Vector3(Mathf.Cos(a) * spd, Random.Range(4.2f, 5.8f), Mathf.Sin(a) * spd);
                d.age = 0f;
                d.spin = Random.Range(160f, 340f);
            }
            if (!string.IsNullOrEmpty(label) && game != null && game.Combat != null && game.Combat.Numbers != null)
                game.Combat.Numbers.Spawn(worldPos, label, labelCol ?? Color.white);
        }

        public static void Wobble(Transform target, Vector3 hitFrom, float strength = 1f)
        {
            if (I == null || target == null) return;
            Vector3 d = target.position - hitFrom;
            d.y = 0f;
            Vector3 axis = d.sqrMagnitude > 0.001f ? Vector3.Cross(Vector3.up, d.normalized) : Vector3.right;
            for (int i = 0; i < I.wobbles.Count; i++)
            {
                if (I.wobbles[i].tr == target)
                {
                    I.wobbles[i].t = 0f;
                    I.wobbles[i].axis = axis;
                    I.wobbles[i].amp = Mathf.Max(I.wobbles[i].amp, 12f * strength);
                    return;
                }
            }
            I.wobbles.Add(new WobbleItem { tr = target, axis = axis, t = 0f, dur = 0.44f, amp = 12f * strength });
        }

        void Update()
        {
            if (game == null || game.State != GameState.Playing) return;
            float dt = Time.deltaTime;
            Vector3 pp = game.Player != null ? game.Player.Pos + new Vector3(0f, 0.55f, 0f) : Vector3.zero;
            for (int i = 0; i < pool.Count; i++)
            {
                Drop d = pool[i];
                if (!d.active) continue;
                d.age += dt;
                Vector3 p = d.go.transform.position;
                d.go.transform.Rotate(0f, d.spin * dt, 0f, Space.World);
                if (d.age < 0.45f)
                {
                    d.vel.y -= 19f * dt;
                    p += d.vel * dt;
                    float gy = (game.Grid != null ? game.Grid.HeightAt(p.x, p.z) : 0f) + 0.10f;
                    if (p.y < gy)
                    {
                        p.y = gy;
                        d.vel.y = Mathf.Abs(d.vel.y) * 0.42f;
                        d.vel.x *= 0.68f;
                        d.vel.z *= 0.68f;
                    }
                    d.go.transform.position = p;
                }
                else
                {
                    float pull = Mathf.Clamp01((d.age - 0.45f) * 3.5f);
                    p = Vector3.MoveTowards(p, pp, (8f + 16f * pull) * dt);
                    d.go.transform.position = p;
                    float dist = Vector3.Distance(p, pp);
                    d.go.transform.localScale = Vector3.one * Mathf.Clamp01(dist * 2.4f);
                    if (dist < 0.22f || d.age > 1.8f)
                    {
                        d.active = false;
                        d.go.SetActive(false);
                    }
                }
            }

            for (int i = wobbles.Count - 1; i >= 0; i--)
            {
                WobbleItem w = wobbles[i];
                if (w.tr == null) { wobbles.RemoveAt(i); continue; }
                w.t += dt;
                if (w.t >= w.dur)
                {
                    w.tr.localRotation = Quaternion.identity;
                    w.tr.localScale = Vector3.one;
                    wobbles.RemoveAt(i);
                    continue;
                }
                float k = 1f - w.t / w.dur;
                float osc = Mathf.Sin(w.t * 28f) * k;
                w.tr.localRotation = Quaternion.AngleAxis(osc * w.amp, w.axis);
                float sq = 1f - osc * 0.09f;
                w.tr.localScale = new Vector3(1f / Mathf.Sqrt(sq), sq, 1f / Mathf.Sqrt(sq));
            }
        }
    }
}
