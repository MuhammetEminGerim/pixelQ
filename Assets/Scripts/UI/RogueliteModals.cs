using UnityEngine;

namespace Filiz
{
    /// <summary>Steam-grade Roguelite Modals: Meta Shop, Achievements, Settings/Pause, Jackpot Chest & Per-Weapon DPS Summary.</summary>
    public static class RogueliteModals
    {
        // ------------------------------------------------------------------ META UPGRADE SHOP
        public static void DrawMetaShop(GameBootstrap g, RogueliteUI host, GameUI ui, float vw, float vh)
        {
            ui.DrawModalBackdrop(vw, vh, new Color(0.02f, 0.02f, 0.05f, 0.80f));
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
            if (ui.DrawInvisibleBtn(closeR)) { host.MetaShopOpen = false; g.Sfx("click", 0.6f); }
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
                PixelUiKit.DrawIcon(RogueliteUI.MetaIcons[i], new Rect(r.x + 18f, r.y + 18f, 56f, 56f));
                ui.DrawLabel(new Rect(r.x + 86f, r.y + 14f, r.width - 104f, 34f), Loc.T("m_stat_" + i), 24, Color.white, TextAnchor.MiddleLeft, true);
                ui.DrawLabelWrap(new Rect(r.x + 86f, r.y + 48f, r.width - 104f, 48f), Loc.T("m_stat_" + i + "_d"), 18, new Color(0.84f, 0.86f, 0.94f, 0.9f));

                for (int p = 0; p < MetaProgression.MaxRank; p++)
                    PixelUiKit.RectFill(new Rect(r.x + 22f + p * 34f, r.y + 124f, 26f, 18f), p < rank ? PixelUiKit.GoldLight : new Color(0.06f, 0.05f, 0.09f, 0.9f));

                Rect buyR = new Rect(r.xMax - 186f, r.y + 110f, 166f, 48f);
                Color bBg = maxed ? new Color(0.18f, 0.24f, 0.16f, 0.95f) : (can ? new Color(0.76f, 0.50f, 0.14f, 1f) : new Color(0.18f, 0.17f, 0.22f, 0.9f));
                PixelUiKit.BevelPanel(buyR, bBg, maxed ? Cfg.Hex("78f098") : (can ? PixelUiKit.GoldLight : Cfg.Hex("4e4a5e")), 2f, false);
                if (ui.DrawInvisibleBtn(buyR) && can && g.Meta.Buy(ms)) g.Sfx("grow", 0.9f);
                ui.DrawLabel(buyR, maxed ? "MAX" : Loc.F("rl_buy_cost", cost), 21, maxed ? Cfg.Hex("a4ffbc") : (can ? Cfg.Hex("181006") : new Color(0.62f, 0.62f, 0.68f, 1f)), TextAnchor.MiddleCenter, true);
            }
        }

        // ------------------------------------------------------------------ ACHIEVEMENTS MODAL
        public static void DrawAchievements(GameBootstrap g, RogueliteUI host, GameUI ui, float vw, float vh)
        {
            ui.DrawModalBackdrop(vw, vh, new Color(0.02f, 0.02f, 0.05f, 0.82f));
            float w = 1080f, h = 800f;
            float x = (vw - w) * 0.5f, y = (vh - h) * 0.5f;
            PixelUiKit.BevelPanel(new Rect(x, y, w, h), new Color(0.095f, 0.085f, 0.145f, 0.98f), PixelUiKit.GoldRim, 4f);

            int done = g.Achievements != null ? g.Achievements.UnlockedCount : 0;
            ui.DrawLabel(new Rect(x + 32f, y + 22f, 640f, 46f), Loc.T("ach_title") + "  (" + done + " / " + AchievementSystem.Count + ")", 32, PixelUiKit.GoldLight, TextAnchor.MiddleLeft, true);

            Rect closeR = new Rect(x + w - 150f, y + 24f, 120f, 44f);
            PixelUiKit.BevelPanel(closeR, new Color(0.24f, 0.14f, 0.18f, 0.96f), Cfg.Hex("e86878"), 2f, false);
            if (ui.DrawInvisibleBtn(closeR)) { host.AchievementsOpen = false; g.Sfx("click", 0.6f); }
            ui.DrawLabel(closeR, Loc.T("close_btn"), 21, Color.white, TextAnchor.MiddleCenter, true);

            float cw = 496f, ch = 122f, gx = 24f, gy = 14f;
            float sx = x + 32f, sy = y + 92f;
            for (int i = 0; i < AchievementSystem.Count; i++)
            {
                AchievementDef a = AchievementSystem.All[i];
                bool ok = g.Achievements != null && g.Achievements.IsUnlocked(a.id);
                int col = i % 2, row = i / 2;
                Rect r = new Rect(sx + col * (cw + gx), sy + row * (ch + gy), cw, ch);
                PixelUiKit.BevelPanel(r, ok ? new Color(0.17f, 0.14f, 0.22f, 0.96f) : new Color(0.08f, 0.075f, 0.11f, 0.9f), ok ? PixelUiKit.GoldLight : new Color(0.32f, 0.30f, 0.42f, 0.85f), 2.5f, false);
                PixelUiKit.DrawIcon(a.iconKey, new Rect(r.x + 16f, r.y + 24f, 68f, 68f), ok ? Color.white : new Color(0.4f, 0.4f, 0.48f, 0.45f));
                ui.DrawLabel(new Rect(r.x + 98f, r.y + 14f, r.width - 190f, 32f), Loc.T(a.titleKey), 22, ok ? PixelUiKit.GoldLight : new Color(0.72f, 0.74f, 0.82f, 0.85f), TextAnchor.MiddleLeft, true);
                ui.DrawLabelWrap(new Rect(r.x + 98f, r.y + 50f, r.width - 114f, 58f), Loc.T(a.descKey), 17, new Color(0.84f, 0.86f, 0.92f, ok ? 0.92f : 0.65f));
                ui.DrawLabel(new Rect(r.xMax - 92f, r.y + 14f, 76f, 30f), ok ? "✓" : "+" + a.goldReward + "g", 19, ok ? Cfg.Hex("72f29c") : PixelUiKit.GoldRim, TextAnchor.MiddleRight, true);
            }
        }

