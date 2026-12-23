using UnityEngine;

namespace Filiz
{
    /// <summary>Stylized Megabonk x Hades pixel-art HUD, 3-Card Level-Up Draft, Meta-Upgrade Shop & Run Summary.</summary>
    public class RogueliteUI
    {
        GameBootstrap g;
        public bool MetaShopOpen;

        static readonly string[] WeaponIcons = { "w_sunblade", "w_scythes", "w_lightning", "w_fireball", "w_boomerang", "w_shockwave" };
        static readonly string[] MetaIcons = { "s_dmg", "s_hp", "s_move", "s_mag", "s_crit", "ic_coin" };

        public void Init(GameBootstrap game) { g = game; PixelUiKit.Ensure(); }

        // ------------------------------------------------------------------ TITLE HUB
        public void DrawTitleHub(GameUI ui, float vw, float vh)
        {
            PixelUiKit.Ensure();
            ui.DrawModalBackdrop(vw, vh, new Color(0.05f, 0.04f, 0.09f, 0.52f));

            // Glowing Title Crest
            ui.DrawLabel(new Rect(0, 56, vw, 132), Loc.T("rl_title"), 118, PixelUiKit.GoldLight, TextAnchor.MiddleCenter, true);
            ui.DrawLabel(new Rect(0, 186, vw, 44), Loc.T("rl_subtitle"), 28, new Color(0.95f, 0.92f, 1f, 0.92f), TextAnchor.MiddleCenter, true);

            // 3 Stylized Feature Pillars
            float cw = 390f, ch = 176f, gap = 28f;
            float x0 = (vw - (cw * 3f + gap * 2f)) * 0.5f, y0 = 264f;
            string[] icons = { "w_sunblade", "w_lightning", "ic_star" };
            Color[] rims = { Cfg.Hex("f0a83c"), Cfg.Hex("54d4ff"), Cfg.Hex("c672ff") };
            for (int i = 0; i < 3; i++)
            {
                Rect cr = new Rect(x0 + i * (cw + gap), y0, cw, ch);
                PixelUiKit.BevelPanel(cr, PixelUiKit.PanelBg, rims[i], 3f);
                PixelUiKit.DrawIcon(icons[i], new Rect(cr.x + 22f, cr.y + 20f, 44f, 44f));
                ui.DrawLabel(new Rect(cr.x + 74f, cr.y + 22f, cr.width - 90f, 40f), Loc.T("rl_card_" + (i + 1)), 22, rims[i], TextAnchor.MiddleLeft, true);
                ui.DrawLabelWrap(new Rect(cr.x + 24f, cr.y + 74f, cr.width - 48f, 88f), Loc.T("rl_card_" + (i + 1) + "_d"), 20, new Color(0.92f, 0.92f, 0.96f, 0.9f));
            }

            // Best Record Strip
            MetaSaveData md = g.Meta != null ? g.Meta.Data : null;
            if (md != null)
            {
                Rect st = new Rect(vw * 0.5f - 360f, 466f, 720f, 54f);
                PixelUiKit.BevelPanel(st, new Color(0.09f, 0.08f, 0.14f, 0.92f), PixelUiKit.GoldDark, 2f, false);
                PixelUiKit.DrawIcon("ic_coin", new Rect(st.x + 22f, st.y + 11f, 32f, 32f));
                ui.DrawLabel(new Rect(st.x + 62f, st.y + 8f, 200f, 38f), Loc.F("rl_bank", md.bankGold), 22, PixelUiKit.GoldLight, TextAnchor.MiddleLeft, true);
                PixelUiKit.DrawIcon("ic_skull", new Rect(st.x + 278f, st.y + 11f, 32f, 32f));
                ui.DrawLabel(new Rect(st.x + 318f, st.y + 8f, 200f, 38f), Loc.F("rl_best_k", md.bestKills), 22, Color.white, TextAnchor.MiddleLeft, true);
                ui.DrawLabel(new Rect(st.x + 510f, st.y + 8f, 190f, 38f), Loc.F("rl_best_t", FormatTime(md.bestTime)), 22, Cfg.Hex("78e4ff"), TextAnchor.MiddleRight, true);
            }

            // Primary PLAY button
            Rect playR = new Rect(vw * 0.5f - 245f, 556f, 490f, 92f);
            PixelUiKit.BevelPanel(playR, new Color(0.84f, 0.52f, 0.14f, 1f), PixelUiKit.GoldLight, 4f);
            if (ui.DrawInvisibleBtn(playR)) g.StartArenaRun();
            ui.DrawLabel(playR, Loc.T("rl_play"), 40, Cfg.Hex("1a1008"), TextAnchor.MiddleCenter, true);

            // Meta Upgrades Shop button
            Rect shopR = new Rect(vw * 0.5f - 220f, 672f, 440f, 68f);
            PixelUiKit.BevelPanel(shopR, new Color(0.18f, 0.14f, 0.28f, 0.96f), Cfg.Hex("b878ff"), 3f);
            if (ui.DrawInvisibleBtn(shopR)) { MetaShopOpen = true; g.Sfx("click", 0.7f); }
            ui.DrawLabel(shopR, Loc.T("rl_meta_btn"), 27, Cfg.Hex("f0d8ff"), TextAnchor.MiddleCenter, true);

            // Bottom hints
            ui.DrawLabel(new Rect(0, vh - 102, vw, 34), Loc.T("rl_ctrl_1"), 21, new Color(1f, 0.96f, 0.88f, 0.8f), TextAnchor.MiddleCenter);
            ui.DrawLabel(new Rect(0, vh - 66, vw, 32), Loc.T("rl_ctrl_2"), 19, new Color(0.82f, 0.85f, 0.92f, 0.72f), TextAnchor.MiddleCenter);

            // Top-right language toggle
            Rect lr = new Rect(vw - 26f - 220f, 24f, 220f, 50f);
            PixelUiKit.BevelPanel(lr, PixelUiKit.PanelBg, PixelUiKit.GoldDark, 2f, false);
            if (ui.DrawInvisibleBtn(lr)) ui.ToggleLangPublic();
            ui.DrawLabel(lr, Loc.T("lang_btn"), 20, Color.white, TextAnchor.MiddleCenter, true);

            if (MetaShopOpen) DrawMetaShopModal(ui, vw, vh);
        }

