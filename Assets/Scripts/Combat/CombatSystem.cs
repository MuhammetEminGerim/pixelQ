using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    /// <summary>TASK-02: Hades/Brotato tarzi savas hissi — Dash, Cleave Arc, Hit-Stop, Micro-Shake, Knockback.</summary>
    public class CombatSystem : MonoBehaviour
    {
        public GameBootstrap Game;
        public PlayerController Player;
        public ZombieSystem Zombies;
        public WorldGrid Grid;
        public DamageNumbers Numbers;

        // Dash (supports Hades-style multi-charge dash!)
        public float DashCooldown { get; private set; }
        public int DashCharges { get; private set; }
        public int MaxDashCharges { get { return (Game != null && Game.Run != null && Game.Run.Active) ? Game.Run.MaxDashCharges : 1; } }
        public float DashReady01
        {
            get
            {
                if (DashCharges >= MaxDashCharges) return 1f;
                float cd = Cfg.DashCooldown * (Game != null && Game.Run != null && Game.Run.Active ? Game.Run.DashCdMul : 1f);
                return 1f - Mathf.Clamp01(DashCooldown / Mathf.Max(0.2f, cd));
            }
        }
        public bool Dashing { get { return dashing; } }
        bool dashing;
        float dashTimer;
        float dashDustT;
        float dashPuffT;
        Vector3 dashDir;

        // Hades-style dash afterimage ghosts
        class DashGhost { public GameObject go; public Renderer r; public float life; public bool flip; }
        readonly DashGhost[] ghosts = new DashGhost[5];
        float ghostCd;

        // Cleave / combo
        public int ComboCount { get { return comboCount; } }
        int comboCount;
        float comboTimer;
        float swingCd;

        // Juice
        public float HitStop;
        public Vector3 ShakeOffset;
        float trauma;

        readonly List<Vector3> hitScratch = new List<Vector3>(8);

        static Color H(string s) { return Cfg.Hex(s); }

        public void Init(GameBootstrap g, PlayerController p, ZombieSystem z, WorldGrid grid)
        {
            Game = g;
            Player = p;
            Zombies = z;
            Grid = grid;
            Numbers = new GameObject("DamageNumbers").AddComponent<DamageNumbers>();
            for (int i = 0; i < ghosts.Length; i++)
            {
                GameObject go = PixelSprites.CreateCard("DashGhost_" + i, transform, PixelSprites.Player, 1, 1, 4, 3, 1.50f, 1.50f, false, false, 1f, false);
                Renderer r = go.transform.Find("Sprite").GetComponent<Renderer>();
                go.SetActive(false);
                ghosts[i] = new DashGhost { go = go, r = r };
            }
            DashCharges = 1;
        }

        public void ResetDashForRun()
        {
            DashCharges = MaxDashCharges;
            DashCooldown = 0f;
            dashing = false;
        }

        // ------------------------------------------------------------------ dash
        public bool TryDash(Vector3 dir)
        {
            if (Game.State != GameState.Playing || DashCharges <= 0 || dashing) return false;
            Vector3 d = dir;
            d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) d = Quaternion.Euler(0f, Player.Yaw, 0f) * Vector3.forward;
            d.Normalize();
            dashDir = d;
            dashing = true;
            dashTimer = Cfg.DashDuration;
            DashCharges = Mathf.Max(0, DashCharges - 1);
            if (DashCooldown <= 0f)
                DashCooldown = Cfg.DashCooldown * (Game.Run != null && Game.Run.Active ? Game.Run.DashCdMul : 1f);
            dashDustT = 0f;
            dashPuffT = 0.05f;
            Player.Invuln = Mathf.Max(Player.Invuln, Cfg.DashInvuln);
            Player.Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            AddTrauma(0.12f);
            Game.Sfx("dash_whoosh", 0.65f);
            PixelVfxSystem.Play(VfxKind.DashBurst, Player.Pos + Vector3.up * 0.55f, new Color(0.86f, 0.98f, 1f, 1f), 1.55f, 0.34f);
            if (Game.Run != null && Game.Run.Active && Game.Run.DashBombLv > 0 && Game.Weapons != null)
                Game.Weapons.TriggerDashBomb(Player.Pos, Game.Run.DashBombLv);
            return true;
        }

        // ------------------------------------------------------------------ cleave
        public int CleaveAttack(Vector3 targetPos)
        {
            if (Game.State != GameState.Playing || swingCd > 0f) return 0;
            bool arena = Game.Run != null && Game.Run.Active;
            float spdMul = arena ? Mathf.Max(0.5f, Game.Run.AttackSpeedMul) : 1f;
            swingCd = Cfg.SwingCd / spdMul;

            Vector3 facing = targetPos - new Vector3(Player.Pos.x, 0f, Player.Pos.z);
            if (facing.sqrMagnitude < 0.02f) facing = Quaternion.Euler(0f, Player.Yaw, 0f) * Vector3.forward;
            facing.y = 0f;
            facing.Normalize();
            Player.Yaw = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;

            if (comboTimer <= 0f) comboCount = 0;
            comboCount++;
            if (comboCount > 3) comboCount = 1;
            comboTimer = Cfg.ComboWindow;
            bool crit = comboCount == 3;

            int baseDmg = arena ? (2 + Game.Run.WeaponLv[(int)WeaponId.Sunblade]) : (Player.SelectedTool == (int)Tool.Axe ? 2 : 1);
            int dmg;
            if (arena)
            {
                bool rCrit;
                dmg = Game.Run.ComputeHitDamage(baseDmg + (crit ? 1 : 0), out rCrit);
                crit = crit || rCrit;
            }
            else dmg = baseDmg + (crit ? 1 : 0);

            bool evolved = arena && Game.Run.IsWeaponEvolved(WeaponId.Sunblade);
            float range = Cfg.CleaveRange * (arena ? Game.Run.CleaveRangeMul : 1f) * (evolved ? 1.38f : 1f);
            float arc = evolved ? 360f : Cfg.CleaveArc;
            hitScratch.Clear();
            int n = Zombies.CleaveHits(Player.Pos, facing, range, arc, dmg, hitScratch);
            if (arena && n > 0) Game.Run.RecordWeaponDamage(WeaponId.Sunblade, dmg * n);
            if (arena && Game.Arena != null) Game.Arena.SmashInRadius(Player.Pos + facing * 1.15f, range * 0.72f);

            for (int i = 0; i < hitScratch.Count; i++)
                Numbers.Spawn(hitScratch[i], crit ? dmg.ToString() + "!" : dmg.ToString(), evolved ? H("ff7858") : (crit ? H("ffd23c") : Color.white), crit);

            Player.TriggerSwing(facing);
            if (evolved) PixelVfxSystem.PlayClip("melee/spin-slash", Player.Pos + Vector3.up * 0.65f, H("ff8848"), 3.1f, 0.30f, comboCount % 2 == 0);
            else SpawnSlash(facing, crit, comboCount);
            if (arena && Game.Weapons != null) Game.Weapons.FireSwordWave(Player.Pos, facing, Game.Run.WeaponLv[(int)WeaponId.Sunblade]);
            if (n > 0) TriggerHitStop();
            AddTrauma(crit || evolved ? 0.48f : 0.22f);
            if (n > 0) Game.Sfx(crit ? "crit_hit" : "hit", 0.85f);
            return n;
        }

        void SpawnSlash(Vector3 facing, bool crit, int combo)
        {
            bool flip = combo % 2 == 0;
            float yaw = Game.Cam != null ? Game.Cam.transform.eulerAngles.y : 45f;
            Vector3 camF = Game.Cam != null ? Game.Cam.transform.forward : Vector3.forward;
            camF.y = 0f;
            if (camF.sqrMagnitude > 0.001f) camF.Normalize();
            PixelVfxSystem.PlaySlash(Player.Pos + facing * 0.38f - camF * 0.22f + Vector3.up * 0.72f, yaw, flip, crit);
        }

        // ------------------------------------------------------------------ juice
        public void TriggerHitStop() { HitStop = Cfg.HitStopTime; }
        public void AddTrauma(float t) { trauma = Mathf.Min(1f, trauma + t); }

        // ------------------------------------------------------------------ döngü
        public void Tick(float dt)
        {
            if (Game.State != GameState.Playing) return;

            if (DashCharges < MaxDashCharges)
            {
                DashCooldown -= dt;
                if (DashCooldown <= 0f)
                {
                    DashCharges = Mathf.Min(MaxDashCharges, DashCharges + 1);
                    if (DashCharges < MaxDashCharges)
                        DashCooldown = Cfg.DashCooldown * (Game.Run != null && Game.Run.Active ? Game.Run.DashCdMul : 1f);
                    else DashCooldown = 0f;
                }
            }
            if (swingCd > 0f) swingCd -= dt;
            if (comboTimer > 0f)
            {
                comboTimer -= dt;
                if (comboTimer <= 0f) comboCount = 0;
            }

            if (dashing)
            {
                dashTimer -= dt;
                Player.MoveBy(dashDir * Cfg.DashSpeed * dt);
                dashDustT -= dt;
                if (dashDustT <= 0f)
                {
                    dashDustT = 0.028f;
                    Particles.Emit(Player.Pos + Vector3.up * 0.05f, H("cdbf9a"), 1, 0.5f, 0.28f, 0.06f, 0.4f, 1.6f);
                }
                dashPuffT -= dt;
                if (dashPuffT <= 0f)
                {
                    dashPuffT = 0.05f;
                    PixelVfxSystem.Play(VfxKind.DashBurst, Player.Pos + Vector3.up * 0.42f, new Color(1f, 0.94f, 0.78f, 0.95f), 0.86f, 0.27f);
                }
                ghostCd -= dt;
                if (ghostCd <= 0f)
                {
                    ghostCd = 0.036f;
                    SpawnDashGhost(Player.Pos, dashDir.x < -0.05f);
                }
                if (dashTimer <= 0f) dashing = false;
            }
            UpdateDashGhosts(dt);

            trauma = Mathf.Max(0f, trauma - dt * 3.2f);
            float sh = Settings.screenShake ? trauma * trauma : 0f;
            ShakeOffset = new Vector3(
                (Mathf.PerlinNoise(Time.time * 42f, 3.1f) - 0.5f) * 2f * sh * 0.16f,
                (Mathf.PerlinNoise(7.7f, Time.time * 42f) - 0.5f) * 2f * sh * 0.1f,
                0f);

            if (Numbers != null) Numbers.Tick(dt);
        }

        void SpawnDashGhost(Vector3 p, bool flip)
        {
            DashGhost slot = null;
            for (int i = 0; i < ghosts.Length; i++) if (ghosts[i].life <= 0f) { slot = ghosts[i]; break; }
            if (slot == null) slot = ghosts[0];
            slot.life = 0.20f;
            slot.flip = flip;
            slot.go.transform.position = p;
            slot.go.SetActive(true);
            PixelSprites.SetCell(slot.r, 1, 1, 4, 3, flip, new Color(0.45f, 0.92f, 1f, 0.55f), new Color(0.25f, 0.55f, 0.7f, 0f));
        }

        void UpdateDashGhosts(float dt)
        {
            for (int i = 0; i < ghosts.Length; i++)
            {
                DashGhost gh = ghosts[i];
                if (gh == null || gh.life <= 0f) continue;
                gh.life -= dt;
                if (gh.life <= 0f) { gh.go.SetActive(false); continue; }
                float a = Mathf.Clamp01(gh.life / 0.20f) * 0.52f;
                PixelSprites.SetCell(gh.r, 1, 1, 4, 3, gh.flip, new Color(0.45f, 0.92f, 1f, a), new Color(0.2f * a, 0.5f * a, 0.7f * a, 0f));
            }
        }
    }
}
