using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    public enum DropKind : byte { Crop, Wood, Stone, Fiber, Seed, Berry }

    /// <summary>Bouncing 2D pixel-art loot drops with magnetic player pickup and spring wobble for hit props.</summary>
    public class PhysicsDrops : MonoBehaviour
    {
        public static PhysicsDrops I { get; private set; }

        class Drop
        {
            public GameObject go;
            public Renderer r;
            public Vector3 vel;
            public float age;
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
        Material[] dropMats;
        Transform root;
        GameBootstrap game;

        public void Init(GameBootstrap g)
        {
            I = this;
            game = g;
            root = new GameObject("Drops").transform;
            root.SetParent(transform, false);
            BuildMats();
        }

        void BuildMats()
        {
            string[] icons = { "crop", "wood", "stone", "fiber", "seed", "crop" };
            dropMats = new Material[icons.Length];
            for (int i = 0; i < icons.Length; i++)
            {
                Texture2D tx = PixelIcons.Get(icons[i]);
                dropMats[i] = MatLib.SpriteBlend(tx != null ? tx : Texture2D.whiteTexture);
            }
        }

        Drop Acquire(int kindIdx)
        {
            for (int i = 0; i < pool.Count; i++)
            {
                if (!pool[i].active)
                {
                    pool[i].active = true;
                    pool[i].go.SetActive(true);
                    pool[i].r.sharedMaterial = dropMats[kindIdx];
                    MatLib.Set(pool[i].r, kindIdx == 5 ? Cfg.Hex("ff7888") : Color.white);
                    return pool[i];
                }
            }
            GameObject go = PixelSprites.CreateCard("Drop", root, PixelIcons.Get("crop"), 0, 0, 1, 1, 0.44f, 0.44f, false, false, 1f, false);
            Renderer r = go.transform.Find("Sprite").GetComponent<Renderer>();
            r.sharedMaterial = dropMats[kindIdx];
            MatLib.Set(r, kindIdx == 5 ? Cfg.Hex("ff7888") : Color.white);
            var d = new Drop { go = go, r = r, active = true };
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
            int idx = Mathf.Clamp((int)kind, 0, dropMats.Length - 1);
            int n = Mathf.Clamp(visualCount, 1, 5);
            for (int k = 0; k < n; k++)
            {
                Drop d = Acquire(idx);
                float a = Random.value * Mathf.PI * 2f;
                float spd = Random.Range(1.4f, 2.7f);
                d.go.transform.position = worldPos + new Vector3(0f, 0.25f, 0f);
                d.go.transform.localScale = Vector3.one;
                d.vel = new Vector3(Mathf.Cos(a) * spd, Random.Range(4.4f, 6.0f), Mathf.Sin(a) * spd);
                d.age = 0f;
            }
            if (!string.IsNullOrEmpty(label) && game != null && game.Combat != null && game.Combat.Numbers != null)
                game.Combat.Numbers.Spawn(worldPos, label, labelCol ?? Color.white);
        }

        public static void Wobble(Transform target, Vector3 hitFrom, float strength = 1f)
        {
            if (I == null || target == null) return;
            Vector3 d = target.position - hitFrom;
            d.y = 0f;
            Vector3 axis = d.sqrMagnitude > 0.001f ? Vector3.Cross(Vector3.up, d.normalized) : Vector3.forward;
            for (int i = 0; i < I.wobbles.Count; i++)
            {
                if (I.wobbles[i].tr == target)
                {
                    I.wobbles[i].t = 0f;
                    I.wobbles[i].axis = axis;
                    I.wobbles[i].amp = Mathf.Max(I.wobbles[i].amp, 10f * strength);
                    return;
                }
            }
            I.wobbles.Add(new WobbleItem { tr = target, axis = axis, t = 0f, dur = 0.42f, amp = 10f * strength });
        }

        void Update()
        {
            if (game == null || game.State != GameState.Playing) return;
            float dt = Time.deltaTime;
            Vector3 pp = game.Player != null ? game.Player.Pos + new Vector3(0f, 0.45f, 0f) : Vector3.zero;
            Quaternion camRot = game.Cam != null ? game.Cam.transform.rotation : Quaternion.Euler(Cfg.TopDownPitch, 0f, 0f);
            for (int i = 0; i < pool.Count; i++)
            {
                Drop d = pool[i];
                if (!d.active) continue;
                d.age += dt;
                if (d.r != null) d.r.transform.rotation = camRot;
                Vector3 p = d.go.transform.position;
                if (d.age < 0.45f)
                {
                    d.vel.y -= 19f * dt;
                    p += d.vel * dt;
                    float gy = (game.Grid != null ? game.Grid.HeightAt(p.x, p.z) : 0f) + 0.06f;
                    if (p.y < gy)
                    {
                        p.y = gy;
                        d.vel.y = Mathf.Abs(d.vel.y) * 0.45f;
                        d.vel.x *= 0.68f;
                        d.vel.z *= 0.68f;
                    }
                    d.go.transform.position = p;
                }
                else
                {
                    float pull = Mathf.Clamp01((d.age - 0.45f) * 3.6f);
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
                float sq = 1f - osc * 0.08f;
                w.tr.localScale = new Vector3(1f / Mathf.Sqrt(sq), sq, 1f / Mathf.Sqrt(sq));
            }
        }
    }
}
