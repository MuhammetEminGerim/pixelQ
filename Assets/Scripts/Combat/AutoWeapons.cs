using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Filiz
{
    /// <summary>Hybrid Hades x Megabonk weapon engine with crisp pixel-art scythes, axes, fireballs, waves & shockwave rings.</summary>
    public class AutoWeapons : MonoBehaviour
    {
        enum ProjKind : byte { SwordWave, Fireball, Boomerang }

        class Proj
        {
            public bool active;
            public ProjKind kind;
            public Vector3 pos;
            public Vector3 dir;
            public float speed, life, maxLife, radius, trailCd;
            public int dmg;
            public Transform tr;
            public MeshRenderer mr;
        }

        class Beam { public bool active; public float life; public Transform tr; public MeshRenderer mr; }
        class NovaRing { public bool active; public float t, dur, maxRad; public Transform tr; public MeshRenderer mr; public Color col; }

        const int MaxOrbs = 6;
        const int MaxProjs = 28;
        const int MaxBeams = 14;
        const int MaxNovas = 6;

        GameBootstrap g;
        readonly Transform[] scytheTr = new Transform[MaxOrbs];
        readonly Proj[] projs = new Proj[MaxProjs];
        readonly Beam[] beams = new Beam[MaxBeams];
        readonly NovaRing[] novas = new NovaRing[MaxNovas];
        readonly List<Vector3> hitScratch = new List<Vector3>(16);

        Material matScythe, matFire, matWave, matBoom, matBeam, matNova;
        MaterialPropertyBlock mpb;
        float scytheAngle, scytheHitT, scytheTrailT;
        float lightCd, fireCd, boomCd, novaCd, autoSlashCd;

        public void Init(GameBootstrap game)
        {
            g = game;
            mpb = new MaterialPropertyBlock();
            Shader sh = Resources.Load<Shader>("Shaders/FilizSkySprite");
            matScythe = MakeMat(sh, MakeScytheTex(), "WepScytheMat");
            matFire = MakeMat(sh, MakeFireballTex(), "WepFireMat");
            matWave = MakeMat(sh, MakeSwordWaveTex(), "WepWaveMat");
            matBoom = MakeMat(sh, MakeBoomerangAxeTex(), "WepBoomMat");
            matBeam = MakeMat(sh, MakeBeamTex(), "WepBeamMat");
            matNova = MakeMat(sh, MakeShockwaveRingTex(), "WepNovaMat");

            PixelSprites.Ensure();
            Mesh q = PixelSprites.UnitSpriteQuad;
            Mesh gq = PixelSprites.UnitGroundQuad;
            for (int i = 0; i < MaxOrbs; i++)
            {
                var go = MakeQuad("Scythe_" + i, gq, matScythe, new Vector3(1.18f, 1f, 1.18f));
                scytheTr[i] = go.transform;
                go.SetActive(false);
            }
            for (int i = 0; i < MaxProjs; i++)
            {
                var go = MakeQuad("Proj_" + i, q, matFire, new Vector3(0.95f, 0.95f, 1f));
                projs[i] = new Proj { tr = go.transform, mr = go.GetComponent<MeshRenderer>() };
                go.SetActive(false);
            }
            for (int i = 0; i < MaxBeams; i++)
            {
                var go = MakeQuad("Beam_" + i, gq, matBeam, Vector3.one);
                beams[i] = new Beam { tr = go.transform, mr = go.GetComponent<MeshRenderer>() };
                go.SetActive(false);
            }
            for (int i = 0; i < MaxNovas; i++)
            {
                var go = MakeQuad("NovaRing_" + i, gq, matNova, Vector3.one);
                novas[i] = new NovaRing { tr = go.transform, mr = go.GetComponent<MeshRenderer>() };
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
            for (int i = 0; i < MaxNovas; i++) { novas[i].active = false; if (novas[i].tr != null) novas[i].tr.gameObject.SetActive(false); }
            lightCd = 0.8f; fireCd = 1.0f; boomCd = 1.2f; novaCd = 1.8f; autoSlashCd = 0.1f;
        }

        public void OnWeaponUpgraded(WeaponId w)
        {
            if (w == WeaponId.Shockwave) TriggerShockwave(g.Player != null ? g.Player.Pos : Vector3.zero, 1f);
        }

        public void FireSwordWave(Vector3 origin, Vector3 dir, int lv)
        {
            if (lv < 3) return;
            bool evo = lv >= RunProgression.MaxWeaponLv;
            int cnt = evo ? 3 : 1;
            for (int k = 0; k < cnt; k++)
            {
                float spread = cnt == 1 ? 0f : (k - 1) * 22f;
                Vector3 d = Quaternion.Euler(0f, spread, 0f) * dir;
                SpawnProj(ProjKind.SwordWave, origin + d * 0.65f, d, evo ? 15.0f : 13.0f, evo ? 0.68f : 0.55f, evo ? 1.35f : 1.05f, evo ? 11 : (2 + lv));
            }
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
            if (g.Run != null && n > 0) g.Run.RecordWeaponDamage(WeaponId.Sunblade, dmg * n);
            if (g.Arena != null) g.Arena.SmashInRadius(pos, rad);
            ShowHits(hitScratch, dmg, crit, Cfg.Hex("ff9848"));
            SpawnNovaRing(pos, rad, Cfg.Hex("ff9442"), 0.28f);
            PixelVfxSystem.PlayClip("fire/meteor", pos + Vector3.up * 0.5f, Color.white, 2.2f, 0.42f);
            if (g.Juice != null) g.Juice.SpawnDecal(pos, DecalKind.Scorch, rad * 0.65f);
            if (n > 0) { g.Sfx("fireball", 0.65f); if (g.Combat != null) g.Combat.AddTrauma(0.32f); }
        }

        public void Tick(float dt)
        {
            if (g == null || g.Run == null || !g.Run.Active || g.Run.IsPausedByUI || g.State != GameState.Playing) return;
            if (g.Player == null || g.Zombies == null) return;

            float atkSpd = Mathf.Max(0.5f, g.Run.AttackSpeedMul);
            Vector3 pp = g.Player.Pos;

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

            UpdateScythes(dt, pp, g.Run.WeaponLv[(int)WeaponId.Scythes], atkSpd);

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
            UpdateNovas(dt);
        }

        void UpdateScythes(float dt, Vector3 pp, int lv, float atkSpd)
        {
            bool evo = lv >= RunProgression.MaxWeaponLv;
            int count = lv <= 0 ? 0 : (evo ? MaxOrbs : Mathf.Min(MaxOrbs, 1 + lv + (g.Run.BonusProj > 0 ? 1 : 0)));
            scytheAngle += dt * (evo ? 6.4f : (3.1f + lv * 0.48f)) * atkSpd;
            float rad = evo ? (2.75f + Mathf.Sin(Time.time * 4.2f) * 0.85f) : (2.25f + lv * 0.22f);
            scytheHitT -= dt;
            scytheTrailT -= dt;
            bool doHit = scytheHitT <= 0f;
            if (doHit) scytheHitT = evo ? 0.18f : 0.26f;
            bool doTrail = scytheTrailT <= 0f;
            if (doTrail) scytheTrailT = 0.08f;

            for (int i = 0; i < MaxOrbs; i++)
            {
                bool on = i < count;
                if (scytheTr[i].gameObject.activeSelf != on) scytheTr[i].gameObject.SetActive(on);
                if (!on) continue;
                float a = scytheAngle + i * (Mathf.PI * 2f / count);
                Vector3 op = new Vector3(pp.x + Mathf.Cos(a) * rad, 0.34f, pp.z + Mathf.Sin(a) * rad);
                scytheTr[i].position = op;
                scytheTr[i].rotation = Quaternion.Euler(0f, -Time.time * (evo ? 820f : 540f) + i * 90f, 0f);
                scytheTr[i].localScale = evo ? new Vector3(1.42f, 1f, 1.42f) : new Vector3(1.18f, 1f, 1.18f);
                if (doTrail) Particles.Emit(op, evo ? Cfg.Hex("ff5488") : Cfg.Hex("74f0ff"), 1, 0.35f, 0.22f, 0.06f, 0.5f, 0.6f);
                if (doHit)
                {
                    bool crit;
                    int dmg = g.Run.ComputeHitDamage(evo ? 10 : (2 + lv), out crit);
                    hitScratch.Clear();
                    int nh = g.Zombies.DamageInRadius(op, evo ? 1.25f : 1.0f, dmg, 4.8f, hitScratch);
                    if (nh > 0)
                    {
                        g.Run.RecordWeaponDamage(WeaponId.Scythes, dmg * nh);
                        ShowHits(hitScratch, dmg, crit, evo ? Cfg.Hex("ff6896") : Cfg.Hex("74f0ff"));
                    }
                    if (g.Arena != null) g.Arena.SmashInRadius(op, 0.9f);
                }
            }
        }

        bool FireChainLightning(Vector3 pp, int lv)
        {
            bool evo = lv >= RunProgression.MaxWeaponLv;
            Vector3 first;
            if (!g.Zombies.FindNearest(pp, evo ? 13f : 10.5f, out first)) return false;
            int chains = (evo ? 8 : (2 + lv)) + g.Run.BonusProj;
            bool crit;
            int dmg = g.Run.ComputeHitDamage(evo ? 16 : (3 + lv * 2), out crit);
            hitScratch.Clear();
            int n = g.Zombies.ChainDamage(first, evo ? 6.8f : 5.4f, chains, dmg, hitScratch);
            if (n <= 0) return false;
            g.Run.RecordWeaponDamage(WeaponId.Lightning, dmg * n);

            Vector3 prev = pp + Vector3.up * 0.55f;
            for (int i = 0; i < hitScratch.Count; i++)
            {
                Vector3 next = hitScratch[i] + Vector3.up * 0.55f;
                SpawnBeam(prev, next);
                if (evo || i == 0) PixelVfxSystem.PlayClip("lightning/lightning-strike", hitScratch[i] + Vector3.up * 1.4f, Color.white, evo ? 2.6f : 2.1f, 0.42f);
                else PixelVfxSystem.PlayClip("lightning/zap-hit", next, Cfg.Hex("82f4ff"), 1.65f, 0.28f);
                if (evo) SpawnNovaRing(hitScratch[i], 2.1f, Cfg.Hex("5ce8ff"), 0.24f);
                prev = next;
            }
            ShowHits(hitScratch, dmg, crit, Cfg.Hex("82f4ff"));
            g.Sfx("lightning", evo ? 0.85f : 0.65f);
            return true;
        }

        bool FireFireballs(Vector3 pp, int lv)
        {
            bool evo = lv >= RunProgression.MaxWeaponLv;
            Vector3 target;
            if (!g.Zombies.FindNearest(pp, 12.5f, out target)) return false;
            Vector3 baseDir = (target - pp); baseDir.y = 0f;
            if (baseDir.sqrMagnitude < 0.01f) baseDir = Vector3.forward; else baseDir.Normalize();
            int cnt = (evo ? 3 : (1 + (lv >= 3 ? 1 : 0))) + g.Run.BonusProj;
            for (int k = 0; k < cnt; k++)
            {
                float spread = cnt == 1 ? 0f : (k - (cnt - 1) * 0.5f) * 16f;
                Vector3 d = Quaternion.Euler(0f, spread, 0f) * baseDir;
                SpawnProj(ProjKind.Fireball, pp + d * 0.5f, d, evo ? 11.4f : 10.2f, 1.4f, evo ? 1.2f : 0.9f, evo ? 18 : (4 + lv * 2));
            }
            g.Sfx("fireball", 0.58f);
            return true;
        }

        bool FireBoomerangs(Vector3 pp, int lv)
        {
            bool evo = lv >= RunProgression.MaxWeaponLv;
            Vector3 target;
            if (!g.Zombies.FindNearest(pp, 12f, out target)) return false;
            Vector3 baseDir = (target - pp); baseDir.y = 0f;
            if (baseDir.sqrMagnitude < 0.01f) baseDir = Vector3.forward; else baseDir.Normalize();
            int cnt = (evo ? 4 : (1 + (lv >= 4 ? 1 : 0))) + g.Run.BonusProj;
            for (int k = 0; k < cnt; k++)
            {
                float spread = cnt == 1 ? 0f : (k - (cnt - 1) * 0.5f) * (evo ? 28f : 22f);
                Vector3 d = Quaternion.Euler(0f, spread, 0f) * baseDir;
                SpawnProj(ProjKind.Boomerang, pp + d * 0.4f, d, evo ? 13.6f : 11.4f, 1.55f, evo ? 1.25f : 1.0f, evo ? 15 : (3 + lv * 2));
            }
            g.Sfx("place", 0.5f);
            return true;
        }

        public void TriggerShockwave(Vector3 pp, float scaleMul)
        {
            int lv = Mathf.Max(1, g.Run.WeaponLv[(int)WeaponId.Shockwave]);
            bool evo = lv >= RunProgression.MaxWeaponLv;
            float rad = (evo ? 6.4f : (3.4f + lv * 0.48f)) * scaleMul;
            bool crit;
            int dmg = g.Run.ComputeHitDamage(evo ? 18 : (3 + lv * 2), out crit);
            hitScratch.Clear();
            int n = g.Zombies.DamageInRadius(pp, rad, dmg, evo ? 13.5f : 10.5f, hitScratch);
            if (n > 0) g.Run.RecordWeaponDamage(WeaponId.Shockwave, dmg * n);
            if (g.Arena != null) g.Arena.SmashInRadius(pp, rad);
            ShowHits(hitScratch, dmg, crit, evo ? Cfg.Hex("ff88e8") : Cfg.Hex("e096ff"));
            SpawnNovaRing(pp, rad, evo ? Cfg.Hex("ff5ce8") : Cfg.Hex("c46cff"), 0.36f);
            PixelVfxSystem.PlayClip("arcane/mana-burst", pp + Vector3.up * 0.55f, evo ? Cfg.Hex("ff88f0") : Color.white, evo ? 3.8f : 2.6f, 0.48f);
            Particles.Emit(pp + Vector3.up * 0.25f, Cfg.Hex("e4a8ff"), evo ? 22 : 14, 4.4f, 0.45f, 0.11f, 2f, 3.2f);
            if (n > 0 && g.Combat != null) g.Combat.AddTrauma(evo ? 0.55f : 0.36f);
            g.Sfx("fireball", 0.65f);
        }

        void SpawnNovaRing(Vector3 pp, float maxRad, Color col, float dur)
        {
            NovaRing slot = null;
            for (int i = 0; i < MaxNovas; i++) if (!novas[i].active) { slot = novas[i]; break; }
            if (slot == null) slot = novas[0];
            slot.active = true; slot.t = 0f; slot.dur = dur; slot.maxRad = maxRad; slot.col = col;
            slot.tr.position = new Vector3(pp.x, 0.14f, pp.z);
            slot.tr.localScale = new Vector3(0.8f, 1f, 0.8f);
            mpb.Clear();
            mpb.SetVector("_MainTex_ST", new Vector4(1f, 1f, 0f, 0f));
            mpb.SetColor("_BaseColor", col);
            mpb.SetColor("_Emission", col * 0.55f);
            slot.mr.SetPropertyBlock(mpb);
            slot.tr.gameObject.SetActive(true);
        }

        void UpdateNovas(float dt)
        {
            for (int i = 0; i < MaxNovas; i++)
            {
                NovaRing r = novas[i];
                if (!r.active) continue;
                r.t += dt;
                float u = Mathf.Clamp01(r.t / r.dur);
                if (u >= 1f) { r.active = false; r.tr.gameObject.SetActive(false); continue; }
                float ease = 1f - (1f - u) * (1f - u);
                float diam = Mathf.Lerp(0.8f, r.maxRad * 2.05f, ease);
                r.tr.localScale = new Vector3(diam, 1f, diam);
                Color c = r.col; c.a = (1f - u) * 0.92f;
                mpb.Clear();
                mpb.SetVector("_MainTex_ST", new Vector4(1f, 1f, 0f, 0f));
                mpb.SetColor("_BaseColor", c);
                mpb.SetColor("_Emission", new Color(c.r * 0.6f * c.a, c.g * 0.6f * c.a, c.b * 0.6f * c.a, 0f));
                r.mr.SetPropertyBlock(mpb);
            }
        }

        void SpawnProj(ProjKind kind, Vector3 pos, Vector3 dir, float speed, float life, float rad, int dmg)
        {
            Proj p = null;
            for (int i = 0; i < MaxProjs; i++) if (!projs[i].active) { p = projs[i]; break; }
            if (p == null) p = projs[0];
            p.active = true; p.kind = kind; p.pos = new Vector3(pos.x, 0.55f, pos.z);
            p.dir = dir.normalized; p.speed = speed; p.life = p.maxLife = life; p.radius = rad; p.dmg = dmg; p.trailCd = 0f;
            p.mr.sharedMaterial = kind == ProjKind.Fireball ? matFire : kind == ProjKind.Boomerang ? matBoom : matWave;
            float sz = kind == ProjKind.SwordWave ? 1.45f : kind == ProjKind.Boomerang ? 1.05f : 0.96f;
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
                    Vector3 back = (pp - p.pos); back.y = 0f;
                    if (back.sqrMagnitude < 0.45f) { p.active = false; p.tr.gameObject.SetActive(false); continue; }
                    p.dir = back.normalized;
                }

                p.pos += p.dir * p.speed * dt;
                p.tr.position = p.pos;
                float spinZ = p.kind == ProjKind.Boomerang ? Time.time * 920f : Mathf.Atan2(p.dir.z, p.dir.x) * Mathf.Rad2Deg;
                p.tr.rotation = camRot * Quaternion.Euler(0f, 0f, spinZ);

                p.trailCd -= dt;
                if (p.trailCd <= 0f)
                {
                    p.trailCd = 0.045f;
                    if (p.kind == ProjKind.Fireball) Particles.Emit(p.pos, Cfg.Hex("ff9638"), 1, 0.5f, 0.25f, 0.08f, -1f, 0.8f);
                    else if (p.kind == ProjKind.SwordWave) Particles.Emit(p.pos, Cfg.Hex("ffe878"), 1, 0.4f, 0.2f, 0.07f, 0f, 0.5f);
                }

                bool crit;
                int dmg = g.Run.ComputeHitDamage(p.dmg, out crit);
                hitScratch.Clear();
                if (p.kind == ProjKind.Fireball)
                {
                    if (g.Zombies.DamageInRadius(p.pos, 0.88f, 0, 0f, hitScratch) > 0)
                    {
                        bool evoF = g.Run.IsWeaponEvolved(WeaponId.Fireball);
                        float blastR = (evoF ? 3.8f : 2.35f) + g.Run.WeaponLv[(int)WeaponId.Fireball] * 0.28f;
                        hitScratch.Clear();
                        int nf = g.Zombies.DamageInRadius(p.pos, blastR, dmg, 7.5f, hitScratch);
                        if (nf > 0) g.Run.RecordWeaponDamage(WeaponId.Fireball, dmg * nf);
                        if (g.Arena != null) g.Arena.SmashInRadius(p.pos, blastR);
                        ShowHits(hitScratch, dmg, crit, Cfg.Hex("ff963c"));
                        SpawnNovaRing(p.pos, blastR, Cfg.Hex("ff7828"), 0.28f);
                        PixelVfxSystem.PlayClip("fire/meteor", p.pos + Vector3.up * 0.6f, Color.white, evoF ? 3.1f : 2.1f, 0.44f);
                        if (g.Juice != null) g.Juice.SpawnDecal(p.pos, DecalKind.Scorch, blastR * 0.65f);
                        Particles.Emit(p.pos, Cfg.Hex("ff8830"), 10, 2.6f, 0.35f, 0.1f, 5f, 2.6f);
                        p.active = false; p.tr.gameObject.SetActive(false);
                    }
                }
                else
                {
                    if (g.Arena != null) g.Arena.SmashInRadius(p.pos, p.radius);
                    int np = g.Zombies.DamageInRadius(p.pos, p.radius, dmg, 4.5f, hitScratch);
                    if (np > 0)
                    {
                        g.Run.RecordWeaponDamage(p.kind == ProjKind.Boomerang ? WeaponId.Boomerang : WeaponId.Sunblade, dmg * np);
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
            slot.active = true; slot.life = 0.18f;
            slot.tr.position = (a + b) * 0.5f;
            slot.tr.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
            slot.tr.localScale = new Vector3(0.42f, 1f, len);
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

        // ---- Crisp pixel-art procedural weapon textures (Point+Clamp)
        static Texture2D MakeFromAscii(string[] rows, Color a, Color b, Color c)
        {
            int s = rows.Length;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Color dk = Cfg.Hex("1b1828");
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    char ch = rows[s - 1 - y][x];
                    Color col = ch == '#' ? dk : ch == 'A' ? a : ch == 'B' ? b : ch == 'C' ? c : Color.clear;
                    t.SetPixel(x, y, col);
                }
            t.Apply();
            return t;
        }

        static Texture2D MakeScytheTex()
        {
            return MakeFromAscii(new[] {
                ".....########...", "...##BBBBBBBB##.", "..#BBAAAAAAAABB#", ".#BA#####AAAAB#.",
                "#BA#.....##AAB#.", "#B#........#AB#.", "...........#AB#.", "..........#CCB#.",
                ".........#CC#...", "........#CC#....", ".......#CC#.....", "......#CC#......",
                ".....#CC#.......", "....#CC#........", "...#CC#.........", "...###.........."
            }, Cfg.Hex("54e4ff"), Color.white, Cfg.Hex("8c58d8"));
        }

        static Texture2D MakeBoomerangAxeTex()
        {
            return MakeFromAscii(new[] {
                "....###..###....", "..##BBB##BBB##..", ".#BAAA####AAAB#.", "#BAA##CCCC##AAB#",
                "#BA#..#CC#..#AB#", "#BA#..#CC#..#AB#", ".###..#CC#..###.", "......#CC#......",
                "......#CC#......", ".###..#CC#..###.", "#BA#..#CC#..#AB#", "#BA#..#CC#..#AB#",
                "#BAA##CCCC##AAB#", ".#BAAA####AAAB#.", "..##BBB##BBB##..", "....###..###...."
            }, Cfg.Hex("f8b838"), Cfg.Hex("fff6c4"), Cfg.Hex("985c28"));
        }

        static Texture2D MakeFireballTex()
        {
            return MakeFromAscii(new[] {
                "........####....", "......##AAAA##..", "....##AABBBBAA#.", "..##AAABBBBBBA#.",
                ".#AAAABBBCCCBBA#", "#AAABBBBCCCCBBA#", "#AAABBBCCCCCBBA#", "#AAABBBBCCCCBBA#",
                ".#AAAABBBCCCBBA#", "..##AAABBBBBBA#.", "....##AABBBBAA#.", "......##AAAA##..",
                "........####....", "................", "................", "................"
            }, Cfg.Hex("ff4c1e"), Cfg.Hex("ffb830"), Color.white);
        }

        static Texture2D MakeSwordWaveTex()
        {
            return MakeFromAscii(new[] {
                "......####......", ".......##BB#....", ".........#BB#...", "..........#BAB#.",
                "...........#BAB#", "...........#BAB#", "............#BAB", "............#BAB",
                "............#BAB", "............#BAB", "...........#BAB#", "...........#BAB#",
                "..........#BAB#.", ".........#BB#...", ".......##BB#....", "......####......"
            }, Cfg.Hex("ffd448"), Color.white, Cfg.Hex("ff9824"));
        }

        static Texture2D MakeBeamTex()
        {
            var t = new Texture2D(8, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 8; x++)
                {
                    int zig = (y % 4 == 1) ? 1 : (y % 4 == 3 ? -1 : 0);
                    float d = Mathf.Abs((x - 3.5f) - zig * 0.9f);
                    Color col = d < 1.15f ? Color.white : d < 2.5f ? Cfg.Hex("6cecff") : Color.clear;
                    t.SetPixel(x, y, col);
                }
            t.Apply();
            return t;
        }

        static Texture2D MakeShockwaveRingTex()
        {
            const int s = 64;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    Color col = (d >= 26.5f && d <= 30.8f) ? Color.white
                        : (d >= 21.5f && d < 26.5f) ? new Color(1f, 1f, 1f, 0.45f)
                        : Color.clear;
                    t.SetPixel(x, y, col);
                }
            t.Apply();
            return t;
        }
    }
}
