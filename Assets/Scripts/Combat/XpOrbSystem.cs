using UnityEngine;
using UnityEngine.Rendering;

namespace Filiz
{
    public enum OrbKind : byte { XpSmall = 0, XpMed = 1, XpBig = 2, XpBoss = 3, Gold = 4, Heart = 5, Magnet = 6 }

    /// <summary>Pooled glowing XP gems, gold coins, hearts, and magnet pickups with vacuum pull & rising chimes.</summary>
    public class XpOrbSystem : MonoBehaviour
    {
        const int PoolSize = 160;

        class Orb
        {
            public bool active;
            public bool magnetized;
            public OrbKind kind;
            public int value;
            public Vector3 pos;
            public Vector3 vel;
            public float age;
            public Transform tr;
            public MeshRenderer mr;
        }

        GameBootstrap g;
        readonly Orb[] pool = new Orb[PoolSize];
        Texture2D gemTex, coinTex, heartTex, magTex;
        Material matGem, matCoin, matHeart, matMag;
        MaterialPropertyBlock mpb;
        float chimePitch = 1f;
        float chimeResetT;

        public int ActiveCount { get; private set; }
        public int CollectedCount { get; private set; }

        public void Init(GameBootstrap game)
        {
            g = game;
            mpb = new MaterialPropertyBlock();
            gemTex = MakeDiamondTex();
            coinTex = MakeCoinTex();
            heartTex = MakeHeartTex();
            magTex = MakeMagnetTex();
            Shader sh = Resources.Load<Shader>("Shaders/FilizSkySprite");
            matGem = MakeMat(sh, gemTex, "OrbGemMat");
            matCoin = MakeMat(sh, coinTex, "OrbCoinMat");
            matHeart = MakeMat(sh, heartTex, "OrbHeartMat");
            matMag = MakeMat(sh, magTex, "OrbMagMat");

            PixelSprites.Ensure();
            Mesh quad = PixelSprites.UnitSpriteQuad;
            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject("Orb_" + i);
                go.transform.SetParent(transform, false);
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = quad;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = matGem;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                go.SetActive(false);
                pool[i] = new Orb { tr = go.transform, mr = mr };
            }
        }

        static Material MakeMat(Shader sh, Texture2D tex, string n)
        {
            var m = new Material(sh) { name = n };
            m.SetTexture("_MainTex", tex);
            return m;
        }

        public void ClearAll()
        {
            for (int i = 0; i < PoolSize; i++)
            {
                pool[i].active = false;
                pool[i].magnetized = false;
                if (pool[i].tr != null) pool[i].tr.gameObject.SetActive(false);
            }
            ActiveCount = 0;
        }

        public void SpawnXp(Vector3 pos, int value, OrbKind kind = OrbKind.XpSmall)
        {
            Spawn(pos, kind, Mathf.Max(1, value));
        }

        public void SpawnGold(Vector3 pos, int value)
        {
            Spawn(pos, OrbKind.Gold, Mathf.Max(1, value));
        }

        public void SpawnHeart(Vector3 pos)
        {
            Spawn(pos, OrbKind.Heart, 2);
        }

        public void SpawnMagnet(Vector3 pos)
        {
            Spawn(pos, OrbKind.Magnet, 1);
        }

