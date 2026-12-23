using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Filiz
{
    /// <summary>Hybrid Hades x Megabonk weapon engine: Auto-Slash + 5 auto-firing elemental/orbital weapons.</summary>
    public class AutoWeapons : MonoBehaviour
    {
        enum ProjKind : byte { SwordWave, Fireball, Boomerang }

        class Proj
        {
            public bool active;
            public ProjKind kind;
            public Vector3 pos;
            public Vector3 dir;
            public float speed, life, maxLife, radius;
            public int dmg;
            public bool returning;
            public Transform tr;
            public MeshRenderer mr;
        }

        class Beam
        {
            public bool active;
            public float life;
            public Transform tr;
            public MeshRenderer mr;
        }

        const int MaxOrbs = 6;
        const int MaxProjs = 28;
        const int MaxBeams = 14;

        GameBootstrap g;
        readonly Transform[] scytheTr = new Transform[MaxOrbs];
        readonly MeshRenderer[] scytheMr = new MeshRenderer[MaxOrbs];
        readonly Proj[] projs = new Proj[MaxProjs];
        readonly Beam[] beams = new Beam[MaxBeams];
        readonly List<Vector3> hitScratch = new List<Vector3>(16);

        Material matScythe, matFire, matWave, matBoom, matBeam;
        MaterialPropertyBlock mpb;
        float scytheAngle, scytheHitT;
        float lightCd, fireCd, boomCd, novaCd, autoSlashCd;

        public void Init(GameBootstrap game)
        {
            g = game;
            mpb = new MaterialPropertyBlock();
            Shader sh = Resources.Load<Shader>("Shaders/FilizSkySprite");
            matScythe = MakeMat(sh, MakeDiscTex(Cfg.Hex("88f4ff"), Color.white), "WepScytheMat");
            matFire = MakeMat(sh, MakeDiscTex(Cfg.Hex("ff7828"), Cfg.Hex("fff2a0")), "WepFireMat");
            matWave = MakeMat(sh, MakeDiscTex(Cfg.Hex("ffe478"), Color.white), "WepWaveMat");
            matBoom = MakeMat(sh, MakeDiscTex(Cfg.Hex("f8c248"), Cfg.Hex("fff6c4")), "WepBoomMat");
            matBeam = MakeMat(sh, MakeBeamTex(), "WepBeamMat");

            PixelSprites.Ensure();
            Mesh q = PixelSprites.UnitSpriteQuad;
            Mesh gq = PixelSprites.UnitGroundQuad;
            for (int i = 0; i < MaxOrbs; i++)
            {
                var go = MakeQuad("Scythe_" + i, gq, matScythe, new Vector3(0.95f, 1f, 0.95f));
                scytheTr[i] = go.transform;
                scytheMr[i] = go.GetComponent<MeshRenderer>();
                go.SetActive(false);
            }
            for (int i = 0; i < MaxProjs; i++)
            {
                var go = MakeQuad("Proj_" + i, q, matFire, new Vector3(0.85f, 0.85f, 1f));
                projs[i] = new Proj { tr = go.transform, mr = go.GetComponent<MeshRenderer>() };
                go.SetActive(false);
            }
            for (int i = 0; i < MaxBeams; i++)
            {
                var go = MakeQuad("Beam_" + i, gq, matBeam, Vector3.one);
                beams[i] = new Beam { tr = go.transform, mr = go.GetComponent<MeshRenderer>() };
                go.SetActive(false);
            }
        }

        GameObject MakeQuad(string n, Mesh mesh, Material mat, Vector3 scale)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        static Material MakeMat(Shader sh, Texture2D tex, string n)
        {
            var m = new Material(sh) { name = n };
            m.SetTexture("_MainTex", tex);
            return m;
        }

        public void ResetForRun()
        {
            for (int i = 0; i < MaxOrbs; i++) if (scytheTr[i] != null) scytheTr[i].gameObject.SetActive(false);
            for (int i = 0; i < MaxProjs; i++) { projs[i].active = false; if (projs[i].tr != null) projs[i].tr.gameObject.SetActive(false); }
            for (int i = 0; i < MaxBeams; i++) { beams[i].active = false; if (beams[i].tr != null) beams[i].tr.gameObject.SetActive(false); }
            lightCd = 0.8f; fireCd = 1.0f; boomCd = 1.2f; novaCd = 1.8f; autoSlashCd = 0.1f;
        }

        public void OnWeaponUpgraded(WeaponId w)
        {
            if (w == WeaponId.Shockwave) TriggerShockwave(g.Player != null ? g.Player.Pos : Vector3.zero, 1f);
        }

        public void FireSwordWave(Vector3 origin, Vector3 dir, int lv)
        {
            if (lv < 3) return;
            SpawnProj(ProjKind.SwordWave, origin + dir * 0.6f, dir, 12.5f, 0.55f, 0.95f, 2 + lv);
        }

        public void TriggerDashBomb(Vector3 pos, int lv)
        {
            if (lv <= 0 || g == null || g.Zombies == null) return;
            float rad = 2.8f + lv * 0.45f;
            int raw = 3 + lv * 2;
            bool crit = false;
            int dmg = g.Run != null ? g.Run.ComputeHitDamage(raw, out crit) : raw;
            hitScratch.Clear();
            int n = g.Zombies.DamageInRadius(pos, rad, dmg, 8.5f, hitScratch);
            ShowHits(hitScratch, dmg, crit, Cfg.Hex("ff9848"));
            PixelVfxSystem.Play(VfxKind.RotPop, pos + Vector3.up * 0.45f, Cfg.Hex("ffa848"), 1.6f + lv * 0.25f, 0.42f);
            if (n > 0) { g.Sfx("fireball", 0.65f); if (g.Combat != null) g.Combat.AddTrauma(0.32f); }
        }

        public void Tick(float dt)
        {
            if (g == null || g.Run == null || !g.Run.Active || g.Run.IsPausedByUI || g.State != GameState.Playing) return;
            if (g.Player == null || g.Zombies == null) return;

            float atkSpd = Mathf.Max(0.5f, g.Run.AttackSpeedMul);
            Vector3 pp = g.Player.Pos;

            // 1. Hybrid Auto-Slash (swings Sunblade automatically whenever enemies are in reach!)
            autoSlashCd -= dt;
            if (g.Run.AutoAttack && autoSlashCd <= 0f && g.Combat != null)
            {
                Vector3 nearPos;
                float range = Cfg.CleaveRange * g.Run.CleaveRangeMul * 1.18f;
                if (g.Zombies.FindNearest(pp, range, out nearPos))
                {
                    g.Combat.CleaveAttack(nearPos);
                    autoSlashCd = 0.08f;
                }
            }

            // 2. Orbiting Scythes
            UpdateScythes(dt, pp, g.Run.WeaponLv[(int)WeaponId.Scythes], atkSpd);

            // 3. Chain Lightning
            int lvL = g.Run.WeaponLv[(int)WeaponId.Lightning];
            if (lvL > 0)
            {
                lightCd -= dt * atkSpd;
                if (lightCd <= 0f)
                {
                    if (FireChainLightning(pp, lvL)) lightCd = Mathf.Max(0.75f, 2.25f - lvL * 0.22f);
                    else lightCd = 0.25f;
                }
            }

            // 4. Fireball Barrage
            int lvF = g.Run.WeaponLv[(int)WeaponId.Fireball];
            if (lvF > 0)
            {
                fireCd -= dt * atkSpd;
                if (fireCd <= 0f)
                {
                    if (FireFireballs(pp, lvF)) fireCd = Mathf.Max(0.85f, 2.35f - lvF * 0.22f);
                    else fireCd = 0.25f;
                }
            }

            // 5. Bouncing Boomerang
            int lvB = g.Run.WeaponLv[(int)WeaponId.Boomerang];
            if (lvB > 0)
            {
                boomCd -= dt * atkSpd;
                if (boomCd <= 0f)
                {
                    if (FireBoomerangs(pp, lvB)) boomCd = Mathf.Max(0.95f, 2.5f - lvB * 0.22f);
                    else boomCd = 0.25f;
                }
            }

            // 6. Shockwave Nova
            int lvN = g.Run.WeaponLv[(int)WeaponId.Shockwave];
            if (lvN > 0)
            {
                novaCd -= dt * atkSpd;
                if (novaCd <= 0f)
                {
                    TriggerShockwave(pp, 1f);
                    novaCd = Mathf.Max(1.6f, 4.2f - lvN * 0.42f);
                }
            }

            UpdateProjs(dt, pp);
            UpdateBeams(dt);
        }

        void UpdateScythes(float dt, Vector3 pp, int lv, float atkSpd)
        {
            int count = lv <= 0 ? 0 : Mathf.Min(MaxOrbs, 1 + lv + (g.Run.BonusProj > 0 ? 1 : 0));
            scytheAngle += dt * (2.8f + lv * 0.45f) * atkSpd;
            float rad = 2.15f + lv * 0.22f;
            scytheHitT -= dt;
            bool doHit = scytheHitT <= 0f;
            if (doHit) scytheHitT = 0.26f;

            for (int i = 0; i < MaxOrbs; i++)
            {
                bool on = i < count;
                if (scytheTr[i].gameObject.activeSelf != on) scytheTr[i].gameObject.SetActive(on);
                if (!on) continue;
                float a = scytheAngle + i * (Mathf.PI * 2f / count);
                Vector3 op = new Vector3(pp.x + Mathf.Cos(a) * rad, 0.35f, pp.z + Mathf.Sin(a) * rad);
                scytheTr[i].position = op;
                scytheTr[i].rotation = Quaternion.Euler(0f, -scytheAngle * Mathf.Rad2Deg * 3.5f, 0f);
                if (doHit)
                {
                    bool crit;
                    int dmg = g.Run.ComputeHitDamage(2 + lv, out crit);
                    hitScratch.Clear();
                    if (g.Zombies.DamageInRadius(op, 0.95f, dmg, 4.8f, hitScratch) > 0)
                        ShowHits(hitScratch, dmg, crit, Cfg.Hex("74f0ff"));
                }
            }
        }

        bool FireChainLightning(Vector3 pp, int lv)
        {
            Vector3 first;
            if (!g.Zombies.FindNearest(pp, 10.5f, out first)) return false;
            int chains = 2 + lv + g.Run.BonusProj;
            bool crit;
            int dmg = g.Run.ComputeHitDamage(3 + lv * 2, out crit);
            hitScratch.Clear();
            int n = g.Zombies.ChainDamage(first, 5.4f, chains, dmg, hitScratch);
            if (n <= 0) return false;

            Vector3 prev = pp + Vector3.up * 0.55f;
            for (int i = 0; i < hitScratch.Count; i++)
            {
                Vector3 next = hitScratch[i] + Vector3.up * 0.55f;
                SpawnBeam(prev, next);
                PixelVfxSystem.Play(VfxKind.HitSpark, next, Cfg.Hex("82f4ff"), 1.25f, 0.22f);
                prev = next;
            }
            ShowHits(hitScratch, dmg, crit, Cfg.Hex("82f4ff"));
            g.Sfx("lightning", 0.65f);
            return true;
        }

        bool FireFireballs(Vector3 pp, int lv)
        {
            Vector3 target;
            if (!g.Zombies.FindNearest(pp, 12f, out target)) return false;
            Vector3 baseDir = (target - pp); baseDir.y = 0f;
            if (baseDir.sqrMagnitude < 0.01f) baseDir = Vector3.forward; else baseDir.Normalize();
            int cnt = 1 + (lv >= 3 ? 1 : 0) + g.Run.BonusProj;
            for (int k = 0; k < cnt; k++)
            {
                float spread = cnt == 1 ? 0f : (k - (cnt - 1) * 0.5f) * 16f;
                Vector3 d = Quaternion.Euler(0f, spread, 0f) * baseDir;
                SpawnProj(ProjKind.Fireball, pp + d * 0.5f, d, 9.8f, 1.35f, 0.85f, 4 + lv * 2);
            }
            g.Sfx("fireball", 0.55f);
            return true;
        }

        bool FireBoomerangs(Vector3 pp, int lv)
        {
            Vector3 target;
            if (!g.Zombies.FindNearest(pp, 11.5f, out target)) return false;
            Vector3 baseDir = (target - pp); baseDir.y = 0f;
            if (baseDir.sqrMagnitude < 0.01f) baseDir = Vector3.forward; else baseDir.Normalize();
            int cnt = 1 + (lv >= 4 ? 1 : 0) + g.Run.BonusProj;
            for (int k = 0; k < cnt; k++)
            {
                float spread = cnt == 1 ? 0f : (k - (cnt - 1) * 0.5f) * 22f;
                Vector3 d = Quaternion.Euler(0f, spread, 0f) * baseDir;
                SpawnProj(ProjKind.Boomerang, pp + d * 0.4f, d, 11.2f, 1.45f, 0.95f, 3 + lv * 2);
            }
            g.Sfx("place", 0.5f);
            return true;
        }

        public void TriggerShockwave(Vector3 pp, float scaleMul)
        {
            int lv = Mathf.Max(1, g.Run.WeaponLv[(int)WeaponId.Shockwave]);
            float rad = (3.4f + lv * 0.48f) * scaleMul;
            bool crit;
            int dmg = g.Run.ComputeHitDamage(3 + lv * 2, out crit);
            hitScratch.Clear();
            int n = g.Zombies.DamageInRadius(pp, rad, dmg, 10.5f, hitScratch);
            ShowHits(hitScratch, dmg, crit, Cfg.Hex("e096ff"));
            PixelVfxSystem.Play(VfxKind.DashBurst, pp + Vector3.up * 0.35f, Cfg.Hex("d898ff"), 2.4f + lv * 0.35f, 0.42f);
            Particles.Emit(pp + Vector3.up * 0.25f, Cfg.Hex("e4a8ff"), 14, 4.2f, 0.45f, 0.11f, 2f, 3.2f);
            if (n > 0 && g.Combat != null) g.Combat.AddTrauma(0.36f);
            g.Sfx("fireball", 0.6f);
        }

        void SpawnProj(ProjKind kind, Vector3 pos, Vector3 dir, float speed, float life, float rad, int dmg)
        {
            Proj p = null;
            for (int i = 0; i < MaxProjs; i++) if (!projs[i].active) { p = projs[i]; break; }
            if (p == null) p = projs[0];
            p.active = true; p.kind = kind; p.pos = new Vector3(pos.x, 0.55f, pos.z);
            p.dir = dir.normalized; p.speed = speed; p.life = p.maxLife = life; p.radius = rad; p.dmg = dmg; p.returning = false;
            p.mr.sharedMaterial = kind == ProjKind.Fireball ? matFire : kind == ProjKind.Boomerang ? matBoom : matWave;
            float sz = kind == ProjKind.SwordWave ? 1.15f : 0.78f;
            p.tr.localScale = new Vector3(sz, sz, 1f);
            p.tr.position = p.pos;
            p.tr.gameObject.SetActive(true);
        }

        void UpdateProjs(float dt, Vector3 pp)
        {
            Quaternion camRot = g.Cam != null ? g.Cam.transform.rotation : Quaternion.Euler(Cfg.TopDownPitch, 0f, 0f);
            for (int i = 0; i < MaxProjs; i++)
            {
                Proj p = projs[i];
                if (!p.active) continue;
                p.life -= dt;
                if (p.life <= 0f) { p.active = false; p.tr.gameObject.SetActive(false); continue; }

                if (p.kind == ProjKind.Boomerang && p.life < p.maxLife * 0.52f)
                {
                    p.returning = true;
                    Vector3 back = (pp - p.pos); back.y = 0f;
                    if (back.sqrMagnitude < 0.45f) { p.active = false; p.tr.gameObject.SetActive(false); continue; }
                    p.dir = back.normalized;
                }

                p.pos += p.dir * p.speed * dt;
                p.tr.position = p.pos;
                p.tr.rotation = camRot * Quaternion.Euler(0f, 0f, p.kind == ProjKind.Boomerang ? Time.time * 720f : 0f);

                bool crit;
                int dmg = g.Run.ComputeHitDamage(p.dmg, out crit);
                hitScratch.Clear();
                if (p.kind == ProjKind.Fireball)
                {
                    if (g.Zombies.DamageInRadius(p.pos, 0.85f, 0, 0f, hitScratch) > 0)
                    {
                        float blastR = 2.25f + g.Run.WeaponLv[(int)WeaponId.Fireball] * 0.28f;
                        hitScratch.Clear();
                        g.Zombies.DamageInRadius(p.pos, blastR, dmg, 7.5f, hitScratch);
                        ShowHits(hitScratch, dmg, crit, Cfg.Hex("ff963c"));
                        PixelVfxSystem.Play(VfxKind.RotPop, p.pos, Cfg.Hex("ff9442"), 1.55f, 0.36f);
                        Particles.Emit(p.pos, Cfg.Hex("ff8830"), 8, 2.4f, 0.35f, 0.1f, 5f, 2.6f);
                        p.active = false; p.tr.gameObject.SetActive(false);
                    }
                }
                else
                {
                    if (g.Zombies.DamageInRadius(p.pos, p.radius, dmg, 4.5f, hitScratch) > 0)
                    {
                        ShowHits(hitScratch, dmg, crit, p.kind == ProjKind.Boomerang ? Cfg.Hex("ffd858") : Cfg.Hex("fff09c"));
                        if (p.kind == ProjKind.SwordWave) { p.active = false; p.tr.gameObject.SetActive(false); }
                    }
                }
            }
        }

        void SpawnBeam(Vector3 a, Vector3 b)
        {
            Beam slot = null;
            for (int i = 0; i < MaxBeams; i++) if (!beams[i].active) { slot = beams[i]; break; }
            if (slot == null) slot = beams[0];
            Vector3 d = b - a;
            float len = Mathf.Max(0.2f, d.magnitude);
            slot.active = true; slot.life = 0.16f;
            slot.tr.position = (a + b) * 0.5f;
            slot.tr.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
            slot.tr.localScale = new Vector3(0.32f, 1f, len);
            slot.tr.gameObject.SetActive(true);
        }

        void UpdateBeams(float dt)
        {
            for (int i = 0; i < MaxBeams; i++)
            {
                Beam b = beams[i];
                if (!b.active) continue;
                b.life -= dt;
                if (b.life <= 0f) { b.active = false; b.tr.gameObject.SetActive(false); }
            }
        }

        void ShowHits(List<Vector3> pts, int dmg, bool crit, Color col)
        {
            if (g.Combat == null || g.Combat.Numbers == null) return;
            Color c = crit ? Cfg.Hex("ffe04a") : col;
            string tx = crit ? dmg + "!" : dmg.ToString();
            for (int i = 0; i < pts.Count; i++) g.Combat.Numbers.Spawn(pts[i], tx, c, crit);
        }

        static Texture2D MakeDiscTex(Color main, Color core)
        {
            const int s = 16;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    Color col = d < 3.2f ? core : d < 6.0f ? main : d < 7.2f ? Cfg.Hex("1b1828") : Color.clear;
                    t.SetPixel(x, y, col);
                }
            t.Apply();
            return t;
        }

        static Texture2D MakeBeamTex()
        {
            var t = new Texture2D(8, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 8; x++)
                {
                    int zig = (y % 4 == 1) ? 1 : (y % 4 == 3 ? -1 : 0);
                    float d = Mathf.Abs((x - 3.5f) - zig * 0.8f);
                    Color col = d < 1.1f ? Color.white : d < 2.3f ? Cfg.Hex("6cecff") : Color.clear;
                    t.SetPixel(x, y, col);
                }
            t.Apply();
            return t;
        }
    }
}
