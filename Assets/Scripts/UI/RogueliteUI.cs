using UnityEngine;

namespace Filiz
{
    /// <summary>Steam-grade Roguelite Title Hub (Hero Select), In-Run HUD, Boss Bar, and 3-Card Mythic Draft.</summary>
    public class RogueliteUI
    {
        GameBootstrap g;
        public bool MetaShopOpen;
        public bool AchievementsOpen;
        public bool SettingsOpen;

        public static readonly string[] WeaponIcons = { "w_sunblade", "w_scythes", "w_lightning", "w_fireball", "w_boomerang", "w_shockwave" };
        public static readonly string[] MetaIcons = { "s_dmg", "s_hp", "s_move", "s_mag", "s_crit", "ic_coin" };

        public bool AnyTitleModalOpen { get { return MetaShopOpen || AchievementsOpen || SettingsOpen; } }

        public void CloseAllTitleModals() { MetaShopOpen = AchievementsOpen = SettingsOpen = false; }

        public void Init(GameBootstrap game) { g = game; PixelUiKit.Ensure(); }

        // ------------------------------------------------------------------ TITLE HUB
        public void DrawTitleHub(GameUI ui, float vw, float vh)
        {
            PixelUiKit.Ensure();
            ui.DrawModalBackdrop(vw, vh, new Color(0.04f, 0.03f, 0.08f, 0.56f));

            // Glowing Title Crest + Subtitle
            ui.DrawLabel(new Rect(0, 34, vw, 118), Loc.T("rl_title"), 108, PixelUiKit.GoldLight, TextAnchor.MiddleCenter, true);
            ui.DrawLabel(new Rect(0, 148, vw, 38), Loc.T("rl_subtitle"), 26, new Color(0.95f, 0.92f, 1f, 0.92f), TextAnchor.MiddleCenter, true);

            // 3-Hero Selector Strip (Filiz / Kıvılcım / Demir)
            ui.DrawLabel(new Rect(0, 204, vw, 32), Loc.T("rl_pick_hero"), 22, Cfg.Hex("ffd878"), TextAnchor.MiddleCenter, true);
            float cw = 396f, ch = 220f, gap = 28f;
            float x0 = (vw - (cw * 3f + gap * 2f)) * 0.5f, y0 = 244f;
            for (int i = 0; i < HeroCatalog.Count; i++)
            {
                HeroDef h = HeroCatalog.All[i];
                bool sel = HeroCatalog.Selected == h.id;
                Rect cr = new Rect(x0 + i * (cw + gap), y0, cw, ch);
                Color rim = sel ? h.accent : new Color(0.36f, 0.34f, 0.48f, 0.95f);
                Color bg = sel ? Color.Lerp(PixelUiKit.PanelInner, h.accent, 0.14f) : PixelUiKit.PanelBg;
                PixelUiKit.BevelPanel(cr, bg, rim, sel ? 4f : 2.5f);
                if (!AnyTitleModalOpen && ui.DrawInvisibleBtn(cr))
                {
                    HeroCatalog.Selected = h.id;
                    if (g.Meta != null && g.Meta.Data != null) { g.Meta.Data.selectedHero = i; if (g.CanSave) g.Meta.Save(); }
                    g.Sfx("click", 0.72f);
                }

                // Portrait frame
                Rect pf = new Rect(cr.x + 18f, cr.y + 18f, 108f, 108f);
                PixelUiKit.BevelPanel(pf, new Color(0.06f, 0.05f, 0.10f, 0.96f), h.accent, 2.5f, false);
                PixelUiKit.DrawIcon(h.iconKey, new Rect(pf.x + 6f, pf.y + 6f, 96f, 96f));

                // Name, Role & Starting Weapon Badge
                ui.DrawLabel(new Rect(cr.x + 138f, cr.y + 16f, cr.width - 154f, 34f), Loc.T(h.nameKey), 26, sel ? h.accent : Color.white, TextAnchor.MiddleLeft, true);
                ui.DrawLabel(new Rect(cr.x + 138f, cr.y + 50f, cr.width - 154f, 26f), Loc.T(h.roleKey), 18, new Color(0.84f, 0.86f, 0.94f, 0.9f), TextAnchor.MiddleLeft);

                Rect wBadge = new Rect(cr.x + 138f, cr.y + 84f, cr.width - 156f, 38f);
                PixelUiKit.RectFill(wBadge, new Color(0f, 0f, 0f, 0.36f));
                PixelUiKit.DrawIcon(WeaponIcons[(int)h.startWeapon], new Rect(wBadge.x + 6f, wBadge.y + 4f, 30f, 30f));
                ui.DrawLabel(new Rect(wBadge.x + 42f, wBadge.y + 2f, wBadge.width - 48f, 34f), Loc.T("c_w_" + WeaponKeySuffix(h.startWeapon)), 17, PixelUiKit.GoldLight, TextAnchor.MiddleLeft, true);

                // Perk Description
                ui.DrawLabelWrap(new Rect(cr.x + 20f, cr.y + 136f, cr.width - 40f, 68f), Loc.T(h.perkKey), 18, new Color(0.92f, 0.94f, 0.98f, 0.92f));
            }

            // Record Strip (Gold Bank + Best Kills + Best Time + Achievements Progress)
            MetaSaveData md = g.Meta != null ? g.Meta.Data : null;
            if (md != null)
            {
                Rect st = new Rect(vw * 0.5f - 440f, 488f, 880f, 54f);
                PixelUiKit.BevelPanel(st, new Color(0.09f, 0.08f, 0.14f, 0.92f), PixelUiKit.GoldDark, 2f, false);
                PixelUiKit.DrawIcon("ic_coin", new Rect(st.x + 20f, st.y + 11f, 32f, 32f));
                ui.DrawLabel(new Rect(st.x + 58f, st.y + 8f, 180f, 38f), Loc.F("rl_bank", md.bankGold), 21, PixelUiKit.GoldLight, TextAnchor.MiddleLeft, true);
                PixelUiKit.DrawIcon("ic_skull", new Rect(st.x + 250f, st.y + 11f, 32f, 32f));
                ui.DrawLabel(new Rect(st.x + 288f, st.y + 8f, 190f, 38f), Loc.F("rl_best_k", md.bestKills), 21, Color.white, TextAnchor.MiddleLeft, true);
                ui.DrawLabel(new Rect(st.x + 485f, st.y + 8f, 190f, 38f), Loc.F("rl_best_t", FormatTime(md.bestTime)), 21, Cfg.Hex("78e4ff"), TextAnchor.MiddleLeft, true);
                int achN = g.Achievements != null ? g.Achievements.UnlockedCount : 0;
                PixelUiKit.DrawIcon("ic_crown", new Rect(st.xMax - 178f, st.y + 11f, 32f, 32f));
                ui.DrawLabel(new Rect(st.xMax - 140f, st.y + 8f, 124f, 38f), achN + "/" + AchievementSystem.Count, 21, Cfg.Hex("ffca3a"), TextAnchor.MiddleLeft, true);
            }

            // Primary START RUN button
            Rect playR = new Rect(vw * 0.5f - 255f, 568f, 510f, 92f);
            PixelUiKit.BevelPanel(playR, new Color(0.86f, 0.52f, 0.14f, 1f), PixelUiKit.GoldLight, 4f);
            if (!AnyTitleModalOpen && ui.DrawInvisibleBtn(playR)) g.StartArenaRun();
            ui.DrawLabel(playR, Loc.T("rl_play"), 40, Cfg.Hex("1a1008"), TextAnchor.MiddleCenter, true);

            // Secondary Row: Permanent Upgrades + Achievements + Settings
            float by = 684f, bh = 64f;
            Rect shopR = new Rect(vw * 0.5f - 432f, by, 356f, bh);
            PixelUiKit.BevelPanel(shopR, new Color(0.18f, 0.13f, 0.28f, 0.96f), Cfg.Hex("b878ff"), 3f, false);
            if (!AnyTitleModalOpen && ui.DrawInvisibleBtn(shopR)) { MetaShopOpen = true; g.Sfx("click", 0.7f); }
            ui.DrawLabel(shopR, Loc.T("rl_meta_btn"), 22, Cfg.Hex("f0d8ff"), TextAnchor.MiddleCenter, true);

            Rect achR = new Rect(vw * 0.5f - 56f, by, 268f, bh);
            PixelUiKit.BevelPanel(achR, new Color(0.18f, 0.15f, 0.10f, 0.96f), PixelUiKit.GoldRim, 3f, false);
            if (!AnyTitleModalOpen && ui.DrawInvisibleBtn(achR)) { AchievementsOpen = true; g.Sfx("click", 0.7f); }
            ui.DrawLabel(achR, Loc.T("ach_btn"), 22, PixelUiKit.GoldLight, TextAnchor.MiddleCenter, true);

            Rect setR = new Rect(vw * 0.5f + 232f, by, 200f, bh);
            PixelUiKit.BevelPanel(setR, PixelUiKit.PanelBg, Cfg.Hex("74a8d8"), 3f, false);
            if (!AnyTitleModalOpen && ui.DrawInvisibleBtn(setR)) { SettingsOpen = true; g.Sfx("click", 0.7f); }
            ui.DrawLabel(setR, Loc.T("set_btn"), 22, Cfg.Hex("d4ecff"), TextAnchor.MiddleCenter, true);

            // Bottom controls hint
            ui.DrawLabel(new Rect(0, vh - 96, vw, 32), Loc.T("rl_ctrl_1"), 20, new Color(1f, 0.96f, 0.88f, 0.82f), TextAnchor.MiddleCenter);
            ui.DrawLabel(new Rect(0, vh - 62, vw, 30), Loc.T("rl_ctrl_2"), 18, new Color(0.82f, 0.85f, 0.92f, 0.72f), TextAnchor.MiddleCenter);

            // Top-right language toggle
            Rect lr = new Rect(vw - 26f - 220f, 24f, 220f, 50f);
            PixelUiKit.BevelPanel(lr, PixelUiKit.PanelBg, PixelUiKit.GoldDark, 2f, false);
            if (!AnyTitleModalOpen && ui.DrawInvisibleBtn(lr)) ui.ToggleLangPublic();
            ui.DrawLabel(lr, Loc.T("lang_btn"), 20, Color.white, TextAnchor.MiddleCenter, true);

            if (MetaShopOpen) RogueliteModals.DrawMetaShop(g, this, ui, vw, vh);
            else if (AchievementsOpen) RogueliteModals.DrawAchievements(g, this, ui, vw, vh);
            else if (SettingsOpen) RogueliteModals.DrawSettingsModal(g, this, ui, vw, vh, false);
        }

