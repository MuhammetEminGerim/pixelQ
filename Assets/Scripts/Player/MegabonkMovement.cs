using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    public enum HeroAnimPose : byte { Idle, Run, JumpUp, AirApex, Fall, Land, Slide, SlamDive, Hurt, Slash }

    /// <summary>Megabonk Source-engine-style physics: Jump/Double-Jump, Power Slide, Slide-Hop Momentum, Ramp Launches & Air Bonk Slam!</summary>
    public class MegabonkMovement
    {
        GameBootstrap g;
        PlayerController p;

        public Vector3 HorizVel { get; private set; }
        public float HeightY { get; private set; }
        public float VelY { get; private set; }
        public bool Grounded { get; private set; }
        public bool Sliding { get; private set; }
        public bool Slamming { get; private set; }
        public int JumpsLeft { get; private set; }
        public int MaxJumps { get { return HeroCatalog.Current.dashCharges >= 2 ? 3 : 2; } }
        public int HopChain { get; private set; }
        public float Speed { get { return new Vector2(HorizVel.x, HorizVel.z).magnitude; } }
        public float LandSquashT { get; private set; }
        public bool IsAirborneClear { get { return HeightY > 0.70f; } }

        float coyoteT;
        float jumpBufT;
        float slideTimer;
        float slideCd;
        float hopWindowT;
        float rampLaunchCd;
        float sparkT;
        float slamStartH;
        float curGroundH;

        const float Gravity = 27.5f;
        const float JumpVel = 10.6f;
        const float DoubleJumpVel = 9.8f;
        const float MaxMomentum = 17.5f;

        readonly List<Vector3> slamScratch = new List<Vector3>(20);

        public void Init(GameBootstrap game, PlayerController player)
        {
            g = game;
            p = player;
            Reset();
        }

        public void Reset()
        {
            HorizVel = Vector3.zero;
            HeightY = 0f;
            VelY = 0f;
            curGroundH = 0f;
            Grounded = true;
            Sliding = false;
            Slamming = false;
            JumpsLeft = MaxJumps;
            HopChain = 0;
            coyoteT = jumpBufT = slideTimer = slideCd = hopWindowT = rampLaunchCd = LandSquashT = 0f;
        }

        public void Tick(float dt, Vector2 rawInput, Vector3 wishDir)
        {
            if (g == null || p == null) return;
            float runMul = g.Run != null && g.Run.Active ? g.Run.MoveSpeedMul : 1f;
            float baseRunSpd = 6.2f * runMul;

            if (coyoteT > 0f) coyoteT -= dt;
            if (jumpBufT > 0f) jumpBufT -= dt;
            if (slideCd > 0f) slideCd -= dt;
            if (hopWindowT > 0f) { hopWindowT -= dt; if (hopWindowT <= 0f) HopChain = 0; }
            if (rampLaunchCd > 0f) rampLaunchCd -= dt;
            if (LandSquashT > 0f) LandSquashT -= dt;

            // 1. Sample Jump Ramp elevation under player
            float rampH = 0f;
            Vector3 rampDir = Vector3.forward;
            bool atLip = false;
            bool onRamp = g.Ramps != null && g.Ramps.SampleRamp(p.Pos, out rampH, out rampDir, out atLip);
            curGroundH = onRamp ? rampH : 0f;

            // 2. Read Jump / Slide / Ground Slam inputs
            if (Input.GetKeyDown(KeyCode.Space)) jumpBufT = 0.14f;
            bool wantSlide = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.LeftControl);
            bool slamTrigger = !Grounded && !Slamming && HeightY > 0.72f
                && (Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.C) || (g.IsMegabonkTps && Input.GetMouseButtonDown(1)));

            if (slamTrigger) StartGroundSlam();

            // 3. Power Slide logic on ground
            if (Grounded && wantSlide && !Sliding && slideCd <= 0f && (Speed > 3.2f || wishDir.sqrMagnitude > 0.01f))
            {
                Sliding = true;
                slideTimer = 0.62f;
                Vector3 sDir = Speed > 1.5f ? HorizVel.normalized : (wishDir.sqrMagnitude > 0.01f ? wishDir : Quaternion.Euler(0f, p.Yaw, 0f) * Vector3.forward);
                float boosted = Mathf.Clamp(Mathf.Max(Speed, baseRunSpd) + 3.4f, baseRunSpd + 2.4f, MaxMomentum);
                HorizVel = sDir * boosted;
                hopWindowT = 1.6f;
                g.Sfx("dash_whoosh", 0.55f);
                PixelVfxSystem.Play(VfxKind.DashBurst, p.Pos + Vector3.up * 0.25f, Cfg.Hex("72f2ff"), 1.25f, 0.25f);
            }
            if (Sliding)
            {
                slideTimer -= dt;
                sparkT -= dt;
                if (sparkT <= 0f)
                {
                    sparkT = 0.045f;
                    Particles.Emit(p.Pos + Vector3.up * 0.08f, Cfg.Hex("ffd868"), 2, 1.4f, 0.28f, 0.07f, 2f, 1.5f);
                }
                // Mild steering while sliding
                if (wishDir.sqrMagnitude > 0.01f)
                    HorizVel = Vector3.RotateTowards(HorizVel, wishDir * Speed, 2.2f * dt, 0f);
                HorizVel = Vector3.MoveTowards(HorizVel, Vector3.zero, 4.4f * dt);
                if (!wantSlide || slideTimer <= 0f || Speed < 2.2f || !Grounded)
                {
                    Sliding = false;
                    slideCd = 0.22f;
                }
            }

            // 4. Horizontal acceleration (Grounded vs Source-engine Air Strafe!)
            if (!Sliding && !Slamming)
            {
                if (Grounded)
                {
                    if (wishDir.sqrMagnitude > 0.01f)
                    {
                        float targetSpd = Mathf.Max(baseRunSpd, Speed - dt * 3.8f);
                        Vector3 targetVel = wishDir * targetSpd;
                        HorizVel = Vector3.MoveTowards(HorizVel, targetVel, (Speed > baseRunSpd ? 16f : 38f) * dt);
                    }
                    else
                    {
                        HorizVel = Vector3.MoveTowards(HorizVel, Vector3.zero, 28f * dt);
                    }
                }
                else
                {
                    // Source-style air strafing: turning while holding movement builds/preserves high speed!
                    if (wishDir.sqrMagnitude > 0.01f)
                    {
                        float curSpd = Speed;
                        float align = curSpd > 0.2f ? Vector3.Dot(HorizVel / curSpd, wishDir) : 0f;
                        if (Mathf.Abs(align) < 0.72f && curSpd > baseRunSpd * 0.8f)
                        {
                            // Classic air-strafe curve boost!
                            float newSpd = Mathf.Min(MaxMomentum, curSpd + 3.2f * dt);
                            HorizVel = Vector3.RotateTowards(HorizVel, wishDir * newSpd, 4.6f * dt, 0f);
                            HorizVel = HorizVel.normalized * newSpd;
                        }
                        else
                        {
                            Vector3 add = wishDir * (14.5f * dt);
                            Vector3 next = HorizVel + add;
                            float cap = Mathf.Max(baseRunSpd, curSpd);
                            if (next.magnitude > cap) next = next.normalized * cap;
                            HorizVel = next;
                        }
                    }
                }
            }

            // 5. Jump & Slide-Hop Execution
            if (jumpBufT > 0f)
            {
                bool canGroundJump = Grounded || coyoteT > 0f;
                if (canGroundJump)
                {
                    bool wasSlide = Sliding;
                    PerformJump(JumpVel, wasSlide, onRamp, rampDir);
                }
                else if (JumpsLeft > 0)
                {
                    PerformJump(DoubleJumpVel, false, false, Vector3.forward);
                }
            }

            // 6. Auto Super-Launch off Ramp Lip at speed!
            if (onRamp && atLip && Grounded && Speed > 5.4f && rampLaunchCd <= 0f && Vector3.Dot(HorizVel.normalized, rampDir) > 0.45f)
            {
                TriggerRampLaunch(rampDir);
            }

            // 7. Vertical Gravity & Ground Landing
            if (!Grounded)
            {
                VelY -= Gravity * dt;
                HeightY += VelY * dt;
                if (HeightY <= curGroundH)
                {
                    HeightY = curGroundH;
                    bool wasSlam = Slamming;
                    float impactSpd = -VelY;
                    VelY = 0f;
                    Grounded = true;
                    Slamming = false;
                    JumpsLeft = MaxJumps;
                    LandSquashT = 0.14f;
                    if (wasSlam) CompleteGroundSlam();
                    else if (impactSpd > 6.5f)
                    {
                        Particles.Emit(p.Pos + Vector3.up * 0.06f, Cfg.Hex("d4c094"), 6, 1.8f, 0.3f, 0.07f, 2f, 1.4f);
                        g.Sfx("place", 0.35f);
                    }
                }
            }
            else
            {
                HeightY = Mathf.Lerp(HeightY, curGroundH, Mathf.Clamp01(dt * 24f));
                coyoteT = 0.12f;
                JumpsLeft = MaxJumps;
            }

            // 8. Apply Horizontal Motion with Safe World Collision
            Vector3 move = HorizVel * dt;
            if (move.sqrMagnitude > 0.000001f)
            {
                Vector3 prev = p.Pos;
                p.MoveBy(move);
                // Damp velocity if blocked by water/border
                if ((p.Pos - prev).sqrMagnitude < move.sqrMagnitude * 0.15f)
                    HorizVel *= 0.45f;
            }
        }

        void PerformJump(float vy, bool slideHop, bool onRamp, Vector3 rampDir)
        {
            jumpBufT = 0f;
            bool firstJump = Grounded || coyoteT > 0f;
            Grounded = false;
            coyoteT = 0f;
            Sliding = false;
            Slamming = false;
            JumpsLeft = firstJump ? (MaxJumps - 1) : Mathf.Max(0, JumpsLeft - 1);
            VelY = onRamp ? (vy + 3.2f) : vy;

            if (slideHop)
            {
                HopChain = Mathf.Min(9, HopChain + 1);
                hopWindowT = 2.4f;
                float boostSpd = Mathf.Min(MaxMomentum, Speed + 1.85f);
                if (Speed > 0.2f) HorizVel = HorizVel.normalized * boostSpd;
                PixelVfxSystem.Play(VfxKind.DashBurst, p.Pos + Vector3.up * 0.2f, Cfg.Hex("ffda48"), 1.55f, 0.28f);
                g.Sfx("dash_whoosh", 0.72f);
                if (g.Combat != null && g.Combat.Numbers != null && HopChain >= 2)
                    g.Combat.Numbers.Spawn(p.Pos + Vector3.up * 0.4f, "HOP x" + HopChain + "!", Cfg.Hex("5ce8ff"), false);
            }
            else if (onRamp)
            {
                TriggerRampLaunch(rampDir);
            }
            else
            {
                PixelVfxSystem.Play(VfxKind.DashBurst, p.Pos + Vector3.up * (HeightY + 0.15f), new Color(0.85f, 0.96f, 1f, 0.9f), firstJump ? 1.05f : 1.35f, 0.24f);
                if (g.Audio != null) g.Audio.SfxPitched("dash_whoosh", 0.48f, firstJump ? 1.05f : 1.32f);
            }
        }

        void TriggerRampLaunch(Vector3 rampDir)
        {
            rampLaunchCd = 0.45f;
            Grounded = false;
            Sliding = false;
            VelY = 13.6f;
            float sp = Mathf.Min(MaxMomentum, Mathf.Max(Speed, 8.5f) + 3.6f);
            HorizVel = rampDir * sp;
            HopChain = Mathf.Min(9, HopChain + 1);
            hopWindowT = 2.8f;
            PixelVfxSystem.Play(VfxKind.DashBurst, p.Pos + Vector3.up * (HeightY + 0.2f), Cfg.Hex("6cf4ff"), 1.9f, 0.34f);
            g.Sfx("dash_whoosh", 0.85f);
            if (g.Combat != null && g.Combat.Numbers != null)
                g.Combat.Numbers.Spawn(p.Pos + Vector3.up * (HeightY + 0.5f), "LAUNCH!", Cfg.Hex("6cf4ff"), true);
        }

        public void StartGroundSlam()
        {
            if (Grounded || Slamming) return;
            Slamming = true;
            Sliding = false;
            slamStartH = HeightY;
            VelY = -28f;
            HorizVel *= 0.35f;
            g.Sfx("dash_whoosh", 0.8f);
        }

        void CompleteGroundSlam()
        {
            float dropBonus = Mathf.Clamp(slamStartH, 1f, 6f);
            float rad = 4.2f + dropBonus * 0.35f;
            int raw = Mathf.RoundToInt(7 + dropBonus * 3.5f);
            bool crit = false;
            int dmg = g.Run != null ? g.Run.ComputeHitDamage(raw, out crit) : raw;
            slamScratch.Clear();
            int n = g.Zombies != null ? g.Zombies.DamageInRadius(p.Pos, rad, dmg, 13.5f, slamScratch) : 0;
            if (g.Run != null && n > 0) g.Run.RecordWeaponDamage(WeaponId.Sunblade, dmg * n);
            if (g.Arena != null) g.Arena.SmashInRadius(p.Pos, rad);

            PixelVfxSystem.PlayClip("arcane/mana-burst", p.Pos + Vector3.up * 0.45f, Cfg.Hex("ffba42"), 3.4f, 0.44f);
            PixelVfxSystem.PlayClip("fire/meteor", p.Pos + Vector3.up * 0.4f, Color.white, 2.6f, 0.42f);
            if (g.Juice != null) g.Juice.SpawnDecal(p.Pos, DecalKind.Scorch, rad * 0.72f);
            Particles.Emit(p.Pos + Vector3.up * 0.2f, Cfg.Hex("ffca48"), 18, 4.6f, 0.48f, 0.11f, 6f, 3.2f);
            g.Sfx("crit_hit", 0.95f);
            g.Sfx("fireball", 0.7f);
            if (g.Combat != null)
            {
                g.Combat.AddTrauma(0.68f);
                if (n > 0) g.Combat.TriggerHitStop();
                if (g.Combat.Numbers != null)
                {
                    g.Combat.Numbers.Spawn(p.Pos + Vector3.up * 0.8f, "MEGABONK!", Cfg.Hex("ffca3a"), true);
                    for (int i = 0; i < slamScratch.Count; i++)
                        g.Combat.Numbers.Spawn(slamScratch[i], dmg + "!", Cfg.Hex("ff9842"), true);
                }
            }
        }

        public HeroAnimPose CurrentPose(bool hurt, bool swinging)
        {
            if (hurt) return HeroAnimPose.Hurt;
            if (Slamming) return HeroAnimPose.SlamDive;
            if (swinging) return HeroAnimPose.Slash;
            if (Sliding) return HeroAnimPose.Slide;
            if (!Grounded)
            {
                if (VelY > 3.2f) return HeroAnimPose.JumpUp;
                if (VelY < -3.2f) return HeroAnimPose.Fall;
                return HeroAnimPose.AirApex;
            }
            if (LandSquashT > 0f) return HeroAnimPose.Land;
            if (Speed > 0.65f) return HeroAnimPose.Run;
            return HeroAnimPose.Idle;
        }
    }
}