        // ------------------------------------------------------------------ SETTINGS / PAUSE MODAL
        public static void DrawSettingsModal(GameBootstrap g, RogueliteUI host, GameUI ui, float vw, float vh, bool isPause)
        {
            ui.DrawModalBackdrop(vw, vh, new Color(0.02f, 0.02f, 0.05f, 0.78f));
            float w = 660f, h = isPause ? 700f : 560f;
            float x = (vw - w) * 0.5f, y = (vh - h) * 0.5f;
            PixelUiKit.BevelPanel(new Rect(x, y, w, h), new Color(0.095f, 0.085f, 0.145f, 0.98f), PixelUiKit.GoldRim, 4f);

            ui.DrawLabel(new Rect(x, y + 20f, w, 52f), Loc.T(isPause ? "paused" : "set_title"), 38, PixelUiKit.GoldLight, TextAnchor.MiddleCenter, true);

            float ry = y + 92f;
            // Music & SFX step controls (- / bar / +)
            Settings.music = DrawVolRow(g, ui, x + 38f, ry, w - 76f, Loc.T("music_vol"), Settings.music);
            ry += 62f;
            Settings.sfx = DrawVolRow(g, ui, x + 38f, ry, w - 76f, Loc.T("sfx_vol"), Settings.sfx);
            ry += 72f;

            // Toggles: Screen Shake + Damage Numbers
            DrawToggleBtn(g, ui, new Rect(x + 38f, ry, 282f, 54f), Loc.T("set_shake") + ": " + Loc.T(Settings.screenShake ? "on" : "off"), Settings.screenShake, () => { Settings.screenShake = !Settings.screenShake; g.SaveSettings(); });
            DrawToggleBtn(g, ui, new Rect(x + w - 38f - 282f, ry, 282f, 54f), Loc.T("set_dmg") + ": " + Loc.T(Settings.showDmgNumbers ? "on" : "off"), Settings.showDmgNumbers, () => { Settings.showDmgNumbers = !Settings.showDmgNumbers; g.SaveSettings(); });
            ry += 68f;

            // Toggles: Language + Fullscreen
            DrawToggleBtn(g, ui, new Rect(x + 38f, ry, 282f, 54f), Loc.T("lang_btn"), true, () => ui.ToggleLangPublic());
            DrawToggleBtn(g, ui, new Rect(x + w - 38f - 282f, ry, 282f, 54f), Loc.T("fullscreen") + ": " + Loc.T(Settings.fullscreen ? "on" : "off"), Settings.fullscreen, () => g.ToggleFullscreen());
            ry += 84f;

            if (isPause)
            {
                Rect b1 = new Rect(x + 38f, ry, w - 76f, 62f);
                PixelUiKit.BevelPanel(b1, new Color(0.22f, 0.52f, 0.28f, 1f), Cfg.Hex("88ffa4"), 3f, false);
                if (ui.DrawInvisibleBtn(b1)) g.ResumeGame();
                ui.DrawLabel(b1, Loc.T("resume"), 28, Color.white, TextAnchor.MiddleCenter, true);

                ry += 76f;
                Rect b2 = new Rect(x + 38f, ry, 282f, 58f);
                PixelUiKit.BevelPanel(b2, new Color(0.76f, 0.48f, 0.14f, 1f), PixelUiKit.GoldLight, 3f, false);
                if (ui.DrawInvisibleBtn(b2)) g.StartArenaRun();
                ui.DrawLabel(b2, Loc.T("rl_retry"), 23, Cfg.Hex("181006"), TextAnchor.MiddleCenter, true);

                Rect b3 = new Rect(x + w - 38f - 282f, ry, 282f, 58f);
                PixelUiKit.BevelPanel(b3, new Color(0.26f, 0.14f, 0.20f, 0.96f), Cfg.Hex("ff7888"), 3f, false);
                if (ui.DrawInvisibleBtn(b3)) g.BackToTitle();
                ui.DrawLabel(b3, Loc.T("to_title"), 23, Color.white, TextAnchor.MiddleCenter, true);
            }
            else
            {
                Rect closeR = new Rect(x + (w - 260f) * 0.5f, y + h - 86f, 260f, 58f);
                PixelUiKit.BevelPanel(closeR, new Color(0.24f, 0.18f, 0.34f, 0.96f), PixelUiKit.GoldLight, 3f, false);
                if (ui.DrawInvisibleBtn(closeR)) { host.SettingsOpen = false; g.Sfx("click", 0.6f); }
                ui.DrawLabel(closeR, Loc.T("close_btn"), 24, Color.white, TextAnchor.MiddleCenter, true);
            }
        }