        // ------------------------------------------------------------------ IN-RUN HUD
        public void DrawArenaHud(GameUI ui, float vw, float vh)
        {
            PixelUiKit.Ensure();
            RunProgression run = g.Run;
            if (run == null || g.Player == null) return;
            float m = 22f;

            // World-space Enemy HP bars (behind HUD panels)
            if (g.Zombies != null && !run.IsPausedByUI) g.Zombies.DrawEnemyHpBars(g);

            // 1. TOP FULL-WIDTH SMOOTH-TWEENED XP BAR
            float xpX = 240f, xpW = vw - 480f;
            float xpFill = g.Juice != null ? g.Juice.DisplayXp01 : run.XpProgress01;
            PixelUiKit.GlowBar(new Rect(xpX, 14f, xpW, 26f), xpFill, Cfg.Hex("3cd4ff"), new Color(0.07f, 0.08f, 0.13f, 0.95f), PixelUiKit.GoldRim);
            Rect lvBox = new Rect(xpX - 96f, 8f, 88f, 38f);
            PixelUiKit.BevelPanel(lvBox, new Color(0.16f, 0.12f, 0.24f, 0.98f), PixelUiKit.GoldLight, 2.5f, false);
            ui.DrawLabel(lvBox, "LV " + run.Level, 22, PixelUiKit.GoldLight, TextAnchor.MiddleCenter, true);
            ui.DrawLabel(new Rect(xpX, 14f, xpW, 26f), run.Xp + " / " + run.XpToNext + " XP", 16, Color.white, TextAnchor.MiddleCenter, true);

            // 2. TOP-CENTER TIMER + WAVE + HADES-STYLE BOSS HP BAR
            Rect timerR = new Rect(vw * 0.5f - 165f, 50f, 330f, 44f);
            PixelUiKit.BevelPanel(timerR, PixelUiKit.PanelBg, PixelUiKit.GoldRim, 2.5f, false);
            ui.DrawLabel(timerR, FormatTime(run.RunTime) + "  ·  " + Loc.F("rl_wave", run.Wave), 23, PixelUiKit.GoldLight, TextAnchor.MiddleCenter, true);

            if (g.Zombies != null && g.Zombies.HasActiveBoss)
            {
                Rect bossR = new Rect(vw * 0.5f - 300f, 102f, 600f, 56f);
                PixelUiKit.BevelPanel(bossR, new Color(0.18f, 0.05f, 0.09f, 0.96f), Cfg.Hex("ff5468"), 3f, false);
                ui.DrawLabel(new Rect(bossR.x + 14f, bossR.y + 4f, bossR.width - 28f, 24f), Loc.T(g.Zombies.ActiveBossNameKey), 18, Cfg.Hex("ffd8de"), TextAnchor.MiddleCenter, true);
                float bhp = g.Juice != null ? g.Juice.DisplayBossHp01 : g.Zombies.ActiveBossHp01;
                float blag = g.Juice != null ? g.Juice.BossLagHp01 : bhp;
                PixelUiKit.GlowBar(new Rect(bossR.x + 16f, bossR.y + 30f, bossR.width - 32f, 18f), bhp, Cfg.Hex("e82e48"), new Color(0.08f, 0.03f, 0.05f, 0.95f), Cfg.Hex("ff98a4"), blag);
            }

            // 3. TOP-LEFT VITALS (HERO PORTRAIT + HEARTS + MULTI-CHARGE DASH + 6 WEAPON SLOTS)
            HeroDef hero = HeroCatalog.Current;
            Rect vitR = new Rect(m, 54f, 396f, 96f);
            PixelUiKit.BevelPanel(vitR, PixelUiKit.PanelBg, hero.accent, 2.5f);
            PixelUiKit.BevelPanel(new Rect(vitR.x + 10f, vitR.y + 10f, 74f, 74f), new Color(0.06f, 0.05f, 0.10f, 0.95f), hero.accent, 2f, false);
            PixelUiKit.DrawIcon(hero.iconKey, new Rect(vitR.x + 14f, vitR.y + 14f, 66f, 66f));

            float hx = vitR.x + 94f;
            int maxShow = Mathf.Min(7, run.MaxHp);
            for (int i = 0; i < maxShow; i++)
                PixelUiKit.DrawIcon(i < g.Player.Hp ? "ic_heart" : "ic_heart_empty", new Rect(hx + i * 30f, vitR.y + 12f, 28f, 28f));
            ui.DrawLabel(new Rect(vitR.xMax - 74f, vitR.y + 12f, 62f, 28f), g.Player.Hp + "/" + run.MaxHp, 18, Color.white, TextAnchor.MiddleRight, true);

            // Megabonk Jump Pips + Live Momentum Speedometer Bar
            MegabonkMovement mg = g.Player.Mega;
            float spd = mg != null ? mg.Speed : 0f;
            int jLeft = mg != null ? mg.JumpsLeft : 2;
            int jMax = mg != null ? mg.MaxJumps : 2;
            int hopN = mg != null ? mg.HopChain : 0;
            float spd01 = Mathf.Clamp01(spd / 16.5f);
            Color spdCol = spd >= 12.5f ? Cfg.Hex("ff54d8") : spd >= 8.5f ? PixelUiKit.GoldLight : Cfg.Hex("58f0ff");
            PixelUiKit.DrawIcon("s_move", new Rect(hx, vitR.y + 52f, 28f, 28f));
            PixelUiKit.GlowBar(new Rect(hx + 34f, vitR.y + 57f, 134f, 18f), Mathf.Max(0.08f, spd01), spdCol, new Color(0.06f, 0.07f, 0.11f, 0.95f), Cfg.Hex("68b8d8"));
            string spdTxt = hopN >= 2 ? spd.ToString("0.0") + " · x" + hopN : Loc.F("hud_jump", jLeft, jMax);
            ui.DrawLabel(new Rect(hx + 174f, vitR.y + 52f, 126f, 28f), spdTxt, 15, spdCol, TextAnchor.MiddleLeft, true);

            // Subtle TPS Aim Dot when cursor is locked in Megabonk 360° camera
            if (g.CursorLocked && !run.IsPausedByUI)
            {
                PixelUiKit.RectFill(new Rect(vw * 0.5f - 3f, vh * 0.5f - 3f, 6f, 6f), PixelUiKit.DarkOuter);
                PixelUiKit.RectFill(new Rect(vw * 0.5f - 2f, vh * 0.5f - 2f, 4f, 4f), new Color(1f, 0.96f, 0.82f, 0.85f));
            }
            // High-speed slide-hop edge speed-lines feel!
            if (spd > 9.8f && !run.IsPausedByUI)
            {
                float sa = Mathf.Clamp01((spd - 9.8f) / 6f) * 0.28f;
                Color sc = new Color(0.85f, 0.97f, 1f, sa);
                for (int k = 0; k < 6; k++)
                {
                    float ly = 160f + k * 145f + Mathf.Sin(Time.time * 18f + k) * 18f;
                    PixelUiKit.RectFill(new Rect(0f, ly, 42f + (k % 2) * 26f, 3f), sc);
                    PixelUiKit.RectFill(new Rect(vw - 42f - (k % 2) * 26f, ly + 40f, 42f + (k % 2) * 26f, 3f), sc);
                }
            }

            // 6-Slot Active Weapons Strip (Mythic Lv 6 glows crimson-gold!)
            float sx = m, sy = vitR.yMax + 10f;
            for (int w = 0; w < RunProgression.WeaponCount; w++)
            {
                int lv = run.WeaponLv[w];
                bool evo = lv >= RunProgression.MaxWeaponLv;
                Rect wr = new Rect(sx + w * 64f, sy, 58f, 64f);
                Color rim = evo ? PixelUiKit.MythicRim : lv >= 5 ? PixelUiKit.GoldLight : lv > 0 ? Cfg.Hex("68b8ff") : new Color(0.28f, 0.26f, 0.36f, 0.7f);
                Color wBg = evo ? new Color(0.28f, 0.08f, 0.15f, 0.96f) : lv > 0 ? new Color(0.14f, 0.12f, 0.22f, 0.95f) : new Color(0.07f, 0.06f, 0.10f, 0.75f);
                PixelUiKit.BevelPanel(wr, wBg, rim, 2f, false);
                PixelUiKit.DrawIcon(WeaponIcons[w], new Rect(wr.x + 11f, wr.y + 6f, 36f, 36f), lv > 0 ? Color.white : new Color(1f, 1f, 1f, 0.22f));
                string lvTxt = evo ? "EVO★" : (lv > 0 ? "L" + lv : "-");
                ui.DrawLabel(new Rect(wr.x, wr.y + 42f, wr.width, 20f), lvTxt, 14, evo ? PixelUiKit.GoldLight : (lv > 0 ? Color.white : new Color(0.55f, 0.55f, 0.62f, 0.7f)), TextAnchor.MiddleCenter, true);
            }

            // 4. TOP-RIGHT KILLS + GOLD + COMBO + MINIMAP
            Rect statR = new Rect(vw - m - 294f, 54f, 294f, 48f);
            PixelUiKit.BevelPanel(statR, PixelUiKit.PanelBg, PixelUiKit.GoldDark, 2.5f, false);
            PixelUiKit.DrawIcon("ic_skull", new Rect(statR.x + 14f, statR.y + 9f, 30f, 30f));
            ui.DrawLabel(new Rect(statR.x + 50f, statR.y + 6f, 90f, 36f), run.Kills.ToString(), 24, Color.white, TextAnchor.MiddleLeft, true);
            PixelUiKit.DrawIcon("ic_coin", new Rect(statR.x + 150f, statR.y + 9f, 30f, 30f));
            ui.DrawLabel(new Rect(statR.x + 186f, statR.y + 6f, 96f, 36f), run.RunGold.ToString(), 24, PixelUiKit.GoldLight, TextAnchor.MiddleLeft, true);

            if (run.Combo >= 3)
            {
                Rect cmb = new Rect(statR.x - 196f, 54f, 184f, 48f);
                Color cCol = run.Combo >= 25 ? Cfg.Hex("ff64d8") : run.Combo >= 10 ? PixelUiKit.GoldLight : Cfg.Hex("68e8ff");
                PixelUiKit.BevelPanel(cmb, new Color(0.18f, 0.08f, 0.22f, 0.95f), cCol, 2.5f, false);
                ui.DrawLabel(cmb, run.Combo + "x " + Loc.T("rl_combo"), 22, cCol, TextAnchor.MiddleCenter, true);
            }

            if (g.Minimap != null && g.Minimap.Ready)
            {
                float ms = 162f;
                Rect mapR = new Rect(vw - m - ms, statR.yMax + 10f, ms, ms);
                PixelUiKit.BevelPanel(new Rect(mapR.x - 4f, mapR.y - 4f, ms + 8f, ms + 8f), PixelUiKit.DarkOuter, PixelUiKit.GoldDark, 2f, false);
                g.Minimap.DrawContent(mapR, g);

                Rect autoR = new Rect(mapR.x - 4f, mapR.yMax + 10f, ms + 8f, 36f);
                PixelUiKit.BevelPanel(autoR, run.AutoAttack ? new Color(0.14f, 0.26f, 0.18f, 0.95f) : PixelUiKit.PanelBg, run.AutoAttack ? Cfg.Hex("6cf098") : Cfg.Hex("666278"), 2f, false);
                if (ui.DrawInvisibleBtn(autoR)) { run.AutoAttack = !run.AutoAttack; g.Sfx("click", 0.6f); }
                ui.DrawLabel(autoR, Loc.T(run.AutoAttack ? "rl_auto_on" : "rl_auto_off"), 15, run.AutoAttack ? Cfg.Hex("a8ffc4") : Color.white, TextAnchor.MiddleCenter, true);

                Rect camR = new Rect(mapR.x - 4f, autoR.yMax + 6f, ms + 8f, 34f);
                PixelUiKit.BevelPanel(camR, PixelUiKit.PanelBg, PixelUiKit.GoldDark, 2f, false);
                if (ui.DrawInvisibleBtn(camR)) { g.CycleCameraZoom(); g.Sfx("click", 0.55f); }
                ui.DrawLabel(camR, Loc.T("cam_zoom"), 15, Color.white, TextAnchor.MiddleCenter, true);
            }

            // 5. SHRINE CHARGING PROGRESS BAR
            if (g.Shrines != null && g.Shrines.ActiveCharging != null)
            {
                Rect chR = new Rect(vw * 0.5f - 210f, vh - 144f, 420f, 64f);
                PixelUiKit.BevelPanel(chR, new Color(0.08f, 0.12f, 0.20f, 0.96f), Cfg.Hex("64e8ff"), 2.5f, false);
                ui.DrawLabel(new Rect(chR.x + 12f, chR.y + 6f, chR.width - 24f, 24f), Loc.T("rl_shrine_charging"), 18, Cfg.Hex("9ef8ff"), TextAnchor.MiddleCenter, true);
                PixelUiKit.GlowBar(new Rect(chR.x + 18f, chR.y + 34f, chR.width - 36f, 18f), g.Shrines.ActiveCharging.charge, Cfg.Hex("ffe058"), new Color(0.05f, 0.07f, 0.12f, 0.95f), Cfg.Hex("74f4ff"));
            }

            // 6. BOTTOM-CENTER COMPACT CONTROLS BAR
            Rect bar = new Rect(vw * 0.5f - 370f, vh - 54f, 740f, 36f);
            PixelUiKit.BevelPanel(bar, new Color(0.08f, 0.07f, 0.12f, 0.86f), PixelUiKit.GoldDark, 2f, false);
            ui.DrawLabel(bar, Loc.T("rl_hud_hint"), 16, new Color(0.95f, 0.92f, 0.84f, 0.9f), TextAnchor.MiddleCenter);

            DrawObjectivePointer(ui, vw, vh);
            if (g.Achievements != null) g.Achievements.DrawPopup(ui, vw);

            // 7. MODALS (JACKPOT CHEST / 3-CARD DRAFT / RUN SUMMARY)
            if (run.ChestOpen) RogueliteModals.DrawChestJackpot(g, ui, vw, vh);
            else if (run.DraftOpen) DrawDraftModal(ui, vw, vh);
            else if (run.RunOver) RogueliteModals.DrawRunSummary(g, this, ui, vw, vh);
        }

