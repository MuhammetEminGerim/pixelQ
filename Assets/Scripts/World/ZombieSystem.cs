using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Filiz
{
    public enum EnemyKind : byte { Slime = 0, Imp = 1, Boar = 2, Spitter = 3, Golem = 4, Boss = 5 }

    public class ZombieSystem : MonoBehaviour
    {
        public WorldGrid Grid;
        public WorldView View;
        public DayNight Clock;
        public GameBootstrap Game;
        public PlayerController Player;

        class Z
        {
            public Transform root, visual;
            public Renderer spriteR;
            public EnemyKind kind;
            public int bossTier; // 1 = Boar King, 2 = Spore Sovereign, 3 = Forest Overlord
            public bool elite, flipX, burning;
            public Vector3 pos, knockVel, chargeDir;
            public float yaw, bobPhase, hurtT, atkCd, specialCd, chargeT, windupT, dieT, dieDur, speed, radius, kbResist, dustT;
            public int hp, maxHp, xpVal, goldVal, touchDmg;
            public float knockT;
        }

        class EnemyShot
        {
            public bool active;
            public Vector3 pos, dir;
            public float life;
            public Transform tr;
        }

        readonly List<Z> zs = new List<Z>(64);
        readonly EnemyShot[] shots = new EnemyShot[24];
        Material shotMat;
        float spawnTimer = 1.2f;
        float eliteTimer = 38f;
        float swarmTimer = 68f;
        float bossTimer = 95f;
        int bossWaveCount;

        static Color H(string s) { return Cfg.Hex(s); }

        public bool HasActiveBoss { get { return FindBoss() != null; } }
        public float ActiveBossHp01 { get { Z b = FindBoss(); return b != null && b.maxHp > 0 ? Mathf.Clamp01((float)b.hp / b.maxHp) : 0f; } }
        public Vector3 ActiveBossPos { get { Z b = FindBoss(); return b != null ? b.pos : Vector3.zero; } }
        public int ActiveBossHp { get { Z b = FindBoss(); return b != null ? b.hp : 0; } }
        public int ActiveBossMaxHp { get { Z b = FindBoss(); return b != null ? b.maxHp : 1; } }
        public string ActiveBossNameKey
        {
            get
            {
                Z b = FindBoss();
                if (b == null) return "rl_boss_name";
                return b.bossTier == 1 ? "rl_boss_1" : b.bossTier == 2 ? "rl_boss_2" : "rl_boss_name";
            }
        }

        public void Init(GameBootstrap g, WorldGrid grid, WorldView view, DayNight clock, PlayerController player)
        {
            Game = g; Grid = grid; View = view; Clock = clock; Player = player;
            Shader sh = Resources.Load<Shader>("Shaders/FilizSkySprite");
            shotMat = new Material(sh) { name = "SpitterShotMat" };
            shotMat.SetTexture("_MainTex", MakeSporeTex());
            PixelSprites.Ensure();
            for (int i = 0; i < shots.Length; i++)
            {
                var go = new GameObject("SporeShot_" + i);
                go.transform.SetParent(transform, false);
                go.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
                go.AddComponent<MeshFilter>().sharedMesh = PixelSprites.UnitSpriteQuad;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = shotMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                go.SetActive(false);
                shots[i] = new EnemyShot { tr = go.transform };
            }
        }

        public void ResetForRun()
        {
            for (int i = zs.Count - 1; i >= 0; i--)
                if (zs[i].root != null) Destroy(zs[i].root.gameObject);
            zs.Clear();
            for (int i = 0; i < shots.Length; i++)
            {
                shots[i].active = false;
                if (shots[i].tr != null) shots[i].tr.gameObject.SetActive(false);
            }
            spawnTimer = 0.6f;
            eliteTimer = 36f;
            swarmTimer = 68f;
            bossTimer = 95f;
            bossWaveCount = 0;
        }

        public int Alive
        {
            get
            {
                int n = 0;
                for (int i = 0; i < zs.Count; i++) if (!zs[i].burning) n++;
                return n;
            }
        }

        Z FindBoss()
        {
            for (int i = 0; i < zs.Count; i++)
                if (!zs[i].burning && zs[i].kind == EnemyKind.Boss) return zs[i];
            return null;
        }

        public void Tick(float dt)
        {
            if (Game.State != GameState.Playing) return;
            if (Game.Run != null && Game.Run.IsPausedByUI) return;

            bool arena = Game.Run != null && Game.Run.Active;
            if (arena)
            {
                TickHordeDirector(dt);
            }
            else
            {
                bool night = Clock.IsNight;
                if (Game.RotMode && night)
                {
                    spawnTimer -= dt;
                    if (spawnTimer <= 0f)
                    {
                        int maxAlive = Mathf.Min(4, 2 + (Clock.day - 1) / 2);
                        if (Alive < maxAlive) SpawnOne();
                        spawnTimer = Alive < 2 ? 10f : 18f;
                    }
                }
                else
                {
                    spawnTimer = 4f;
                    for (int i = 0; i < zs.Count; i++)
                        if (!zs[i].burning) { zs[i].burning = true; zs[i].dieT = zs[i].dieDur = 1.2f; }
                }
            }

            for (int i = zs.Count - 1; i >= 0; i--) UpdateZ(zs[i], dt, i);
            UpdateShots(dt);
        }

        void TickHordeDirector(float dt)
        {
            int wave = Game.Run.Wave;
            int cap = Mathf.Min(42, 10 + wave * 4);
            spawnTimer -= dt;
            if (spawnTimer <= 0f)
            {
                int pack = Mathf.Min(4, 1 + wave / 2);
                for (int k = 0; k < pack && Alive < cap; k++)
                    SpawnAtRing(PickKindForWave(wave), false);
                spawnTimer = Mathf.Max(0.45f, 1.85f - wave * 0.14f);
            }

            eliteTimer -= dt;
            if (eliteTimer <= 0f && Alive < cap + 4)
            {
                eliteTimer = Mathf.Max(26f, 44f - wave * 2f);
                EnemyKind ek = wave >= 3 ? (Random.value < 0.5f ? EnemyKind.Golem : EnemyKind.Boar) : EnemyKind.Boar;
                SpawnAtRing(ek, true);
                Game.Toast(Loc.T("t_elite_spawn"));
            }

            swarmTimer -= dt;
            if (swarmTimer <= 0f && Alive < cap + 10)
            {
                swarmTimer = 72f;
                SpawnSwarmAmbush(wave);
            }

            bossTimer -= dt;
            if (bossTimer <= 0f && !HasActiveBoss)
            {
                bossTimer = 110f;
                bossWaveCount++;
                SpawnBoss();
            }
        }

        public void SpawnSwarmAmbush(int wave)
        {
            Vector3 pp = Player.Pos;
            int cnt = 10;
            EnemyKind sk = wave >= 3 ? EnemyKind.Imp : EnemyKind.Slime;
            for (int i = 0; i < cnt; i++)
            {
                float a = (i / (float)cnt) * Mathf.PI * 2f;
                Vector3 p = new Vector3(pp.x + Mathf.Cos(a) * 11.5f, 0f, pp.z + Mathf.Sin(a) * 11.5f);
                Vector2Int c = Cfg.CellOf(p);
                if (Grid.InPlay(c.x, c.y) && !Grid.IsSolid(c.x, c.y)) SpawnAt(p, sk, false);
            }
            Game.Sfx("boss_roar", 0.65f);
            if (Game.Juice != null) Game.Juice.ShowBanner(Loc.T("bn_swarm_title"), Loc.T("bn_swarm_sub"), Cfg.Hex("ff7842"), 2.4f);
        }

        EnemyKind PickKindForWave(int wave)
        {
            float r = Random.value;
            if (wave <= 1) return r < 0.65f ? EnemyKind.Slime : EnemyKind.Imp;
            if (wave == 2) return r < 0.40f ? EnemyKind.Slime : r < 0.72f ? EnemyKind.Imp : EnemyKind.Boar;
            if (wave == 3) return r < 0.28f ? EnemyKind.Slime : r < 0.54f ? EnemyKind.Imp : r < 0.78f ? EnemyKind.Boar : EnemyKind.Spitter;
            return r < 0.22f ? EnemyKind.Slime : r < 0.44f ? EnemyKind.Imp : r < 0.64f ? EnemyKind.Boar : r < 0.84f ? EnemyKind.Spitter : EnemyKind.Golem;
        }

        public void SpawnOne() { SpawnAtRing(EnemyKind.Slime, false); }
        public void DebugSpawn(Vector3 p) { SpawnAt(p, EnemyKind.Slime, false); }
        public void SpawnArchetype(Vector3 p, EnemyKind kind, bool elite = false) { SpawnAt(p, kind, elite); }

        public void SpawnBoss()
        {
            if (bossWaveCount <= 0) bossWaveCount = 1;
            SpawnAtRing(EnemyKind.Boss, true);
            Game.Sfx("boss_roar", 0.95f);
            if (Game.Combat != null) Game.Combat.AddTrauma(0.65f);
            Game.Toast(Loc.T("t_boss_spawn"));
            if (Game.Juice != null) Game.Juice.ShowBanner(Loc.T("bn_boss_title"), Loc.T(ActiveBossNameKey), Cfg.Hex("ff4868"), 3.0f);
        }

        void SpawnAtRing(EnemyKind kind, bool elite)
        {
            Vector3 pp = Player.Pos;
            float lim = Cfg.N * 0.5f - Cfg.Border - 2f;
            for (int tries = 0; tries < 18; tries++)
            {
                float a = Random.value * Mathf.PI * 2f;
                float r = kind == EnemyKind.Boss ? 12.5f : Random.Range(11.5f, 16.5f);
                Vector3 p = new Vector3(Mathf.Clamp(pp.x + Mathf.Cos(a) * r, -lim, lim), 0f, Mathf.Clamp(pp.z + Mathf.Sin(a) * r, -lim, lim));
                Vector2Int c = Cfg.CellOf(p);
                if (!Grid.InPlay(c.x, c.y) || Grid.IsSolid(c.x, c.y)) continue;
                SpawnAt(p, kind, elite);
                return;
            }
        }

        void SpawnAt(Vector3 p, EnemyKind kind, bool elite)
        {
            p.y = 0f;
            int wave = Game.Run != null && Game.Run.Active ? Game.Run.Wave : 1;
            float waveScale = 1f + (wave - 1) * 0.24f;

            int baseHp = kind == EnemyKind.Boss ? 68 + bossWaveCount * 42
                : kind == EnemyKind.Golem ? 14
                : kind == EnemyKind.Boar ? 7
                : kind == EnemyKind.Spitter ? 5
                : kind == EnemyKind.Imp ? 3 : 3;
            int hp = Mathf.Max(2, Mathf.RoundToInt(baseHp * (kind == EnemyKind.Boss ? 1f : waveScale) * (elite && kind != EnemyKind.Boss ? 2.6f : 1f)));
            float spd = kind == EnemyKind.Imp ? 2.85f : kind == EnemyKind.Boar ? 2.15f : kind == EnemyKind.Boss ? 1.85f : kind == EnemyKind.Golem ? 1.35f : kind == EnemyKind.Spitter ? 1.55f : 1.75f;
            float size = kind == EnemyKind.Boss ? 3.25f : kind == EnemyKind.Golem ? 2.05f : kind == EnemyKind.Boar ? 1.75f : kind == EnemyKind.Spitter ? 1.55f : kind == EnemyKind.Imp ? 1.40f : 1.45f;
            if (elite && kind != EnemyKind.Boss) size *= 1.25f;

            int tier = kind == EnemyKind.Boss ? (bossWaveCount == 1 ? 1 : bossWaveCount == 2 ? 2 : 3) : 0;
            var z = new Z
            {
                kind = kind, bossTier = tier, elite = elite, pos = p, hp = hp, maxHp = hp,
                speed = spd * (1f + Mathf.Min(0.45f, (wave - 1) * 0.04f)),
                radius = kind == EnemyKind.Boss ? 0.9f : 0.42f,
                kbResist = kind == EnemyKind.Boss ? 0.85f : kind == EnemyKind.Golem ? 0.65f : elite ? 0.45f : 0f,
                xpVal = kind == EnemyKind.Boss ? 52 : elite ? 14 : kind == EnemyKind.Golem ? 8 : kind == EnemyKind.Boar || kind == EnemyKind.Spitter ? 4 : 2,
                goldVal = kind == EnemyKind.Boss ? 65 : elite ? 18 : (Random.value < 0.35f ? 2 : 0),
                touchDmg = kind == EnemyKind.Boss ? 2 : 1,
                bobPhase = Random.value * 6f, atkCd = 0.5f, specialCd = Random.Range(1.8f, 3.0f)
            };

            z.root = new GameObject("Enemy_" + kind).transform;
            z.visual = new GameObject("Visual").transform;
            z.visual.SetParent(z.root, false);

            GameObject card;
            if (kind == EnemyKind.Slime || PixelSprites.Monsters == null)
                card = PixelSprites.CreateCard("SpriteCard", z.visual, PixelSprites.Rot, 0, 0, 4, 1, size, size, true, true, 0.62f, true);
            else
            {
                int col = kind == EnemyKind.Boss ? (tier == 1 ? 1 : tier == 2 ? 2 : 0) : (int)kind - 1;
                int row = kind == EnemyKind.Boss ? (tier == 3 ? 1 : 0) : 0;
                card = PixelSprites.CreateCard("SpriteCard", z.visual, PixelSprites.Monsters, col, row, 4, 2, size, size, true, true, 0.68f, true);
            }
            Transform sp = card.transform.Find("Sprite");
            z.spriteR = sp != null ? sp.GetComponent<Renderer>() : card.GetComponentInChildren<Renderer>();
            z.root.position = p;
            zs.Add(z);
        }

        void UpdateZ(Z z, float dt, int index)
        {
            if (z.burning)
            {
                z.dieT -= dt;
                float k = Mathf.Max(0f, z.dieT / z.dieDur);
                z.visual.localScale = new Vector3(0.6f + 0.4f * k, Mathf.Max(0.05f, k), 0.6f + 0.4f * k);
                if (z.dieT <= 0f) { Destroy(z.root.gameObject); zs.RemoveAt(index); }
                return;
            }

            z.hurtT -= dt;
            z.atkCd -= dt;
            z.specialCd -= dt;

            Vector3 pp = Player.Pos;
            float dx = pp.x - z.pos.x, dz = pp.z - z.pos.z;
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            Vector3 to = d > 0.001f ? new Vector3(dx / d, 0f, dz / d) : Vector3.forward;

            // Despawn far normal mobs in endless runs so density stays near player
            if (Game.Run != null && Game.Run.Active && z.kind != EnemyKind.Boss && d > 28f)
            {
                Destroy(z.root.gameObject);
                zs.RemoveAt(index);
                return;
            }

            // Archetype specials with expressive telegraphs & windups
            Vector3 moveDir = to;
            float moveSpd = z.speed;
            if (z.kind == EnemyKind.Boar)
            {
                if (z.windupT > 0f)
                {
                    z.windupT -= dt;
                    moveSpd = 0.2f;
                    if (Random.value < dt * 16f)
                        Particles.Emit(z.pos + Vector3.up * 0.25f, H("ff6a28"), 1, 0.9f, 0.28f, 0.08f, 3f, 1.8f);
                    if (z.windupT <= 0f) z.chargeT = 0.62f;
                }
                else if (z.chargeT > 0f)
                {
                    z.chargeT -= dt; moveDir = z.chargeDir; moveSpd = z.speed * 2.65f;
                    z.dustT -= dt;
                    if (z.dustT <= 0f) { z.dustT = 0.06f; Particles.Emit(z.pos + Vector3.up * 0.08f, H("c4a072"), 2, 0.8f, 0.3f, 0.08f, 3f, 1.4f); }
                }
                else if (z.specialCd <= 0f && d > 2.4f && d < 8.8f)
                {
                    z.chargeDir = to; z.windupT = 0.45f; z.specialCd = 3.5f;
                    if (z.elite && Game.Telegraphs != null) Game.Telegraphs.SpawnChargeLane(z.pos, to, 6.2f, 1.4f, 0.48f);
                }
            }
            else if (z.kind == EnemyKind.Spitter)
            {
                if (d < 5.5f) moveSpd = z.speed * 0.22f;
                if (z.windupT > 0f)
                {
                    z.windupT -= dt; moveSpd = 0.1f;
                    if (z.windupT <= 0f)
                    {
                        SpawnSporeShot(z.pos + Vector3.up * 0.55f, to);
                        Particles.Emit(z.pos + Vector3.up * 0.55f, H("86f048"), 5, 1.4f, 0.3f, 0.08f, 3f, 1.8f);
                    }
                }
                else if (z.specialCd <= 0f && d < 11f)
                {
                    z.windupT = 0.40f; z.specialCd = 2.8f;
                }
            }
            else if (z.kind == EnemyKind.Boss)
            {
                if (z.chargeT > 0f)
                {
                    z.chargeT -= dt; moveDir = z.chargeDir; moveSpd = z.speed * 3.1f;
                    z.dustT -= dt;
                    if (z.dustT <= 0f) { z.dustT = 0.05f; Particles.Emit(z.pos + Vector3.up * 0.1f, H("ff6838"), 2, 1.1f, 0.35f, 0.1f, 3f, 1.8f); }
                }
                else if (z.windupT > 0f)
                {
                    z.windupT -= dt; moveSpd = z.speed * 0.22f;
                    if (Random.value < dt * 20f)
                        Particles.Emit(z.pos + Vector3.up * 0.9f, H("d878ff"), 1, 1.6f, 0.45f, 0.11f, -2.2f, 2.0f);
                    if (z.windupT <= 0f)
                    {
                        if (z.bossTier == 1)
                        {
                            z.chargeT = 0.72f;
                        }
                        else if (z.bossTier == 2)
                        {
                            for (int s = 0; s < 10; s++)
                            {
                                float a = (s * 36f + Time.time * 30f) * Mathf.Deg2Rad;
                                SpawnSporeShot(z.pos + Vector3.up * 0.7f, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
                            }
                        }
                        else
                        {
                            for (int s = 0; s < 12; s++)
                            {
                                float a = (s * 30f + Time.time * 25f) * Mathf.Deg2Rad;
                                SpawnSporeShot(z.pos + Vector3.up * 0.7f, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
                            }
                            PixelVfxSystem.PlayClip("arcane/mana-burst", z.pos + Vector3.up * 0.7f, Cfg.Hex("d46cff"), 3.0f, 0.48f);
                        }
                        if (Game.Combat != null) Game.Combat.AddTrauma(0.36f);
                    }
                }
                else if (z.specialCd <= 0f && d < 13.5f)
                {
                    z.windupT = 0.72f;
                    z.specialCd = 3.6f;
                    if (z.bossTier == 1)
                    {
                        z.chargeDir = to;
                        if (Game.Telegraphs != null) Game.Telegraphs.SpawnChargeLane(z.pos, to, 8.8f, 2.1f, 0.72f);
                    }
                    else if (Game.Telegraphs != null)
                    {
                        int circles = z.bossTier == 2 ? 3 : 4;
                        for (int k = 0; k < circles; k++)
                        {
                            Vector3 off = k == 0 ? Vector3.zero : new Vector3(Random.Range(-3.2f, 3.2f), 0f, Random.Range(-3.2f, 3.2f));
                            Game.Telegraphs.SpawnDangerCircle(pp + off, z.bossTier == 2 ? 1.85f : 2.1f, 1.05f + k * 0.14f, z.bossTier == 2);
                        }
                    }
                }
            }

            float hitDist = z.radius + 0.52f;
            bool playerAirClear = z.kind != EnemyKind.Imp && Player != null && Player.Mega != null && Player.Mega.IsAirborneClear;
            if (!playerAirClear && d < hitDist && z.atkCd <= 0f)
            {
                z.atkCd = 1.05f;
                Player.TakeHit(z.pos);
            }

            Vector3 kbv = z.knockT > 0f ? z.knockVel : Vector3.zero;
            Vector3 want = z.pos + moveDir * moveSpd * dt + kbv * dt;
            Vector3 np = z.pos;
            Vector3 tx = new Vector3(want.x, 0f, z.pos.z);
            if (Grid.CanMove(z.pos, tx, 0.26f)) np = tx;
            Vector3 tz = new Vector3(np.x, 0f, want.z);
            if (Grid.CanMove(np, tz, 0.26f)) np = tz;
            z.pos = np;
            if (z.knockT > 0f) { z.knockT -= dt; z.knockVel = Vector3.Lerp(z.knockVel, Vector3.zero, dt * 7f); }

            if (Mathf.Abs(dx) > 0.08f) z.flipX = dx < 0f;
            float animRate = z.kind == EnemyKind.Imp ? 12.5f : z.kind == EnemyKind.Boar ? (z.chargeT > 0f ? 15f : 7.5f) : z.kind == EnemyKind.Golem || z.kind == EnemyKind.Boss ? 4.0f : 5.4f;
            z.bobPhase += dt * animRate;
            float sinB = Mathf.Sin(z.bobPhase);
            float hop = Mathf.Abs(sinB);
            z.root.position = z.pos;

            Vector3 vPos = Vector3.zero;
            Vector3 vScale = Vector3.one;
            float vTilt = 0f;

            if (z.kind == EnemyKind.Imp)
            {
                vPos = new Vector3(0f, 0.26f + sinB * 0.14f, 0f);
                vScale = new Vector3(1f + sinB * 0.14f, 1f - sinB * 0.10f, 1f);
                vTilt = (z.flipX ? 12f : -12f) + Mathf.Cos(z.bobPhase * 0.5f) * 5f;
            }
            else if (z.kind == EnemyKind.Boar)
            {
                if (z.windupT > 0f)
                {
                    vPos = new Vector3(Mathf.Sin(Time.time * 55f) * 0.07f, 0f, 0f);
                    vScale = new Vector3(1.18f, 0.78f, 1f);
                    vTilt = z.flipX ? -8f : 8f;
                }
                else if (z.chargeT > 0f)
                {
                    vPos = new Vector3(0f, hop * 0.12f, 0f);
                    vScale = new Vector3(1.16f, 0.88f, 1f);
                    vTilt = z.flipX ? 14f : -14f;
                }
                else
                {
                    vPos = new Vector3(0f, hop * 0.08f, 0f);
                    vScale = new Vector3(1f + (0.5f - hop) * 0.10f, 1f + (hop - 0.5f) * 0.10f, 1f);
                    vTilt = sinB * 4.5f;
                }
            }
            else if (z.kind == EnemyKind.Spitter)
            {
                if (z.windupT > 0f)
                {
                    float puff = 1f - (z.windupT / 0.40f);
                    vScale = new Vector3(1f + puff * 0.26f, 1f + puff * 0.24f, 1f);
                    vPos = new Vector3(0f, puff * 0.05f, 0f);
                }
                else
                {
                    vPos = new Vector3(0f, hop * 0.07f, 0f);
                    vScale = new Vector3(1f + (0.5f - hop) * 0.12f, 1f + (hop - 0.5f) * 0.14f, 1f);
                    vTilt = sinB * 6f;
                }
            }
            else if (z.kind == EnemyKind.Golem || z.kind == EnemyKind.Boss)
            {
                vPos = new Vector3(0f, hop * 0.09f, 0f);
                vScale = new Vector3(1f + (0.5f - hop) * 0.08f, 1f + (hop - 0.5f) * 0.08f, 1f);
                vTilt = sinB * 7.5f;
                if (z.windupT > 0f)
                {
                    float p = 0.5f + 0.5f * Mathf.Sin(Time.time * 24f);
                    vScale *= 1.04f + p * 0.08f;
                }
            }
            else // Slime
            {
                vPos = new Vector3(0f, hop * 0.16f, 0f);
                vScale = new Vector3(1f + (0.5f - hop) * 0.22f, 1f + (hop - 0.5f) * 0.24f, 1f);
                vTilt = sinB * 5f;
            }

            bool hurt = z.hurtT > 0f;
            if (hurt)
            {
                float sq = Mathf.Clamp01(z.hurtT / 0.18f);
                vScale = new Vector3(vScale.x * (1f + sq * 0.22f), vScale.y * (1f - sq * 0.18f), 1f);
            }
            z.visual.localPosition = vPos;
            z.visual.localRotation = Quaternion.Euler(0f, 0f, vTilt);
            z.visual.localScale = vScale;

            float hf = hurt ? Mathf.Clamp01(z.hurtT * 5.5f) : 0f;
            Color tint = z.kind == EnemyKind.Boss && z.bossTier == 1 ? Cfg.Hex("ff9898")
                : z.kind == EnemyKind.Boss && z.bossTier == 2 ? Cfg.Hex("9cff88")
                : (z.elite && z.kind != EnemyKind.Boss ? Color.Lerp(Color.white, Cfg.Hex("ffd468"), 0.32f) : Color.white);
            Color em = hurt ? new Color(hf * 0.85f, hf * 0.72f, hf * 0.65f, 0f)
                : (z.windupT > 0f ? (z.kind == EnemyKind.Boar || z.bossTier == 1 ? new Color(0.65f, 0.22f, 0.06f, 0f) : z.kind == EnemyKind.Spitter || z.bossTier == 2 ? new Color(0.22f, 0.55f, 0.12f, 0f) : new Color(0.55f, 0.22f, 0.75f, 0f))
                : (z.elite ? new Color(0.16f, 0.08f, 0.24f, 0f) : Color.black));
            if (z.kind == EnemyKind.Slime || PixelSprites.Monsters == null)
                PixelSprites.SetCell(z.spriteR, hurt ? 3 : ((int)(z.bobPhase * 1.4f) % 3), 0, 4, 1, z.flipX, tint, em);
            else
            {
                int col = z.kind == EnemyKind.Boss ? (z.bossTier == 1 ? 1 : z.bossTier == 2 ? 2 : 0) : (int)z.kind - 1;
                int row = z.kind == EnemyKind.Boss ? (z.bossTier == 3 ? 1 : 0) : 0;
                PixelSprites.SetCell(z.spriteR, col, row, 4, 2, z.flipX, tint, em);
            }
        }

        void SpawnSporeShot(Vector3 pos, Vector3 dir)
        {
            EnemyShot slot = null;
            for (int i = 0; i < shots.Length; i++) if (!shots[i].active) { slot = shots[i]; break; }
            if (slot == null) slot = shots[0];
            slot.active = true; slot.pos = pos; slot.dir = dir.normalized; slot.life = 3.2f;
            slot.tr.position = pos;
            slot.tr.gameObject.SetActive(true);
        }

        void UpdateShots(float dt)
        {
            Vector3 pp = Player != null ? Player.Pos : Vector3.zero;
            Quaternion camRot = Game.Cam != null ? Game.Cam.transform.rotation : Quaternion.Euler(Cfg.TopDownPitch, 0f, 0f);
            for (int i = 0; i < shots.Length; i++)
            {
                EnemyShot s = shots[i];
                if (!s.active) continue;
                s.life -= dt;
                if (s.life <= 0f) { s.active = false; s.tr.gameObject.SetActive(false); continue; }
                s.pos += s.dir * 5.6f * dt;
                s.tr.position = s.pos;
                s.tr.rotation = camRot;
                float dx = pp.x - s.pos.x, dz = pp.z - s.pos.z;
                if (dx * dx + dz * dz < 0.62f * 0.62f)
                {
                    Player.TakeHit(s.pos);
                    s.active = false; s.tr.gameObject.SetActive(false);
                }
            }
        }

        // ---- Public Combat Queries
        public bool FindNearest(Vector3 from, float maxRange, out Vector3 outPos)
        {
            outPos = Vector3.zero;
            float best = maxRange * maxRange;
            bool found = false;
            for (int i = 0; i < zs.Count; i++)
            {
                Z z = zs[i];
                if (z.burning) continue;
                float dx = z.pos.x - from.x, dz = z.pos.z - from.z;
                float d2 = dx * dx + dz * dz;
                if (d2 < best) { best = d2; outPos = z.pos; found = true; }
            }
            return found;
        }

        public int CopyAlivePositions(Vector3[] buffer)
        {
            if (buffer == null) return 0;
            int n = 0;
            for (int i = 0; i < zs.Count && n < buffer.Length; i++)
                if (!zs[i].burning) buffer[n++] = zs[i].pos;
            return n;
        }

        public bool IsZombieNear(Vector3 point, float radius = 0.85f)
        {
            for (int i = 0; i < zs.Count; i++)
            {
                Z z = zs[i];
                if (z.burning) continue;
                float dx = z.pos.x - point.x, dz = z.pos.z - point.z;
                float r = radius + z.radius * 0.5f;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        public bool TryHitAt(Vector3 point, Vector3 playerPos)
        {
            if (Game.State != GameState.Playing) return false;
            Z best = null; float bd = 1.05f;
            for (int i = 0; i < zs.Count; i++)
            {
                Z z = zs[i];
                if (z.burning) continue;
                float dd = Vector2.Distance(new Vector2(z.pos.x, z.pos.z), new Vector2(point.x, point.z));
                if (dd < bd) { bd = dd; best = z; }
            }
            if (best == null) return false;
            if (Vector2.Distance(new Vector2(best.pos.x, best.pos.z), new Vector2(playerPos.x, playerPos.z)) > Cfg.Reach + 0.65f) return false;
            DamageZ(best, playerPos, Game.Player.SelectedTool == (int)Tool.Axe ? 2 : 1, 5f);
            return true;
        }

        public int DamageInRadius(Vector3 center, float radius, int dmg, float knock, List<Vector3> hitPositions)
        {
            int n = 0;
            for (int i = zs.Count - 1; i >= 0; i--)
            {
                Z z = zs[i];
                if (z.burning) continue;
                float r = radius + z.radius;
                float dx = z.pos.x - center.x, dz = z.pos.z - center.z;
                if (dx * dx + dz * dz > r * r) continue;
                if (hitPositions != null) hitPositions.Add(z.pos);
                if (dmg > 0) DamageZ(z, center, dmg, knock);
                n++;
            }
            return n;
        }

        public int ChainDamage(Vector3 startPos, float jumpRadius, int maxTargets, int dmg, List<Vector3> hitPositions)
        {
            var picked = new List<Z>(maxTargets);
            Vector3 cur = startPos;
            float r2 = jumpRadius * jumpRadius;
            for (int step = 0; step < maxTargets; step++)
            {
                Z best = null; float bd = step == 0 ? 4.0f : r2;
                for (int i = 0; i < zs.Count; i++)
                {
                    Z z = zs[i];
                    if (z.burning || picked.Contains(z)) continue;
                    float dx = z.pos.x - cur.x, dz = z.pos.z - cur.z;
                    float d2 = dx * dx + dz * dz;
                    if (d2 < bd) { bd = d2; best = z; }
                }
                if (best == null) break;
                picked.Add(best);
                cur = best.pos;
            }
            for (int i = 0; i < picked.Count; i++)
            {
                if (hitPositions != null) hitPositions.Add(picked[i].pos);
                DamageZ(picked[i], cur, dmg, 3.2f);
            }
            return picked.Count;
        }

        public int CleaveHits(Vector3 origin, Vector3 facing, float range, float arcDeg, int damage, List<Vector3> hitPositions)
        {
            hitPositions.Clear();
            if (Game.State != GameState.Playing) return 0;
            Vector3 f = facing; f.y = 0f;
            if (f.sqrMagnitude < 0.0001f) f = Vector3.forward; else f.Normalize();
            float half = arcDeg * 0.5f;
            int count = 0;
            for (int i = zs.Count - 1; i >= 0; i--)
            {
                Z z = zs[i];
                if (z.burning) continue;
                float dx = z.pos.x - origin.x, dz = z.pos.z - origin.z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d > range + z.radius * 0.65f) continue;
                Vector3 to = d > 0.0001f ? new Vector3(dx / d, 0f, dz / d) : f;
                if (Vector3.Angle(f, to) > half) continue;
                hitPositions.Add(z.pos);
                DamageZ(z, origin, damage, 6.8f);
                count++;
            }
            return count;
        }

        void DamageZ(Z z, Vector3 from, int dmg, float knock)
        {
            if (z == null || z.burning) return;
            z.hp -= dmg;
            z.hurtT = 0.18f;
            Vector3 kb = new Vector3(z.pos.x - from.x, 0f, z.pos.z - from.z);
            kb = kb.sqrMagnitude > 0.0001f ? kb.normalized * (knock * (1f - z.kbResist)) : Vector3.forward * knock;
            z.knockVel = kb;
            z.knockT = 0.20f;
            PixelVfxSystem.Play(VfxKind.HitSpark, z.pos + Vector3.up * 0.8f, new Color(1f, 0.86f, 0.46f, 1f), 1.25f, 0.24f);
            if (z.hp <= 0)
            {
                Game.Stats.killed++;
                bool isArena = Game.Run != null && Game.Run.Active;
                if (!isArena) Game.Toast(Loc.T("t_rot_kill"));
                else Game.Run.OnEnemyKilled(z.pos, z.xpVal, z.goldVal, z.elite, z.kind == EnemyKind.Boss);
                if (Game.Juice != null) Game.Juice.SpawnDecal(z.pos, DecalKind.RotSplat, z.kind == EnemyKind.Boss ? 2.6f : z.elite ? 1.55f : 1.05f);
                PixelVfxSystem.Play(VfxKind.RotPop, z.pos + Vector3.up * 0.65f, z.kind == EnemyKind.Boss ? Cfg.Hex("e488ff") : Color.white, z.kind == EnemyKind.Boss ? 2.8f : 1.45f, 0.44f);
                Particles.Emit(z.pos + Vector3.up * 0.6f, H("b272f4"), z.kind == EnemyKind.Boss ? 22 : 9, 2.4f, 0.5f, 0.1f, 6f, 2.6f);
                Destroy(z.root.gameObject);
                zs.Remove(z);
            }
        }

        /// <summary>Draws slim crisp pixel HP bars above damaged Elites & Golems in virtual 1920x1080 GUI space.</summary>
        public void DrawEnemyHpBars(GameBootstrap g)
        {
            if (g == null || g.Cam == null) return;
            float s = Screen.height / 1080f;
            for (int i = 0; i < zs.Count; i++)
            {
                Z z = zs[i];
                if (z.burning || z.kind == EnemyKind.Boss) continue;
                if (!z.elite && z.kind != EnemyKind.Golem && z.hp >= z.maxHp) continue;
                if (z.hp >= z.maxHp && !z.elite) continue;
                Vector3 vp = g.Cam.WorldToViewportPoint(z.pos + Vector3.up * (z.elite ? 2.2f : 1.75f));
                if (vp.z < 0f || vp.x < 0.02f || vp.x > 0.98f || vp.y < 0.05f || vp.y > 0.95f) continue;
                float sx = (g.ViewRect.x + vp.x * g.ViewRect.width) / s;
                float sy = (Screen.height - (g.ViewRect.y + vp.y * g.ViewRect.height)) / s;
                float bw = z.elite ? 74f : 52f;
                float bh = z.elite ? 10f : 7f;
                float f = z.maxHp > 0 ? Mathf.Clamp01((float)z.hp / z.maxHp) : 0f;
                Rect r = new Rect(sx - bw * 0.5f, sy - bh * 0.5f, bw, bh);
                PixelUiKit.RectFill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), PixelUiKit.DarkOuter);
                PixelUiKit.RectFill(r, new Color(0.14f, 0.05f, 0.08f, 0.92f));
                PixelUiKit.RectFill(new Rect(r.x, r.y, r.width * f, r.height), z.elite ? Cfg.Hex("ffba38") : Cfg.Hex("f04658"));
            }
        }

        static Texture2D MakeSporeTex()
        {
            const int s = 12;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    Color col = d < 2.3f ? Cfg.Hex("d8ff98") : d < 4.5f ? Cfg.Hex("86f048") : d < 5.6f ? Cfg.Hex("1b1828") : Color.clear;
                    t.SetPixel(x, y, col);
                }
            t.Apply();
            return t;
        }
    }
}
