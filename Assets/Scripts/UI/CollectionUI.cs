using UnityEngine;

namespace Filiz
{
    /// <summary>LIFE-03: Cozy Collection Book modal (C key / HUD button) showing discovered items & permanent bonuses.</summary>
    public static class CollectionUI
    {
        static readonly Color ColBg = new Color(0.085f, 0.078f, 0.105f, 0.97f);
        static readonly Color ColCard = new Color(0.14f, 0.135f, 0.175f, 0.95f);
        static readonly Color ColLock = new Color(0.095f, 0.092f, 0.12f, 0.90f);
        static readonly Color ColBtn = new Color(0.22f, 0.21f, 0.27f, 0.95f);
        static readonly Color ColGold = new Color(0.96f, 0.78f, 0.34f, 1f);
        static readonly Color ColText = new Color(1f, 0.96f, 0.88f, 1f);
        static readonly Color ColSub = new Color(1f, 0.96f, 0.88f, 0.68f);
        static readonly Color ColGreen = new Color(0.62f, 0.92f, 0.62f, 1f);

        public static void Draw(GameBootstrap g, GameUI ui, float vw, float vh, ref float scrollY)
        {
            if (g == null || g.Collection == null) return;
            float w = 1040f, h = 830f, x = (vw - w) * 0.5f, y = (vh - h) * 0.5f;
            ui.DrawBox(new Rect(x, y, w, h), ColBg, ColGold, 2.5f);
            ui.DrawIcon("book", new Rect(x + 28f, y + 20f, 44f, 44f));
            ui.DrawLabel(new Rect(x + 84f, y + 16f, 520f, 40f), Loc.T("col_title"), 33, ColGold, TextAnchor.MiddleLeft, true);
            ui.DrawLabel(new Rect(x + 84f, y + 54f, 560f, 26f), Loc.F("col_count", g.Collection.DiscoveredCount, g.Collection.TotalCount), 20, ColSub);
            if (ui.DrawBtn(new Rect(x + w - 186f, y + 22f, 156f, 46f), Loc.T("btn_close"), 20, ColBtn, ColText)) { g.Modal.Close(); return; }

            // Permanent passive milestones bar
            int cnt = g.Collection.DiscoveredCount;
            Rect mb = new Rect(x + 28f, y + 92f, w - 56f, 48f);
            ui.DrawBox(mb, new Color(0.11f, 0.14f, 0.12f, 0.95f), new Color(0.62f, 0.92f, 0.62f, 0.28f), 1.5f);
            string[] perks = { "4: +10% " + Loc.T("res_gold"), "8: +12% " + Loc.T("col_spd"), "12: " + Loc.T("col_fish_b"), "16: +25% " + Loc.T("res_gold") };
            int[] reqs = { 4, 8, 12, 16 };
            float pw = (mb.width - 24f) / 4f;
            for (int i = 0; i < 4; i++)
            {
                bool on = cnt >= reqs[i];
                ui.DrawLabel(new Rect(mb.x + 12f + i * pw, mb.y, pw, 48f), (on ? "✓ " : "○ ") + perks[i], 18, on ? ColGreen : ColSub, TextAnchor.MiddleCenter, on);
            }

            // 4-column grid of all 22 items
            float listY = y + 154f, listH = h - 178f;
            const int cols = 4;
            float gap = 12f;
            float cw = (w - 56f - gap * (cols - 1)) / cols;
            float ch = 96f;
            int total = EconomySystem.Catalog.Length;
            int rows = (total + cols - 1) / cols;
            for (int i = 0; i < total; i++)
            {
                int r = i / cols, c = i % cols;
                float ry = listY + r * (ch + gap) - scrollY;
                if (ry < listY - 2f || ry + ch > listY + listH + 2f) continue;

                ItemDef d = EconomySystem.Catalog[i];
                bool found = g.Collection.IsDiscovered(d.id);
                Rect cr = new Rect(x + 28f + c * (cw + gap), ry, cw, ch);
                ui.DrawBox(cr, found ? ColCard : ColLock, found ? new Color(0.96f, 0.78f, 0.34f, 0.35f) : new Color(1f, 1f, 1f, 0.06f), 1.5f);
                if (found)
                {
                    ui.DrawIcon(d.icon, new Rect(cr.x + 12f, cr.y + 24f, 44f, 44f));
                    ui.DrawLabel(new Rect(cr.x + 64f, cr.y + 12f, cw - 72f, 28f), g.Economy.ItemName(d.id), 19, ColText, TextAnchor.MiddleLeft, true);
                    ui.DrawLabel(new Rect(cr.x + 64f, cr.y + 42f, cw - 72f, 22f), g.Economy.UnitPrice(d.id) + " " + Loc.T("res_gold"), 16, ColGold);
                    int have = g.Economy.GetCount(d.id);
                    ui.DrawLabel(new Rect(cr.x + 64f, cr.y + 64f, cw - 72f, 20f), Loc.F("col_bag", have), 15, ColSub);
                }
                else
                {
                    ui.DrawLabel(new Rect(cr.x + 16f, cr.y + 18f, cw - 32f, 34f), "???", 26, new Color(1f, 0.96f, 0.88f, 0.28f), TextAnchor.MiddleCenter, true);
                    ui.DrawLabel(new Rect(cr.x + 12f, cr.y + 54f, cw - 24f, 24f), Loc.T("col_cat_" + d.category), 15, ColSub, TextAnchor.MiddleCenter);
                }
            }
            float maxScroll = Mathf.Max(0f, rows * (ch + gap) - listH);
            scrollY = Mathf.Clamp(scrollY, 0f, maxScroll);
        }
    }
}