        public void DrawPauseModal(GameUI ui, float vw, float vh)
        {
            RogueliteModals.DrawSettingsModal(g, this, ui, vw, vh, true);
        }

        void DrawObjectivePointer(GameUI ui, float vw, float vh)
        {
            if (g.Cam == null || g.Player == null) return;
            Vector3 target = Vector3.zero;
            string lbl = null;
            Color col = PixelUiKit.GoldLight;

            if (g.Zombies != null && g.Zombies.HasActiveBoss)
            {
                target = g.Zombies.ActiveBossPos; lbl = "BOSS"; col = Cfg.Hex("ff5468");
            }
            else if (g.Shrines != null)
            {
                float best = 42f * 42f;
                for (int i = 0; i < g.Shrines.All.Count; i++)
                {
                    ValleyShrine s = g.Shrines.All[i];
                    if (s.used) continue;
                    float d2 = (s.pos - g.Player.Pos).sqrMagnitude;
                    if (d2 < best)
                    {
                        best = d2; target = s.pos;
                        lbl = s.kind == ShrineKind.PowerShrine ? Loc.T("rl_ptr_shrine") : s.kind == ShrineKind.LootChest ? Loc.T("rl_ptr_chest") : Loc.T("rl_ptr_mag");
                        col = s.kind == ShrineKind.LootChest ? PixelUiKit.GoldLight : Cfg.Hex("5ce8ff");
                    }
                }
            }
            if (lbl == null) return;
            Vector3 vp = g.Cam.WorldToViewportPoint(target);
            if (vp.z > 0f && vp.x > 0.08f && vp.x < 0.92f && vp.y > 0.10f && vp.y < 0.90f) return;

            Vector2 dir = new Vector2(vp.x - 0.5f, (1f - vp.y) - 0.5f);
            if (vp.z < 0f) dir = -dir;
            if (dir.sqrMagnitude < 0.001f) return;
            dir.Normalize();
            float px = Mathf.Clamp(vw * 0.5f + dir.x * (vw * 0.44f), 96f, vw - 96f);
            float py = Mathf.Clamp(vh * 0.5f + dir.y * (vh * 0.40f), 130f, vh - 120f);
            Rect pr = new Rect(px - 74f, py - 18f, 148f, 36f);
            PixelUiKit.BevelPanel(pr, new Color(0.08f, 0.07f, 0.13f, 0.92f), col, 2f, false);
            ui.DrawLabel(pr, "▸ " + lbl, 16, col, TextAnchor.MiddleCenter, true);
        }