        // ------------------------------------------------------------------ META UPGRADE SHOP
        public void DrawMetaShopModal(GameUI ui, float vw, float vh)
        {
            ui.DrawModalBackdrop(vw, vh, new Color(0.02f, 0.02f, 0.05f, 0.78f));
            float w = 1040f, h = 760f;
            float x = (vw - w) * 0.5f, y = (vh - h) * 0.5f;
            PixelUiKit.BevelPanel(new Rect(x, y, w, h), new Color(0.095f, 0.085f, 0.145f, 0.98f), Cfg.Hex("c47cff"), 4f);

            ui.DrawLabel(new Rect(x + 32f, y + 22f, 560f, 46f), Loc.T("rl_meta_title"), 34, Cfg.Hex("f2d8ff"), TextAnchor.MiddleLeft, true);
            int bank = g.Meta != null && g.Meta.Data != null ? g.Meta.Data.bankGold : 0;
            Rect bankR = new Rect(x + w - 370f, y + 24f, 200f, 44f);
            PixelUiKit.BevelPanel(bankR, new Color(0.15f, 0.12f, 0.08f, 0.95f), PixelUiKit.GoldRim, 2f, false);
            PixelUiKit.DrawIcon("ic_coin", new Rect(bankR.x + 12f, bankR.y + 8f, 28f, 28f));
            ui.DrawLabel(new Rect(bankR.x + 48f, bankR.y + 4f, 140f, 36f), bank.ToString(), 25, PixelUiKit.GoldLight, TextAnchor.MiddleLeft, true);

            Rect closeR = new Rect(x + w - 150f, y + 24f, 120f, 44f);
            PixelUiKit.BevelPanel(closeR, new Color(0.24f, 0.14f, 0.18f, 0.96f), Cfg.Hex("e86878"), 2f, false);
            if (ui.DrawInvisibleBtn(closeR)) { MetaShopOpen = false; g.Sfx("click", 0.6f); }
            ui.DrawLabel(closeR, Loc.T("close_btn"), 21, Color.white, TextAnchor.MiddleCenter, true);

            float cardW = 474f, cardH = 176f, gx = 28f, gy = 22f;
            float sx = x + 32f, sy = y + 96f;
            for (int i = 0; i < MetaProgression.StatCount; i++)
            {
                int col = i % 2, row = i / 2;
                Rect r = new Rect(sx + col * (cardW + gx), sy + row * (cardH + gy), cardW, cardH);
                MetaStat ms = (MetaStat)i;
                int rank = g.Meta.GetRank(ms);
                bool maxed = rank >= MetaProgression.MaxRank;
                int cost = g.Meta.UpgradeCost(ms);
                bool can = g.Meta.CanBuy(ms);

                PixelUiKit.BevelPanel(r, PixelUiKit.PanelInner, maxed ? PixelUiKit.GoldLight : (can ? Cfg.Hex("9c6cff") : Cfg.Hex("4a4460")), 3f, false);
                PixelUiKit.DrawIcon(MetaIcons[i], new Rect(r.x + 18f, r.y + 20f, 52f, 52f));
                ui.DrawLabel(new Rect(r.x + 84f, r.y + 14f, r.width - 104f, 34f), Loc.T("m_stat_" + i), 24, Color.white, TextAnchor.MiddleLeft, true);
                ui.DrawLabelWrap(new Rect(r.x + 84f, r.y + 48f, r.width - 104f, 48f), Loc.T("m_stat_" + i + "_d"), 18, new Color(0.84f, 0.86f, 0.94f, 0.9f));

                // Rank pips
                for (int p = 0; p < MetaProgression.MaxRank; p++)
                {
                    Rect pip = new Rect(r.x + 22f + p * 34f, r.y + 124f, 26f, 18f);
                    PixelUiKit.RectFill(pip, p < rank ? PixelUiKit.GoldLight : new Color(0.06f, 0.05f, 0.09f, 0.9f));
                }

                Rect buyR = new Rect(r.xMax - 186f, r.y + 110f, 166f, 48f);
                Color bBg = maxed ? new Color(0.18f, 0.24f, 0.16f, 0.95f) : (can ? new Color(0.76f, 0.50f, 0.14f, 1f) : new Color(0.18f, 0.17f, 0.22f, 0.9f));
                PixelUiKit.BevelPanel(buyR, bBg, maxed ? Cfg.Hex("78f098") : (can ? PixelUiKit.GoldLight : Cfg.Hex("4e4a5e")), 2f, false);
                if (ui.DrawInvisibleBtn(buyR) && can)
                {
                    if (g.Meta.Buy(ms)) g.Sfx("grow", 0.9f);
                }
                string bLbl = maxed ? "MAX" : Loc.F("rl_buy_cost", cost);
                ui.DrawLabel(buyR, bLbl, 21, maxed ? Cfg.Hex("a4ffbc") : (can ? Cfg.Hex("181006") : new Color(0.62f, 0.62f, 0.68f, 1f)), TextAnchor.MiddleCenter, true);
            }
        }

