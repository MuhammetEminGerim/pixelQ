using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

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

        // Dash
        public float DashCooldown { get; private set; }
        public float DashReady01 { get { return 1f - Mathf.Clamp01(DashCooldown / Cfg.DashCooldown); } }
        public bool Dashing { get { return dashing; } }
        bool dashing;
        float dashTimer;
        float dashDustT;
        Vector3 dashDir;

        // Cleave / combo
        public int ComboCount { get { return comboCount; } }
        int comboCount;
        float comboTimer;
        float swingCd;

        // Juice
        public float HitStop;
        public Vector3 ShakeOffset;
        float trauma;

        // Slash görseli (FilizSkySprite billboard)
        GameObject slashGo;
        Material slashMat;
        float slashTimer;
        float slashYaw;
        float slashFlip;
        bool slashCrit;

        readonly List<Vector3> hitScratch = new List<Vector3>(8);

        static Color H(string s) { return Cfg.Hex(s); }

        public void Init(GameBootstrap g, PlayerController p, ZombieSystem z, WorldGrid grid)
        {
            Game = g;
            Player = p;
            Zombies = z;
            Grid = grid;
            Numbers = new GameObject("DamageNumbers").AddComponent<DamageNumbers>();
            BuildSlash();
        }

        // ------------------------------------------------------------------ slash görseli
        void BuildSlash()
        {
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false)
            {
                name = "SlashTex",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color[16 * 16];
            float half = Mathf.Deg2Rad * (Cfg.CleaveArc * 0.5f);
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    float lx = x - 7.5f;
                    float ly = y + 0.5f;
                    float r = Mathf.Sqrt(lx * lx + ly * ly);
                    float ang = Mathf.Atan2(lx, ly);
                    float a = 0f;
                    if (r >= 4.5f && r <= 8.5f && Mathf.Abs(ang) <= half) a = 1f;
                    else if (r >= 3.2f && r <= 4.5f && Mathf.Abs(ang) <= half * 0.85f) a = 0.5f;
                    px[y * 16 + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();

            slashMat = new Material(Resources.Load<Shader>("Shaders/FilizSkySprite")) { name = "SlashArc" };
            slashMat.SetTexture("_MainTex", tex);

            var m = new Mesh { name = "SlashQuad" };
            m.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
            m.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateBounds();
            m.RecalculateNormals();

            slashGo = new GameObject("SlashArc");
            slashGo.transform.SetParent(transform, false);
            var mf = slashGo.AddComponent<MeshFilter>();
            mf.sharedMesh = m;
            var mr = slashGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = slashMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            slashGo.SetActive(false);
        }

        // ------------------------------------------------------------------ dash
        public bool TryDash(Vector3 dir)
        {
            if (Game.State != GameState.Playing || DashCooldown > 0f || dashing) return false;
            Vector3 d = dir;
            d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) d = Quaternion.Euler(0f, Player.Yaw, 0f) * Vector3.forward;
            d.Normalize();
            dashDir = d;
            dashing = true;
            dashTimer = Cfg.DashDuration;
            DashCooldown = Cfg.DashCooldown;
            dashDustT = 0f;
            Player.Invuln = Mathf.Max(Player.Invuln, Cfg.DashInvuln);
            Player.Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            AddTrauma(0.12f);
            Game.Sfx("place", 0.4f);
            return true;
        }

        // ------------------------------------------------------------------ cleave
        public int CleaveAttack(Vector3 targetPos)
        {
            if (Game.State != GameState.Playing || swingCd > 0f) return 0;
            swingCd = Cfg.SwingCd;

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

            int baseDmg = Player.SelectedTool == (int)Tool.Axe ? 2 : 1;
            int dmg = baseDmg + (crit ? 1 : 0);

            hitScratch.Clear();
            int n = Zombies.CleaveHits(Player.Pos, facing, Cfg.CleaveRange, Cfg.CleaveArc, dmg, hitScratch);

            for (int i = 0; i < hitScratch.Count; i++)
                Numbers.Spawn(hitScratch[i], crit ? dmg.ToString() + "!" : dmg.ToString(), crit ? H("ffd23c") : Color.white);

            SpawnSlash(facing, crit, comboCount);
            TriggerHitStop();
            AddTrauma(crit ? 0.5f : 0.28f);
            if (n > 0) Game.Sfx("hit");
            return n;
        }

        void SpawnSlash(Vector3 facing, bool crit, int combo)
        {
            slashTimer = Cfg.SlashDuration;
            slashCrit = crit;
            slashFlip = (combo % 2 == 0) ? -1f : 1f;
            slashYaw = Game.Cam != null ? Game.Cam.transform.eulerAngles.y : 45f;
            slashGo.SetActive(true);
            slashGo.transform.position = Player.Pos + facing * 0.5f + Vector3.up * 0.55f;
        }

        // ------------------------------------------------------------------ juice
        public void TriggerHitStop() { HitStop = Cfg.HitStopTime; }
        public void AddTrauma(float t) { trauma = Mathf.Min(1f, trauma + t); }

        // ------------------------------------------------------------------ döngü
        public void Tick(float dt)
        {
            if (Game.State != GameState.Playing) return;

            if (DashCooldown > 0f) DashCooldown -= dt;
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
                if (Player.Visual != null) Player.Visual.localScale = new Vector3(0.88f, 1.05f, 1.18f);
                if (dashTimer <= 0f)
                {
                    dashing = false;
                    if (Player.Visual != null) Player.Visual.localScale = Vector3.one;
                }
            }

            if (slashTimer > 0f)
            {
                slashTimer -= dt;
                float k = Mathf.Clamp01(slashTimer / Cfg.SlashDuration); // 1 -> 0
                float grow = 1f - k;
                float sc = 0.45f + 0.55f * Mathf.SmoothStep(0f, 1f, grow);
                float alpha = k * k;
                Color baseCol = slashCrit ? new Color(1f, 0.78f, 0.3f, alpha) : new Color(1f, 0.92f, 0.62f, alpha);
                Color emis = slashCrit ? new Color(0.9f, 0.55f, 0.12f) : new Color(0.75f, 0.62f, 0.35f);
                slashMat.SetColor("_BaseColor", baseCol);
                slashMat.SetColor("_Emission", emis * alpha);
                slashGo.transform.rotation = Quaternion.Euler(0f, slashYaw, Mathf.Lerp(22f, -22f, 1f - k) * slashFlip);
                slashGo.transform.localScale = new Vector3(2.3f * slashFlip * sc, 2.1f * sc, 1f);
                if (slashTimer <= 0f) slashGo.SetActive(false);
            }

            trauma = Mathf.Max(0f, trauma - dt * 3.2f);
            float sh = trauma * trauma;
            ShakeOffset = new Vector3(
                (Mathf.PerlinNoise(Time.time * 42f, 3.1f) - 0.5f) * 2f * sh * 0.16f,
                (Mathf.PerlinNoise(7.7f, Time.time * 42f) - 0.5f) * 2f * sh * 0.1f,
                0f);

            if (Numbers != null) Numbers.Tick(dt);
        }
    }
}