        // ------------------------------------------------------------------ 3-CARD DRAFT MODAL
        void DrawDraftModal(GameUI ui, float vw, float vh)
        {
            RunProgression run = g.Run;
            ui.DrawModalBackdrop(vw, vh, new Color(0.02f, 0.015f, 0.045f, 0.78f));

            ui.DrawLabel(new Rect(0, 74f, vw, 66f), Loc.T(run.DraftHeaderKey), 54, PixelUiKit.GoldLight, TextAnchor.MiddleCenter, true);
            ui.DrawLabel(new Rect(0, 144f, vw, 34f), Loc.T("draft_sub"), 22, new Color(0.92f, 0.90f, 0.98f, 0.85f), TextAnchor.MiddleCenter);

            int cnt = run.Choices.Count;
            float cw = 376f, ch = 502f, gap = 34f;
            float totalW = cnt * cw + Mathf.Max(0, cnt - 1) * gap;
            float x0 = (vw - totalW) * 0.5f, y0 = 208f;

            for (int i = 0; i < cnt; i++)
            {
                UpgradeCard c = run.Choices[i];
                Rect r = new Rect(x0 + i * (cw + gap), y0, cw, ch);
                Color rc = PixelUiKit.RarityColor(c.rarity);
                if (c.isEvolution) rc = Color.Lerp(PixelUiKit.MythicRim, PixelUiKit.GoldLight, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f));
                Color bg = PixelUiKit.RarityBg(c.rarity);
                bool hover = r.Contains(ui.VirtualMousePublic());
                if (hover) bg = Color.Lerp(bg, Color.white, 0.08f);

                PixelUiKit.BevelPanel(r, bg, rc, c.isEvolution ? 5f : 4f);
                if (ui.DrawInvisibleBtn(r)) { run.PickCard(i); return; }

                Rect rb = new Rect(r.x + 24f, r.y + 18f, r.width - 48f, 34f);
                PixelUiKit.RectFill(rb, new Color(0f, 0f, 0f, 0.38f));
                ui.DrawLabel(rb, Loc.T("rar_" + (int)c.rarity), 19, rc, TextAnchor.MiddleCenter, true);

                Rect icFrame = new Rect(r.x + (r.width - 124f) * 0.5f, r.y + 70f, 124f, 124f);
                PixelUiKit.BevelPanel(icFrame, new Color(0.06f, 0.05f, 0.10f, 0.96f), rc, 3f, false);
                PixelUiKit.DrawIcon(c.iconKey, new Rect(icFrame.x + 12f, icFrame.y + 12f, 100f, 100f));

                ui.DrawLabel(new Rect(r.x + 16f, r.y + 208f, r.width - 32f, 44f), Loc.T(c.titleKey), 26, c.isEvolution ? PixelUiKit.GoldLight : Color.white, TextAnchor.MiddleCenter, true);

                string subBadge = c.isEvolution ? Loc.T("c_evo_badge")
                    : c.weaponIdx >= 0 ? (c.nextLevel == 1 ? Loc.T("c_new_wep") : Loc.F("c_lv_up", c.nextLevel - 1, c.nextLevel))
                    : Loc.F("c_bonus_val", Mathf.RoundToInt(c.value));
                Rect sb = new Rect(r.x + 48f, r.y + 258f, r.width - 96f, 32f);
                PixelUiKit.RectFill(sb, new Color(0f, 0f, 0f, 0.42f));
                ui.DrawLabel(sb, subBadge, 18, c.isEvolution ? Cfg.Hex("ff9cb0") : PixelUiKit.GoldLight, TextAnchor.MiddleCenter, true);

                string desc = c.weaponIdx >= 0 ? Loc.T(c.descKey) : Loc.F(c.descKey, Mathf.RoundToInt(c.value));
                ui.DrawLabelWrap(new Rect(r.x + 26f, r.y + 306f, r.width - 52f, 122f), desc, 20, new Color(0.92f, 0.93f, 0.98f, 0.94f));

                Rect cta = new Rect(r.x + 36f, r.yMax - 64f, r.width - 72f, 44f);
                PixelUiKit.BevelPanel(cta, hover ? rc : new Color(0.14f, 0.12f, 0.20f, 0.95f), rc, 2f, false);
                ui.DrawLabel(cta, Loc.F("draft_pick_key", i + 1), 20, hover ? Cfg.Hex("120e1c") : Color.white, TextAnchor.MiddleCenter, true);
            }