        static float DrawVolRow(GameBootstrap g, GameUI ui, float x, float y, float w, string label, float val)
        {
            ui.DrawLabel(new Rect(x, y, 160f, 44f), label, 22, Color.white, TextAnchor.MiddleLeft, true);
            Rect minusR = new Rect(x + 168f, y + 4f, 44f, 36f);
            PixelUiKit.BevelPanel(minusR, PixelUiKit.PanelInner, PixelUiKit.GoldDark, 2f, false);
            if (ui.DrawInvisibleBtn(minusR)) { val = Mathf.Clamp01(Mathf.Round((val - 0.1f) * 10f) * 0.1f); g.SaveSettings(); g.Sfx("click", 0.6f); }
            ui.DrawLabel(minusR, "-", 26, Color.white, TextAnchor.MiddleCenter, true);

            PixelUiKit.GlowBar(new Rect(x + 222f, y + 10f, w - 354f, 24f), val, PixelUiKit.GoldRim, new Color(0.05f, 0.05f, 0.09f, 0.95f), PixelUiKit.GoldDark);

            Rect plusR = new Rect(x + w - 122f, y + 4f, 44f, 36f);
            PixelUiKit.BevelPanel(plusR, PixelUiKit.PanelInner, PixelUiKit.GoldDark, 2f, false);
            if (ui.DrawInvisibleBtn(plusR)) { val = Mathf.Clamp01(Mathf.Round((val + 0.1f) * 10f) * 0.1f); g.SaveSettings(); g.Sfx("click", 0.6f); }
            ui.DrawLabel(plusR, "+", 26, Color.white, TextAnchor.MiddleCenter, true);

            ui.DrawLabel(new Rect(x + w - 72f, y, 72f, 44f), Mathf.RoundToInt(val * 100f) + "%", 21, PixelUiKit.GoldLight, TextAnchor.MiddleRight, true);
            return val;
        }

        static void DrawToggleBtn(GameBootstrap g, GameUI ui, Rect r, string label, bool on, System.Action act)
        {
            PixelUiKit.BevelPanel(r, on ? new Color(0.15f, 0.24f, 0.20f, 0.96f) : PixelUiKit.PanelBg, on ? Cfg.Hex("72f29c") : Cfg.Hex("5a566e"), 2.5f, false);
            if (ui.DrawInvisibleBtn(r)) { act(); g.Sfx("click", 0.65f); }
            ui.DrawLabel(r, label, 19, on ? Cfg.Hex("c8ffd8") : Color.white, TextAnchor.MiddleCenter, true);
        }

