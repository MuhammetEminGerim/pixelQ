using System;
using UnityEngine;

namespace Filiz
{
    public enum ModalKind { None, Crate, Workbench, Npc, Collection }

    /// <summary>LIFE-01: Shared chill modal renderer for Shipping Crate and Workbench Crafting (clean blockers, zero HUD bleed).</summary>
    public class ModalUI
    {
        public ModalKind Active { get; private set; }
        public bool IsOpen { get { return Active != ModalKind.None; } }

        GameBootstrap g;
        float scrollY;

        static readonly Color ColDim = new Color(0.02f, 0.025f, 0.04f, 0.62f);
        static readonly Color ColBg = new Color(0.085f, 0.078f, 0.105f, 0.97f);
        static readonly Color ColRow = new Color(0.135f, 0.128f, 0.165f, 0.94f);
        static readonly Color ColBtn = new Color(0.22f, 0.21f, 0.27f, 0.95f);
        static readonly Color ColGo = new Color(0.26f, 0.44f, 0.28f, 0.96f);
        static readonly Color ColGold = new Color(0.96f, 0.78f, 0.34f, 1f);
        static readonly Color ColText = new Color(1f, 0.96f, 0.88f, 1f);
        static readonly Color ColSub = new Color(1f, 0.96f, 0.88f, 0.72f);
        static readonly Color ColGreen = new Color(0.62f, 0.92f, 0.62f, 1f);
        static readonly Color ColRed = new Color(1f, 0.52f, 0.46f, 1f);

        public void Init(GameBootstrap game) { g = game; }

        public void Open(ModalKind kind)
        {
            Active = kind;
            scrollY = 0f;
            if (g != null && g.Player != null)
            {
                g.Player.CancelBuild();
                g.Player.CancelAuto();
            }
            if (g != null) g.Sfx("click", 0.7f);
        }

        public void Close()
        {
            if (Active == ModalKind.None) return;
            Active = ModalKind.None;
            if (g != null) g.Sfx("click", 0.55f);
        }

        public void Draw(GameUI ui, float vw, float vh)
        {
            if (!IsOpen || g == null || ui == null) return;
            ui.DrawModalBackdrop(vw, vh, ColDim);

            float wheel = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(wheel) > 0.001f) scrollY = Mathf.Max(0f, scrollY - wheel * 160f);

            if (Active == ModalKind.Crate) DrawCrate(ui, vw, vh);
            else if (Active == ModalKind.Workbench) DrawWorkbench(ui, vw, vh);
            else if (Active == ModalKind.Npc) NpcDialogUI.Draw(g, ui, vw, vh, ref scrollY);
            else if (Active == ModalKind.Collection) CollectionUI.Draw(g, ui, vw, vh, ref scrollY);
        }

        void DrawCrate(GameUI ui, float vw, float vh)
        {
            float w = 860f, h = 760f, x = (vw - w) * 0.5f, y = (vh - h) * 0.5f;
            ui.DrawBox(new Rect(x, y, w, h), ColBg, ColGold, 2.5f);
            ui.DrawLabel(new Rect(x + 32f, y + 20f, 540f, 44f), Loc.T("crate_title"), 34, ColGold, TextAnchor.MiddleLeft, true);
            ui.DrawLabel(new Rect(x + 32f, y + 62f, 640f, 28f), Loc.T("crate_sub"), 20, ColSub);
            if (ui.DrawBtn(new Rect(x + w - 186f, y + 22f, 156f, 46f), Loc.T("btn_close"), 20, ColBtn, ColText)) { Close(); return; }

            // Pending gold banner + current gold
            Rect bar = new Rect(x + 28f, y + 102f, w - 56f, 50f);
            ui.DrawBox(bar, new Color(0.14f, 0.12f, 0.08f, 0.95f), new Color(0.96f, 0.78f, 0.34f, 0.35f), 1.5f);
            ui.DrawIcon("gold", new Rect(bar.x + 14f, bar.y + 9f, 32f, 32f));
            ui.DrawLabel(new Rect(bar.x + 54f, bar.y, 440f, 50f), Loc.F("crate_pending", g.Economy.PendingGold), 23, ColGold, TextAnchor.MiddleLeft, true);
            ui.DrawLabel(new Rect(bar.xMax - 250f, bar.y, 232f, 50f), Loc.T("res_gold") + ": " + g.Inv.gold, 23, ColText, TextAnchor.MiddleRight, true);

            float listY = y + 168f, listH = h - 196f;
            float rowH = 68f, gap = 10f;
            int shown = 0;
            for (int i = 0; i < EconomySystem.Catalog.Length; i++)
            {
                ItemDef d = EconomySystem.Catalog[i];
                int cnt = g.Economy.GetCount(d.id);
                if (cnt <= 0) continue;
                float ry = listY + shown * (rowH + gap) - scrollY;
                shown++;
                if (ry < listY - 2f || ry + rowH > listY + listH + 2f) continue;
                Rect r = new Rect(x + 28f, ry, w - 56f, rowH);
                ui.DrawBox(r, ColRow, new Color(1f, 0.96f, 0.88f, 0.10f), 1f);
                ui.DrawIcon(d.icon, new Rect(r.x + 14f, r.y + 14f, 40f, 40f));
                int price = g.Economy.UnitPrice(d.id);
                ui.DrawLabel(new Rect(r.x + 68f, r.y + 6f, 260f, 32f), g.Economy.ItemName(d.id) + "  ×" + cnt, 24, ColText, TextAnchor.MiddleLeft, true);
                ui.DrawLabel(new Rect(r.x + 68f, r.y + 36f, 260f, 24f), price + " " + Loc.T("res_gold") + (Loc.Cur == Lang.TR ? " / adet" : " / ea"), 18, ColGold);

                if (ui.DrawBtn(new Rect(r.xMax - 368f, r.y + 12f, 108f, 44f), Loc.T("btn_ship1"), 19, ColGo, ColText)) g.Economy.ShipItem(d.id, 1);
                if (ui.DrawBtn(new Rect(r.xMax - 250f, r.y + 12f, 100f, 44f), Loc.T("btn_shipall"), 19, ColGo, ColText)) g.Economy.ShipItem(d.id, cnt);
                if (ui.DrawBtn(new Rect(r.xMax - 140f, r.y + 12f, 126f, 44f), Loc.T("btn_sellnow"), 19, new Color(0.56f, 0.42f, 0.14f, 0.96f), ColText)) g.Economy.SellNow(d.id, cnt);
            }
            if (shown == 0)
            {
                ui.DrawLabel(new Rect(x + 40f, listY + 60f, w - 80f, 60f), Loc.T("crate_empty"), 24, ColSub, TextAnchor.MiddleCenter);
            }
            float maxScroll = Mathf.Max(0f, shown * (rowH + gap) - listH);
            scrollY = Mathf.Clamp(scrollY, 0f, maxScroll);
        }