        void Spawn(Vector3 pos, OrbKind kind, int val)
        {
            Orb slot = null;
            for (int i = 0; i < PoolSize; i++)
                if (!pool[i].active) { slot = pool[i]; break; }
            if (slot == null)
            {
                // Recycle oldest small XP orb by merging its value into the new orb!
                slot = pool[0];
                if (slot.kind <= OrbKind.XpBig && kind <= OrbKind.XpBig) val += slot.value;
            }
            else ActiveCount++;

            slot.active = true;
            slot.magnetized = false;
            slot.kind = kind;
            slot.value = val;
            slot.age = 0f;
            slot.pos = new Vector3(pos.x, 0.22f, pos.z);
            float ang = Random.value * Mathf.PI * 2f;
            float spd = Random.Range(1.4f, 3.1f);
            slot.vel = new Vector3(Mathf.Cos(ang) * spd, Random.Range(3.2f, 4.6f), Mathf.Sin(ang) * spd);

            float sz = kind == OrbKind.XpBoss ? 0.68f : kind == OrbKind.XpBig ? 0.56f : kind == OrbKind.Heart || kind == OrbKind.Magnet ? 0.58f : 0.44f;
            slot.tr.localScale = new Vector3(sz, sz, 1f);
            slot.tr.position = slot.pos;
            slot.mr.sharedMaterial = kind == OrbKind.Gold ? matCoin : kind == OrbKind.Heart ? matHeart : kind == OrbKind.Magnet ? matMag : matGem;
            Color tint = kind == OrbKind.XpBoss ? Cfg.Hex("e478ff")
                : kind == OrbKind.XpBig ? Cfg.Hex("ffda48")
                : kind == OrbKind.XpMed ? Cfg.Hex("52f088")
                : kind == OrbKind.XpSmall ? Cfg.Hex("48dcff")
                : Color.white;
            mpb.Clear();
            mpb.SetVector("_MainTex_ST", new Vector4(1f, 1f, 0f, 0f));
            mpb.SetColor("_BaseColor", tint);
            mpb.SetColor("_Emission", Color.black);
            slot.mr.SetPropertyBlock(mpb);
            slot.tr.gameObject.SetActive(true);
        }

        public void TriggerGlobalMagnet()
        {
            for (int i = 0; i < PoolSize; i++)
            {
                if (pool[i].active && (pool[i].kind <= OrbKind.Gold))
                    pool[i].magnetized = true;
            }
            if (g != null)
            {
                g.Sfx("lightning", 0.85f);
                g.Toast(Loc.T("t_magnet_all"));
            }
        }

        public void Tick(float dt)
        {
            if (g == null || g.Player == null || g.State != GameState.Playing) return;
            if (g.Run != null && g.Run.IsPausedByUI) return;

            if (chimeResetT > 0f) { chimeResetT -= dt; if (chimeResetT <= 0f) chimePitch = 1f; }
            Vector3 pp = g.Player.Pos + Vector3.up * 0.35f;
            float magR = g.Run != null ? g.Run.MagnetRadius : 3.2f;
            float magR2 = magR * magR;
            Quaternion camRot = g.Cam != null ? g.Cam.transform.rotation : Quaternion.Euler(Cfg.TopDownPitch, 0f, 0f);

            for (int i = 0; i < PoolSize; i++)
            {
                Orb o = pool[i];
                if (!o.active) continue;
                o.age += dt;
                if (o.age > 35f && !o.magnetized) { Release(o); continue; }

                if (o.pos.y > 0.08f || o.vel.y > 0f)
                {
                    o.vel.y -= 14f * dt;
                    o.pos += o.vel * dt;
                    if (o.pos.y < 0.08f) { o.pos.y = 0.08f; o.vel = Vector3.zero; }
                }

                float dx = pp.x - o.pos.x, dz = pp.z - o.pos.z;
                float d2 = dx * dx + dz * dz;
                if (!o.magnetized && o.age > 0.16f && d2 <= magR2) o.magnetized = true;

                if (o.magnetized)
                {
                    float d = Mathf.Sqrt(d2);
                    if (d < 0.65f) { Collect(o); continue; }
                    float pull = Mathf.Lerp(10.5f, 18.5f, Mathf.Clamp01(o.age * 0.8f));
                    o.pos.x += (dx / d) * pull * dt;
                    o.pos.z += (dz / d) * pull * dt;
                    o.pos.y = Mathf.MoveTowards(o.pos.y, 0.35f, dt * 3f);
                }

                float bob = o.magnetized ? 0f : Mathf.Sin(Time.time * 5.2f + i) * 0.06f;
                o.tr.position = o.pos + new Vector3(0f, bob, 0f);
                o.tr.rotation = camRot;
            }
        }