        // ------------------------------------------------------------------ JACKPOT CHEST REVEAL MODAL
        public static void DrawChestJackpot(GameBootstrap g, GameUI ui, float vw, float vh)
        {
            RunProgression run = g.Run;
            ui.DrawModalBackdrop(vw, vh, new Color(0.03f, 0.015f, 0.05f, 0.82f));
            float w = 920f, h = 610f;
            float x = (vw - w) * 0.5f, y = (vh - h) * 0.5f;
            Color rim = Color.Lerp(PixelUiKit.GoldRim, PixelUiKit.GoldLight, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f));
            PixelUiKit.BevelPanel(new Rect(x, y, w, h), new Color(0.11f, 0.08f, 0.14f, 0.98f), rim, 5f);

            PixelUiKit.DrawIcon("ic_chest", new Rect(x + (w - 96f) * 0.5f, y + 22f, 96f, 96f));
            ui.DrawLabel(new Rect(x, y + 122f, w, 52f), Loc.T("chest_jackpot_t"), 42, PixelUiKit.GoldLight, TextAnchor.MiddleCenter, true);
            ui.DrawLabel(new Rect(x, y + 174f, w, 30f), Loc.T("chest_jackpot_s"), 20, new Color(0.92f, 0.90f, 0.98f, 0.88f), TextAnchor.MiddleCenter);

            int cnt = run.ChestRewards.Count;
            float cw = 256f, ch = 264f, gap = 26f;
            float totalW = cnt * cw + Mathf.Max(0, cnt - 1) * gap;
            float rx0 = x + (w - totalW) * 0.5f, ry0 = y + 220f;
            for (int i = 0; i < cnt; i++)
            {
                ChestRewardItem it = run.ChestRewards[i];
                Rect r = new Rect(rx0 + i * (cw + gap), ry0, cw, ch);
                Color rc = PixelUiKit.RarityColor(it.rarity);
                PixelUiKit.BevelPanel(r, PixelUiKit.RarityBg(it.rarity), rc, 3.5f, false);
                PixelUiKit.DrawIcon(it.iconKey, new Rect(r.x + (cw - 96f) * 0.5f, r.y + 24f, 96f, 96f));
                ui.DrawLabel(new Rect(r.x + 12f, r.y + 134f, cw - 24f, 52f), it.title, 21, Color.white, TextAnchor.MiddleCenter, true);
                Rect b = new Rect(r.x + 28f, r.y + 198f, cw - 56f, 36f);
                PixelUiKit.RectFill(b, new Color(0f, 0f, 0f, 0.42f));
                ui.DrawLabel(b, it.subtitle, 19, rc, TextAnchor.MiddleCenter, true);
            }