        void DrawWorkbench(GameUI ui, float vw, float vh)
        {
            float w = 920f, h = 790f, x = (vw - w) * 0.5f, y = (vh - h) * 0.5f;
            ui.DrawBox(new Rect(x, y, w, h), ColBg, ColGold, 2.5f);
            ui.DrawLabel(new Rect(x + 32f, y + 20f, 640f, 44f), Loc.T("wb_title"), 33, ColGold, TextAnchor.MiddleLeft, true);
            ui.DrawLabel(new Rect(x + 32f, y + 62f, 640f, 28f), Loc.T("wb_sub"), 20, ColSub);
            if (ui.DrawBtn(new Rect(x + w - 186f, y + 22f, 156f, 46f), Loc.T("btn_close"), 20, ColBtn, ColText)) { Close(); return; }

            float listY = y + 108f, listH = h - 134f;
            float rowH = 84f, gap = 10f;
            int shown = 0;
            for (int i = 0; i < CraftingSystem.Recipes.Length; i++)
            {
                CraftRecipe rcp = CraftingSystem.Recipes[i];
                if (!g.Crafting.IsUnlocked(rcp)) continue;
                float ry = listY + shown * (rowH + gap) - scrollY;
                shown++;
                if (ry < listY - 2f || ry + rowH > listY + listH + 2f) continue;

                bool done = g.Crafting.IsAlreadyDone(rcp);
                bool can = g.Crafting.CanAfford(rcp);
                Rect r = new Rect(x + 28f, ry, w - 56f, rowH);
                ui.DrawBox(r, ColRow, can ? new Color(0.62f, 0.92f, 0.62f, 0.25f) : new Color(1f, 0.96f, 0.88f, 0.08f), 1.5f);
                ui.DrawIcon(rcp.icon, new Rect(r.x + 14f, r.y + 18f, 48f, 48f));
                ui.DrawLabel(new Rect(r.x + 76f, r.y + 6f, 460f, 30f), Loc.T(rcp.nameKey), 24, ColText, TextAnchor.MiddleLeft, true);
                ui.DrawLabel(new Rect(r.x + 76f, r.y + 34f, 610f, 22f), Loc.T(rcp.descKey), 17, ColSub);

                // Cost line
                float cx = r.x + 76f, cy = r.y + 57f;
                DrawCost(ui, ref cx, cy, rcp.wood, g.Inv.wood, Loc.T("res_wood"));
                DrawCost(ui, ref cx, cy, rcp.stone, g.Inv.stone, Loc.T("res_stone"));
                DrawCost(ui, ref cx, cy, rcp.fiber, g.Inv.fiber, Loc.T("res_fiber"));
                DrawCost(ui, ref cx, cy, rcp.gold, g.Inv.gold, Loc.T("res_gold"));

                Rect br = new Rect(r.xMax - 156f, r.y + 18f, 140f, 48f);
                if (done)
                {
                    ui.DrawBox(br, new Color(0.18f, 0.24f, 0.19f, 0.9f), ColGreen, 1.5f);
                    ui.DrawLabel(br, Loc.T("btn_owned"), 20, ColGreen, TextAnchor.MiddleCenter, true);
                }
                else
                {
                    string lbl = (rcp.kind == CraftKind.UpgradeCabin || rcp.kind == CraftKind.UpgradeFarmhouse) ? Loc.T("btn_upgrade") : Loc.T("btn_craft");
                    Color bg = can ? ColGo : new Color(0.2f, 0.18f, 0.22f, 0.85f);
                    if (ui.DrawBtn(br, lbl, 21, bg, can ? ColText : ColSub)) g.Crafting.Craft(rcp);
                }
            }
            float maxScroll = Mathf.Max(0f, shown * (rowH + gap) - listH);
            scrollY = Mathf.Clamp(scrollY, 0f, maxScroll);
        }

        void DrawCost(GameUI ui, ref float cx, float cy, int need, int have, string label)
        {
            if (need <= 0) return;
            string tx = need + " " + label;
            ui.DrawLabel(new Rect(cx, cy, 200f, 22f), tx, 17, have >= need ? ColGreen : ColRed, TextAnchor.MiddleLeft, true);
            cx += ui.MeasureText(tx, 17, true) + 18f;
        }
    }
}