        void Collect(Orb o)
        {
            OrbKind k = o.kind;
            int val = o.value;
            Release(o);
            CollectedCount++;

            if (k <= OrbKind.XpBoss)
            {
                if (g.Run != null) g.Run.AddXp(val);
                if (g.Audio != null)
                {
                    g.Audio.SfxPitched("xp_gem", 0.45f, chimePitch);
                    chimePitch = Mathf.Min(1.75f, chimePitch + 0.045f);
                    chimeResetT = 0.38f;
                }
            }
            else if (k == OrbKind.Gold)
            {
                if (g.Run != null) g.Run.AddGold(val);
                if (g.Audio != null) g.Audio.SfxPitched("xp_gem", 0.55f, 1.35f);
            }
            else if (k == OrbKind.Heart)
            {
                int maxHp = g.Run != null ? g.Run.MaxHp : Cfg.MaxHp;
                g.Player.Hp = Mathf.Min(maxHp, g.Player.Hp + val);
                g.Sfx("grow", 0.8f);
                if (g.Combat != null && g.Combat.Numbers != null)
                    g.Combat.Numbers.Spawn(g.Player.Pos, "+" + val + " HP", Cfg.Hex("72f28e"), true);
            }
            else if (k == OrbKind.Magnet)
            {
                TriggerGlobalMagnet();
            }
        }

        void Release(Orb o)
        {
            o.active = false;
            o.magnetized = false;
            o.tr.gameObject.SetActive(false);
            ActiveCount = Mathf.Max(0, ActiveCount - 1);
        }

        // ---- Procedural crisp 14x14 faceted pixel pickup textures (no outline washout)
        static Texture2D MakeTex(string[] rows, Color main, Color hi, Color edge)
        {
            int sz = rows.Length;
            var t = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Color shade = Color.Lerp(main, new Color(0.18f, 0.22f, 0.36f, 1f), 0.38f);
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    char c = rows[sz - 1 - y][x];
                    Color col = c == '#' ? edge : c == '+' ? hi : c == '-' ? shade : c == '*' ? main : Color.clear;
                    t.SetPixel(x, y, col);
                }
            t.Apply();
            return t;
        }

        static Texture2D MakeDiamondTex()
        {
            string[] r = {
                ".....##.....", "....#++#....", "...#++**#...", "..#++****#..",
                ".#++****--#.", "#+*****----#", "#+****-----#", ".#***-----#.",
                "..#**----#..", "...#*---#...", "....#--#....", ".....##....."
            };
            return MakeTex(r, new Color(0.86f, 0.94f, 1f, 1f), Color.white, Cfg.Hex("181426"));
        }

        static Texture2D MakeCoinTex()
        {
            string[] r = {
                "...######...", "..#++++++#..", ".#+******+#.", "#+***++***+#",
                "#***++++***#", "#***++++***#", "#***++++***#", "#****++****#",
                ".#********#.", "..#******#..", "...######...", "............"
            };
            return MakeTex(r, Cfg.Hex("f4b838"), Cfg.Hex("fff2a4"), Cfg.Hex("1b1828"));
        }

        static Texture2D MakeHeartTex()
        {
            string[] r = {
                "............", ".###....###.", "#+++#..#+++#", "#++**##**++#",
                "#**********#", "#**********#", ".#********#.", "..#******#..",
                "...#****#...", "....#**#....", ".....##.....", "............"
            };
            return MakeTex(r, Cfg.Hex("f04658"), Cfg.Hex("ffa8b4"), Cfg.Hex("1b1828"));
        }

        static Texture2D MakeMagnetTex()
        {
            string[] r = {
                "..###..###..", ".#++#..#++#.", ".#**#..#**#.", ".#**#..#**#.",
                ".#**#..#**#.", ".#**#..#**#.", ".#**####**#.", ".#********#.",
                "..#******#..", "...######...", "............", "............"
            };
            return MakeTex(r, Cfg.Hex("54d8ff"), Cfg.Hex("ffffff"), Cfg.Hex("1b1828"));
        }
    }
}
