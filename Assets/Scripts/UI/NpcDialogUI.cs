using UnityEngine;

namespace Filiz
{
    /// <summary>LIFE-02: Cozy NPC Dialogue, Quest Turn-In, and Traveling Merchant Shop panel.</summary>
    public static class NpcDialogUI
    {
        static readonly Color ColBg = new Color(0.085f, 0.078f, 0.105f, 0.97f);
        static readonly Color ColRow = new Color(0.135f, 0.128f, 0.165f, 0.94f);
        static readonly Color ColBtn = new Color(0.22f, 0.21f, 0.27f, 0.95f);
        static readonly Color ColGo = new Color(0.26f, 0.44f, 0.28f, 0.96f);
        static readonly Color ColGold = new Color(0.96f, 0.78f, 0.34f, 1f);
        static readonly Color ColText = new Color(1f, 0.96f, 0.88f, 1f);
        static readonly Color ColSub = new Color(1f, 0.96f, 0.88f, 0.74f);
        static readonly Color ColGreen = new Color(0.62f, 0.92f, 0.62f, 1f);
        static readonly Color ColRed = new Color(1f, 0.52f, 0.46f, 1f);

        public static void Draw(GameBootstrap g, GameUI ui, float vw, float vh, ref float scrollY)
        {
            if (g == null || g.Npcs == null || g.Npcs.ActiveNpc == null) return;
            NpcEntry npc = g.Npcs.ActiveNpc;
            bool isMerchant = npc.id == NpcId.Kerem;

            float w = isMerchant ? 940f : 780f;
            float h = isMerchant ? 856f : 500f;
            float x = (vw - w) * 0.5f, y = (vh - h) * 0.5f;

            ui.DrawBox(new Rect(x, y, w, h), ColBg, ColGold, 2.5f);
            string icon = npc.id == NpcId.Kerem ? "cabin" : npc.id == NpcId.Deniz ? "rod" : "book";
            ui.DrawIcon(icon, new Rect(x + 28f, y + 22f, 50f, 50f));
            ui.DrawLabel(new Rect(x + 90f, y + 18f, 460f, 38f), Loc.T(npc.nameKey), 33, ColGold, TextAnchor.MiddleLeft, true);
            ui.DrawLabel(new Rect(x + 90f, y + 54f, 460f, 26f), Loc.T(npc.roleKey), 19, ColSub);
            if (ui.DrawBtn(new Rect(x + w - 186f, y + 22f, 156f, 46f), Loc.T("btn_close"), 20, ColBtn, ColText)) { g.Modal.Close(); return; }

            // Dialogue quote box
            NpcQuest q = g.Npcs.GetActiveQuest(npc);
            Rect qBox = new Rect(x + 28f, y + 94f, w - 56f, 84f);
            ui.DrawBox(qBox, new Color(0.12f, 0.13f, 0.15f, 0.95f), new Color(1f, 0.96f, 0.88f, 0.14f), 1.5f);
            string line = Loc.T(q != null ? npc.greetKey : npc.doneKey);
            ui.DrawLabelWrap(new Rect(qBox.x + 18f, qBox.y + 12f, qBox.width - 36f, qBox.height - 20f), "“" + line + "”", 21, ColText);

            // Active Quest card (if any)
            float curY = qBox.yMax + 14f;
            if (q != null)
            {
                int prog = g.Npcs.QuestProgress(q), tgt = g.Npcs.QuestTarget(q);
                bool can = g.Npcs.CanComplete(q);
                Rect qr = new Rect(x + 28f, curY, w - 56f, 92f);
                ui.DrawBox(qr, new Color(0.14f, 0.15f, 0.12f, 0.95f), can ? ColGreen : new Color(0.96f, 0.78f, 0.34f, 0.35f), 2f);
                ui.DrawLabel(new Rect(qr.x + 18f, qr.y + 8f, qr.width - 210f, 30f), Loc.T("npc_req") + ": " + Loc.T(q.titleKey) + "  (" + Mathf.Min(prog, tgt) + "/" + tgt + ")", 22, ColGold, TextAnchor.MiddleLeft, true);
                ui.DrawLabel(new Rect(qr.x + 18f, qr.y + 38f, qr.width - 210f, 24f), Loc.T(q.descKey), 18, ColSub);
                ui.DrawLabel(new Rect(qr.x + 18f, qr.y + 62f, qr.width - 210f, 22f), Loc.F("npc_reward", q.rewardGold), 17, ColGreen, TextAnchor.MiddleLeft, true);

                Rect tb = new Rect(qr.xMax - 172f, qr.y + 20f, 154f, 52f);
                if (ui.DrawBtn(tb, Loc.T("btn_turnin"), 20, can ? ColGo : ColBtn, can ? ColText : ColSub))
                    g.Npcs.CompleteQuest(q);
                curY = qr.yMax + 14f;
            }

            // Extra cozy tip for Deniz / Mira
            if (!isMerchant)
            {
                string tipKey = npc.id == NpcId.Deniz ? "npc_deniz_tip" : "npc_mira_tip";
                Rect tr = new Rect(x + 28f, curY, w - 56f, 88f);
                ui.DrawBox(tr, ColRow, new Color(1f, 0.96f, 0.88f, 0.1f), 1f);
                ui.DrawLabelWrap(new Rect(tr.x + 18f, tr.y + 14f, tr.width - 36f, tr.height - 22f), Loc.T(tipKey), 19, ColSub);
                return;
            }

            // Merchant Shop list (Kerem)
            ui.DrawLabel(new Rect(x + 30f, curY, 440f, 32f), Loc.T("shop_title"), 24, ColGold, TextAnchor.MiddleLeft, true);
            ui.DrawLabel(new Rect(x + w - 280f, curY, 250f, 32f), Loc.T("res_gold") + ": " + g.Inv.gold, 23, ColGold, TextAnchor.MiddleRight, true);
            curY += 38f;

            float listH = y + h - curY - 18f;
            float rowH = 60f, gap = 6f;
            int shown = 0;
            for (int i = 0; i < NpcSystem.MerchantOffers.Length; i++)
            {
                ShopOffer o = NpcSystem.MerchantOffers[i];
                float ry = curY + shown * (rowH + gap) - scrollY;
                shown++;
                if (ry < curY - 2f || ry + rowH > curY + listH + 2f) continue;

                bool owned = (o.isRod && g.HasRod) || (o.isTractor && g.HasTractor);
                bool canBuy = !owned && g.Inv.gold >= o.goldCost;
                Rect r = new Rect(x + 28f, ry, w - 56f, rowH);
                ui.DrawBox(r, ColRow, canBuy ? new Color(0.96f, 0.78f, 0.34f, 0.25f) : new Color(1f, 0.96f, 0.88f, 0.08f), 1.2f);
                ui.DrawIcon(o.icon, new Rect(r.x + 14f, r.y + 11f, 38f, 38f));
                ui.DrawLabel(new Rect(r.x + 64f, r.y + 4f, 460f, 26f), Loc.T(o.nameKey), 21, ColText, TextAnchor.MiddleLeft, true);
                ui.DrawLabel(new Rect(r.x + 64f, r.y + 31f, 540f, 22f), Loc.T(o.descKey), 16, ColSub);

                Rect bb = new Rect(r.xMax - 174f, r.y + 9f, 158f, 42f);
                if (owned)
                {
                    ui.DrawBox(bb, new Color(0.18f, 0.24f, 0.19f, 0.9f), ColGreen, 1.5f);
                    ui.DrawLabel(bb, Loc.T("btn_owned"), 19, ColGreen, TextAnchor.MiddleCenter, true);
                }
                else
                {
                    string lbl = o.goldCost + " " + Loc.T("res_gold");
                    if (ui.DrawBtn(bb, lbl, 20, canBuy ? ColGo : ColBtn, canBuy ? ColText : ColRed))
                        g.Npcs.BuyOffer(o);
                }
            }
            float maxScroll = Mathf.Max(0f, shown * (rowH + gap) - listH);
            scrollY = Mathf.Clamp(scrollY, 0f, maxScroll);
        }
    }
}