            Rect claimR = new Rect(x + (w - 340f) * 0.5f, y + h - 88f, 340f, 62f);
            PixelUiKit.BevelPanel(claimR, new Color(0.86f, 0.54f, 0.14f, 1f), PixelUiKit.GoldLight, 3.5f, false);
            if (ui.DrawInvisibleBtn(claimR)) run.CloseJackpotChest();
            ui.DrawLabel(claimR, Loc.T("chest_claim"), 28, Cfg.Hex("181006"), TextAnchor.MiddleCenter, true);
        }

        // ------------------------------------------------------------------ RUN SUMMARY + DPS BREAKDOWN
        public static void DrawRunSummary(GameBootstrap g, RogueliteUI host, GameUI ui, float vw, float vh)
        {
            RunProgression run = g.Run;
            ui.DrawModalBackdrop(vw, vh, new Color(0.02f, 0.015f, 0.04f, 0.84f));
            float w = 1080f, h = 660f;
            float x = (vw - w) * 0.5f, y = (vh - h) * 0.5f;
            Color rim = run.Victory ? PixelUiKit.GoldLight : Cfg.Hex("f05264");
            PixelUiKit.BevelPanel(new Rect(x, y, w, h), new Color(0.095f, 0.085f, 0.14f, 0.98f), rim, 4f);

            ui.DrawLabel(new Rect(x, y + 22f, w, 58f), Loc.T(run.Victory ? "rl_win_title" : "rl_lose_title"), 46, rim, TextAnchor.MiddleCenter, true);
            ui.DrawLabel(new Rect(x, y + 80f, w, 32f), Loc.T(run.Victory ? "rl_win_sub" : "rl_lose_sub"), 21, new Color(0.90f, 0.90f, 0.96f, 0.85f), TextAnchor.MiddleCenter);

            // Left Column: Run Stats
            float lx = x + 36f, lw = 470f, ry = y + 132f;
            string[,] rows = {
                { Loc.T("rl_st_time"), RogueliteUI.FormatTime(run.RunTime) },
                { Loc.T("rl_st_wave"), run.Wave.ToString() },
                { Loc.T("rl_st_level"), "LV " + run.Level },
                { Loc.T("rl_st_kills"), run.Kills.ToString() },
                { Loc.T("rl_st_combo"), run.MaxCombo + "x" },
                { Loc.T("rl_st_gold"), "+" + run.RunGold + " " + Loc.T("rl_gold_word") }
            };
            for (int i = 0; i < 6; i++)
            {
                Rect rowR = new Rect(lx, ry + i * 54f, lw, 44f);
                PixelUiKit.RectFill(rowR, new Color(1f, 1f, 1f, i % 2 == 0 ? 0.06f : 0.025f));
                ui.DrawLabel(new Rect(rowR.x + 16f, rowR.y, 240f, 44f), rows[i, 0], 21, new Color(0.84f, 0.86f, 0.92f, 0.92f), TextAnchor.MiddleLeft);
                ui.DrawLabel(new Rect(rowR.xMax - 210f, rowR.y, 194f, 44f), rows[i, 1], 22, i == 5 ? PixelUiKit.GoldLight : Color.white, TextAnchor.MiddleRight, true);
            }

            // Right Column: Per-Weapon Damage & DPS Breakdown Chart!
            float dx = x + 520f, dw = 524f;
            PixelUiKit.BevelPanel(new Rect(dx, ry, dw, 336f), new Color(0.07f, 0.065f, 0.11f, 0.95f), PixelUiKit.GoldDark, 2.5f, false);
            ui.DrawLabel(new Rect(dx + 16f, ry + 10f, dw - 32f, 32f), Loc.T("rl_dps_title"), 22, PixelUiKit.GoldLight, TextAnchor.MiddleLeft, true);

            long maxDmg = 1;
            for (int i = 0; i < RunProgression.WeaponCount; i++) if (run.WeaponDamage[i] > maxDmg) maxDmg = run.WeaponDamage[i];
            float durSec = Mathf.Max(1f, run.RunTime);
            Color[] barCols = { Cfg.Hex("ffca3a"), Cfg.Hex("54e4ff"), Cfg.Hex("68b8ff"), Cfg.Hex("ff6c34"), Cfg.Hex("f8b838"), Cfg.Hex("c46cff") };

            for (int i = 0; i < RunProgression.WeaponCount; i++)
            {
                float by = ry + 48f + i * 46f;
                int lv = run.WeaponLv[i];
                long dmg = run.WeaponDamage[i];
                float dps = dmg / durSec;
                PixelUiKit.DrawIcon(RogueliteUI.WeaponIcons[i], new Rect(dx + 14f, by + 5f, 34f, 34f), lv > 0 ? Color.white : new Color(1f, 1f, 1f, 0.22f));
                ui.DrawLabel(new Rect(dx + 56f, by, 230f, 22f), run.WeaponDisplayName(i), 18, lv >= RunProgression.MaxWeaponLv ? PixelUiKit.GoldLight : (lv > 0 ? Color.white : new Color(0.55f, 0.55f, 0.62f, 0.7f)), TextAnchor.MiddleLeft, true);
                ui.DrawLabel(new Rect(dx + dw - 200f, by, 184f, 22f), dmg + " (" + dps.ToString("0.0") + "/s)", 18, Cfg.Hex("e4ecf8"), TextAnchor.MiddleRight);
                PixelUiKit.GlowBar(new Rect(dx + 56f, by + 24f, dw - 72f, 13f), (float)dmg / maxDmg, barCols[i], new Color(0.04f, 0.04f, 0.07f, 0.95f), new Color(0.24f, 0.22f, 0.32f, 0.8f));
            }

            // Footer CTA buttons
            Rect r1 = new Rect(x + (w - 640f) * 0.5f, y + h - 98f, 300f, 68f);
            PixelUiKit.BevelPanel(r1, new Color(0.84f, 0.52f, 0.14f, 1f), PixelUiKit.GoldLight, 3.5f, false);
            if (ui.DrawInvisibleBtn(r1)) g.StartArenaRun();
            ui.DrawLabel(r1, Loc.T("rl_retry"), 28, Cfg.Hex("181006"), TextAnchor.MiddleCenter, true);

            Rect r2 = new Rect(r1.xMax + 40f, y + h - 98f, 300f, 68f);
            PixelUiKit.BevelPanel(r2, new Color(0.18f, 0.14f, 0.28f, 0.96f), Cfg.Hex("c47cff"), 3.5f, false);
            if (ui.DrawInvisibleBtn(r2)) { host.MetaShopOpen = true; g.BackToTitle(); }
            ui.DrawLabel(r2, Loc.T("rl_to_meta"), 21, Cfg.Hex("f2d8ff"), TextAnchor.MiddleCenter, true);
        }
    }
}