        // ------------------------------------------------------------------ IN-RUN HUD
        public void DrawArenaHud(GameUI ui, float vw, float vh)
        {
            PixelUiKit.Ensure();
            RunProgression run = g.Run;
            if (run == null || g.Player == null) return;
            float m = 22f;

            // 1. TOP FULL-WIDTH GLOSSY XP BAR
            float xpX = 240f, xpW = vw - 480f;
            PixelUiKit.GlowBar(new Rect(xpX, 14f, xpW, 26f), run.XpProgress01, Cfg.Hex("3cd4ff"), new Color(0.07f, 0.08f, 0.13f, 0.95f), PixelUiKit.GoldRim);
            Rect lvBox = new Rect(xpX - 96f, 8f, 88f, 38f);
            PixelUiKit.BevelPanel(lvBox, new Color(0.16f, 0.12f, 0.24f, 0.98f), PixelUiKit.GoldLight, 2.5f, false);
            ui.DrawLabel(lvBox, "LV " + run.Level, 22, PixelUiKit.GoldLight, TextAnchor.MiddleCenter, true);
            ui.DrawLabel(new Rect(xpX, 14f, xpW, 26f), run.Xp + " / " + run.XpToNext + " XP", 16, Color.white, TextAnchor.MiddleCenter, true);

            // 2. TOP-CENTER TIMER + WAVE + BOSS HP BAR
            Rect timerR = new Rect(vw * 0.5f - 155f, 50f, 310f, 44f);
            PixelUiKit.BevelPanel(timerR, PixelUiKit.PanelBg, PixelUiKit.GoldRim, 2.5f, false);
            ui.DrawLabel(timerR, FormatTime(run.RunTime) + "  ·  " + Loc.F("rl_wave", run.Wave), 23, PixelUiKit.GoldLight, TextAnchor.MiddleCenter, true);

            if (g.Zombies != null && g.Zombies.HasActiveBoss)
            {
                Rect bossR = new Rect(vw * 0.5f - 290f, 102f, 580f, 52f);
                PixelUiKit.BevelPanel(bossR, new Color(0.18f, 0.06f, 0.10f, 0.96f), Cfg.Hex("ff5468"), 3f, false);
                ui.DrawLabel(new Rect(bossR.x + 14f, bossR.y + 4f, bossR.width - 28f, 22f), Loc.T("rl_boss_name"), 17, Cfg.Hex("ffd8de"), TextAnchor.MiddleCenter, true);
                PixelUiKit.GlowBar(new Rect(bossR.x + 16f, bossR.y + 28f, bossR.width - 32f, 16f), g.Zombies.ActiveBossHp01, Cfg.Hex("e82e48"), new Color(0.08f, 0.03f, 0.05f, 0.95f), Cfg.Hex("ff98a4"));
            }

            // 3. TOP-LEFT VITALS (HP HEARTS + DASH + ACTIVE WEAPONS STRIP)
            Rect vitR = new Rect(m, 54f, 344f, 96f);
            PixelUiKit.BevelPanel(vitR, PixelUiKit.PanelBg, PixelUiKit.GoldDark, 2.5f);
            int maxShow = Mathf.Min(8, run.MaxHp);
            for (int i = 0; i < maxShow; i++)
                PixelUiKit.DrawIcon(i < g.Player.Hp ? "ic_heart" : "ic_heart_empty", new Rect(vitR.x + 14f + i * 32f, vitR.y + 12f, 28f, 28f));
            ui.DrawLabel(new Rect(vitR.xMax - 76f, vitR.y + 12f, 64f, 28f), g.Player.Hp + "/" + run.MaxHp, 18, Color.white, TextAnchor.MiddleRight, true);

            // Dash bar
            float dash01 = g.Combat != null ? g.Combat.DashReady01 : 1f;
            PixelUiKit.DrawIcon("s_move", new Rect(vitR.x + 14f, vitR.y + 52f, 28f, 28f));
            PixelUiKit.GlowBar(new Rect(vitR.x + 48f, vitR.y + 57f, 178f, 18f), dash01, dash01 > 0.99f ? Cfg.Hex("58f0ff") : Cfg.Hex("3878a8"), new Color(0.06f, 0.07f, 0.11f, 0.95f), Cfg.Hex("68b8d8"));
            ui.DrawLabel(new Rect(vitR.x + 234f, vitR.y + 52f, 100f, 28f), Loc.T("hud_dash"), 16, dash01 > 0.99f ? Cfg.Hex("9ef8ff") : new Color(0.7f, 0.75f, 0.82f, 0.8f), TextAnchor.MiddleLeft, true);

            // 6-Slot Active Weapons Strip
            float sx = m, sy = vitR.yMax + 10f;
            for (int w = 0; w < RunProgression.WeaponCount; w++)
            {
                int lv = run.WeaponLv[w];
                Rect wr = new Rect(sx + w * 56f, sy, 50f, 58f);
                Color rim = lv >= 5 ? PixelUiKit.GoldLight : lv > 0 ? Cfg.Hex("68b8ff") : new Color(0.28f, 0.26f, 0.36f, 0.7f);
                PixelUiKit.BevelPanel(wr, lv > 0 ? new Color(0.14f, 0.12f, 0.22f, 0.95f) : new Color(0.07f, 0.06f, 0.10f, 0.75f), rim, 2f, false);
                PixelUiKit.DrawIcon(WeaponIcons[w], new Rect(wr.x + 9f, wr.y + 6f, 32f, 32f), lv > 0 ? Color.white : new Color(1f, 1f, 1f, 0.22f));
                ui.DrawLabel(new Rect(wr.x, wr.y + 38f, wr.width, 18f), lv > 0 ? "L" + lv : "-", 14, lv >= 5 ? PixelUiKit.GoldLight : (lv > 0 ? Color.white : new Color(0.55f, 0.55f, 0.62f, 0.7f)), TextAnchor.MiddleCenter, true);
            }

            // 4. TOP-RIGHT KILLS + GOLD + COMBO + MINIMAP
            Rect statR = new Rect(vw - m - 294f, 54f, 294f, 48f);
            PixelUiKit.BevelPanel(statR, PixelUiKit.PanelBg, PixelUiKit.GoldDark, 2.5f, false);
            PixelUiKit.DrawIcon("ic_skull", new Rect(statR.x + 14f, statR.y + 9f, 30f, 30f));
            ui.DrawLabel(new Rect(statR.x + 50f, statR.y + 6f, 90f, 36f), run.Kills.ToString(), 24, Color.white, TextAnchor.MiddleLeft, true);
            PixelUiKit.DrawIcon("ic_coin", new Rect(statR.x + 150f, statR.y + 9f, 30f, 30f));
            ui.DrawLabel(new Rect(statR.x + 186f, statR.y + 6f, 96f, 36f), run.RunGold.ToString(), 24, PixelUiKit.GoldLight, TextAnchor.MiddleLeft, true);

            // Combo Banner
            if (run.Combo >= 3)
            {
                Rect cmb = new Rect(statR.x - 196f, 54f, 184f, 48f);
                Color cCol = run.Combo >= 25 ? Cfg.Hex("ff64d8") : run.Combo >= 10 ? PixelUiKit.GoldLight : Cfg.Hex("68e8ff");
                PixelUiKit.BevelPanel(cmb, new Color(0.18f, 0.08f, 0.22f, 0.95f), cCol, 2.5f, false);
                ui.DrawLabel(cmb, run.Combo + "x " + Loc.T("rl_combo"), 22, cCol, TextAnchor.MiddleCenter, true);
            }

            // Minimap + Auto-Attack / Zoom pills
            if (g.Minimap != null && g.Minimap.Ready)
            {
                float ms = 162f;
                Rect mapR = new Rect(vw - m - ms, statR.yMax + 10f, ms, ms);
                PixelUiKit.BevelPanel(new Rect(mapR.x - 4f, mapR.y - 4f, ms + 8f, ms + 8f), PixelUiKit.DarkOuter, PixelUiKit.GoldDark, 2f, false);
                g.Minimap.DrawContent(mapR, g);

                Rect autoR = new Rect(mapR.x - 4f, mapR.yMax + 10f, ms + 8f, 36f);
                PixelUiKit.BevelPanel(autoR, run.AutoAttack ? new Color(0.14f, 0.26f, 0.18f, 0.95f) : PixelUiKit.PanelBg, run.AutoAttack ? Cfg.Hex("6cf098") : Cfg.Hex("666278"), 2f, false);
                if (ui.DrawInvisibleBtn(autoR)) { run.AutoAttack = !run.AutoAttack; g.Sfx("click", 0.6f); }
                ui.DrawLabel(autoR, Loc.T(run.AutoAttack ? "rl_auto_on" : "rl_auto_off"), 16, run.AutoAttack ? Cfg.Hex("a8ffc4") : Color.white, TextAnchor.MiddleCenter, true);

                Rect camR = new Rect(mapR.x - 4f, autoR.yMax + 6f, ms + 8f, 34f);
                PixelUiKit.BevelPanel(camR, PixelUiKit.PanelBg, PixelUiKit.GoldDark, 2f, false);
                if (ui.DrawInvisibleBtn(camR)) { g.CycleCameraZoom(); g.Sfx("click", 0.55f); }
                ui.DrawLabel(camR, Loc.T("cam_zoom"), 16, Color.white, TextAnchor.MiddleCenter, true);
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
            Rect bar = new Rect(vw * 0.5f - 360f, vh - 56f, 720f, 38f);
            PixelUiKit.BevelPanel(bar, new Color(0.08f, 0.07f, 0.12f, 0.86f), PixelUiKit.GoldDark, 2f, false);
            ui.DrawLabel(bar, Loc.T("rl_hud_hint"), 17, new Color(0.95f, 0.92f, 0.84f, 0.9f), TextAnchor.MiddleCenter);

            // 7. OFF-SCREEN SHRINE / BOSS DIRECTIONAL POINTER
            DrawObjectivePointer(ui, vw, vh);

            // 8. MODALS (3-CARD DRAFT OR RUN SUMMARY)
            if (run.DraftOpen) DrawDraftModal(ui, vw, vh);
            else if (run.RunOver) DrawRunSummaryModal(ui, vw, vh);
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
            ui.DrawModalBackdrop(vw, vh, new Color(0.02f, 0.015f, 0.045f, 0.76f));

            ui.DrawLabel(new Rect(0, 82f, vw, 64f), Loc.T(run.DraftHeaderKey), 52, PixelUiKit.GoldLight, TextAnchor.MiddleCenter, true);
            ui.DrawLabel(new Rect(0, 148f, vw, 34f), Loc.T("draft_sub"), 22, new Color(0.92f, 0.90f, 0.98f, 0.85f), TextAnchor.MiddleCenter);

            int cnt = run.Choices.Count;
            float cw = 368f, ch = 492f, gap = 36f;
            float totalW = cnt * cw + Mathf.Max(0, cnt - 1) * gap;
            float x0 = (vw - totalW) * 0.5f, y0 = 216f;

            for (int i = 0; i < cnt; i++)
            {
                UpgradeCard c = run.Choices[i];
                Rect r = new Rect(x0 + i * (cw + gap), y0, cw, ch);
                Color rc = PixelUiKit.RarityColor(c.rarity);
                Color bg = PixelUiKit.RarityBg(c.rarity);
                bool hover = r.Contains(ui.VirtualMousePublic());
                if (hover) bg = Color.Lerp(bg, Color.white, 0.08f);

                PixelUiKit.BevelPanel(r, bg, rc, 4f);
                if (ui.DrawInvisibleBtn(r)) { run.PickCard(i); return; }

                // Rarity banner at top
                Rect rb = new Rect(r.x + 24f, r.y + 20f, r.width - 48f, 34f);
                PixelUiKit.RectFill(rb, new Color(0f, 0f, 0f, 0.35f));
                ui.DrawLabel(rb, Loc.T("rar_" + (int)c.rarity), 19, rc, TextAnchor.MiddleCenter, true);

                // Large icon crest
                Rect icFrame = new Rect(r.x + (r.width - 116f) * 0.5f, r.y + 74f, 116f, 116f);
                PixelUiKit.BevelPanel(icFrame, new Color(0.06f, 0.05f, 0.10f, 0.95f), rc, 3f, false);
                PixelUiKit.DrawIcon(c.iconKey, new Rect(icFrame.x + 18f, icFrame.y + 18f, 80f, 80f));

                // Card Title
                ui.DrawLabel(new Rect(r.x + 18f, r.y + 208f, r.width - 36f, 44f), Loc.T(c.titleKey), 28, Color.white, TextAnchor.MiddleCenter, true);

                // Level / Stat Pill
                string subBadge = c.weaponIdx >= 0
                    ? (c.nextLevel == 1 ? Loc.T("c_new_wep") : Loc.F("c_lv_up", c.nextLevel - 1, c.nextLevel))
                    : Loc.F("c_bonus_val", Mathf.RoundToInt(c.value));
                Rect sb = new Rect(r.x + 56f, r.y + 258f, r.width - 112f, 32f);
                PixelUiKit.RectFill(sb, new Color(0f, 0f, 0f, 0.4f));
                ui.DrawLabel(sb, subBadge, 18, PixelUiKit.GoldLight, TextAnchor.MiddleCenter, true);

                // Description
                string desc = c.weaponIdx >= 0 ? Loc.T(c.descKey) : Loc.F(c.descKey, Mathf.RoundToInt(c.value));
                ui.DrawLabelWrap(new Rect(r.x + 26f, r.y + 306f, r.width - 52f, 116f), desc, 21, new Color(0.92f, 0.93f, 0.98f, 0.94f));

                // Hotkey CTA button at card footer
                Rect cta = new Rect(r.x + 36f, r.yMax - 64f, r.width - 72f, 44f);
                PixelUiKit.BevelPanel(cta, hover ? rc : new Color(0.14f, 0.12f, 0.20f, 0.95f), rc, 2f, false);
                ui.DrawLabel(cta, Loc.F("draft_pick_key", i + 1), 20, hover ? Cfg.Hex("120e1c") : Color.white, TextAnchor.MiddleCenter, true);
            }

            // Reroll button below cards
            bool canReroll = run.RunGold >= run.RerollCost;
            Rect rr = new Rect(vw * 0.5f - 190f, y0 + ch + 34f, 380f, 54f);
            PixelUiKit.BevelPanel(rr, canReroll ? new Color(0.24f, 0.18f, 0.10f, 0.96f) : new Color(0.12f, 0.11f, 0.16f, 0.9f), canReroll ? PixelUiKit.GoldRim : Cfg.Hex("4c485c"), 2.5f, false);
            if (ui.DrawInvisibleBtn(rr) && canReroll) run.RerollDraft();
            ui.DrawLabel(rr, Loc.F("draft_reroll", run.RerollCost), 22, canReroll ? PixelUiKit.GoldLight : new Color(0.58f, 0.58f, 0.64f, 1f), TextAnchor.MiddleCenter, true);
        }

        // ------------------------------------------------------------------ RUN SUMMARY MODAL
        void DrawRunSummaryModal(GameUI ui, float vw, float vh)
        {
            RunProgression run = g.Run;
            ui.DrawModalBackdrop(vw, vh, new Color(0.02f, 0.015f, 0.04f, 0.82f));
            float w = 680f, h = 580f;
            float x = (vw - w) * 0.5f, y = (vh - h) * 0.5f;
            Color rim = run.Victory ? PixelUiKit.GoldLight : Cfg.Hex("f05264");
            PixelUiKit.BevelPanel(new Rect(x, y, w, h), new Color(0.095f, 0.085f, 0.14f, 0.98f), rim, 4f);

            ui.DrawLabel(new Rect(x, y + 26f, w, 60f), Loc.T(run.Victory ? "rl_win_title" : "rl_lose_title"), 48, rim, TextAnchor.MiddleCenter, true);
            ui.DrawLabel(new Rect(x, y + 86f, w, 34f), Loc.T(run.Victory ? "rl_win_sub" : "rl_lose_sub"), 22, new Color(0.90f, 0.90f, 0.96f, 0.85f), TextAnchor.MiddleCenter);

            string[,] rows = {
                { Loc.T("rl_st_time"), FormatTime(run.RunTime) },
                { Loc.T("rl_st_wave"), run.Wave.ToString() },
                { Loc.T("rl_st_level"), "LV " + run.Level },
                { Loc.T("rl_st_kills"), run.Kills.ToString() },
                { Loc.T("rl_st_combo"), run.MaxCombo + "x" },
                { Loc.T("rl_st_gold"), "+" + run.RunGold + " " + Loc.T("rl_gold_word") }
            };
            float ry = y + 142f;
            for (int i = 0; i < 6; i++)
            {
                Rect rowR = new Rect(x + 48f, ry + i * 48f, w - 96f, 40f);
                PixelUiKit.RectFill(rowR, new Color(1f, 1f, 1f, i % 2 == 0 ? 0.05f : 0.02f));
                ui.DrawLabel(new Rect(rowR.x + 16f, rowR.y, 280f, 40f), rows[i, 0], 23, new Color(0.84f, 0.86f, 0.92f, 0.92f), TextAnchor.MiddleLeft);
                ui.DrawLabel(new Rect(rowR.xMax - 240f, rowR.y, 224f, 40f), rows[i, 1], 24, i == 5 ? PixelUiKit.GoldLight : Color.white, TextAnchor.MiddleRight, true);
            }

            Rect r1 = new Rect(x + 48f, y + h - 102f, 276f, 68f);
            PixelUiKit.BevelPanel(r1, new Color(0.82f, 0.50f, 0.14f, 1f), PixelUiKit.GoldLight, 3f, false);
            if (ui.DrawInvisibleBtn(r1)) g.StartArenaRun();
            ui.DrawLabel(r1, Loc.T("rl_retry"), 28, Cfg.Hex("181006"), TextAnchor.MiddleCenter, true);

            Rect r2 = new Rect(x + w - 48f - 284f, y + h - 102f, 284f, 68f);
            PixelUiKit.BevelPanel(r2, new Color(0.18f, 0.14f, 0.28f, 0.96f), Cfg.Hex("c47cff"), 3f, false);
            if (ui.DrawInvisibleBtn(r2)) { MetaShopOpen = true; g.BackToTitle(); }
            ui.DrawLabel(r2, Loc.T("rl_to_meta"), 20, Cfg.Hex("f2d8ff"), TextAnchor.MiddleCenter, true);
        }

        public static string FormatTime(float sec)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(sec));
            return string.Format("{0:00}:{1:00}", s / 60, s % 60);
        }
    }
}