            bool canReroll = run.RunGold >= run.RerollCost;
            Rect rr = new Rect(vw * 0.5f - 200f, y0 + ch + 30f, 400f, 54f);
            PixelUiKit.BevelPanel(rr, canReroll ? new Color(0.24f, 0.18f, 0.10f, 0.96f) : new Color(0.12f, 0.11f, 0.16f, 0.9f), canReroll ? PixelUiKit.GoldRim : Cfg.Hex("4c485c"), 2.5f, false);
            if (ui.DrawInvisibleBtn(rr) && canReroll) run.RerollDraft();
            ui.DrawLabel(rr, Loc.F("draft_reroll", run.RerollCost), 21, canReroll ? PixelUiKit.GoldLight : new Color(0.58f, 0.58f, 0.64f, 1f), TextAnchor.MiddleCenter, true);
        }

        static string WeaponKeySuffix(WeaponId w)
        {
            switch (w)
            {
                case WeaponId.Scythes: return "scythes";
                case WeaponId.Lightning: return "lightning";
                case WeaponId.Fireball: return "fireball";
                case WeaponId.Boomerang: return "boomerang";
                case WeaponId.Shockwave: return "shockwave";
                default: return "sunblade";
            }
        }

        public static string FormatTime(float sec)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(sec));
            return string.Format("{0:00}:{1:00}", s / 60, s % 60);
        }
    }
}
