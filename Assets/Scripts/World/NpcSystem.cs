using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    public enum NpcId : byte { Kerem = 0, Deniz = 1, Mira = 2 }

    public sealed class ShopOffer
    {
        public string id, nameKey, descKey, icon, itemId;
        public int qty, goldCost;
        public bool isRod, isTractor;
    }

    public sealed class NpcQuest
    {
        public string id, titleKey, descKey, reqItem;
        public int reqCount, reqCabinLevel, rewardGold, rewardSeeds, rewardWood;
        public bool anyFish, anyOreOrStone;
    }

    public sealed class NpcEntry
    {
        public NpcId id;
        public int spriteCol;
        public string nameKey, roleKey, greetKey, doneKey;
        public Vector3 pos;
        public Transform root;
        public Renderer spriteR, badgeR;
        public float phase;
        public bool flipX;
        public NpcQuest[] quests;
    }

    /// <summary>LIFE-02: Three cozy living valley NPCs (Merchant/Carpenter Kerem, Fisherman Deniz, Explorer Mira) with dialogue, shop, and requests.</summary>
    public class NpcSystem : MonoBehaviour
    {
        public static NpcSystem I { get; private set; }

        public static readonly ShopOffer[] MerchantOffers =
        {
            new ShopOffer { id = "buy_seed_p", nameKey = "sh_seed_p", descKey = "sh_seed_p_d", icon = "seedbag", itemId = "seed",             qty = 3, goldCost = 15 },
            new ShopOffer { id = "buy_seed_c", nameKey = "sh_seed_c", descKey = "sh_seed_c_d", icon = "seedbag", itemId = "seed_carrot",      qty = 3, goldCost = 18 },
            new ShopOffer { id = "buy_seed_s", nameKey = "sh_seed_s", descKey = "sh_seed_s_d", icon = "seedbag", itemId = "seed_strawberry",  qty = 3, goldCost = 28 },
            new ShopOffer { id = "buy_seed_m", nameKey = "sh_seed_m", descKey = "sh_seed_m_d", icon = "seedbag", itemId = "seed_corn",        qty = 3, goldCost = 24 },
            new ShopOffer { id = "buy_seed_l", nameKey = "sh_seed_l", descKey = "sh_seed_l_d", icon = "seedbag", itemId = "seed_moonflower",  qty = 2, goldCost = 44 },
            new ShopOffer { id = "buy_rod",    nameKey = "sh_rod",    descKey = "sh_rod_d",    icon = "rod",     isRod = true,                qty = 1, goldCost = 35 },
            new ShopOffer { id = "buy_trac",   nameKey = "sh_trac",   descKey = "sh_trac_d",   icon = "tractor", isTractor = true,            qty = 1, goldCost = 220 },
        };

        GameBootstrap g;
        Transform holder;
        Texture2D badgeTex;
        readonly List<NpcEntry> npcs = new List<NpcEntry>(3);
        readonly HashSet<string> completed = new HashSet<string>();

        public IList<NpcEntry> All { get { return npcs; } }
        public NpcEntry ActiveNpc { get; private set; }
        public bool Ready { get { return npcs.Count == 3 && PixelSprites.Npcs != null; } }

        public void Init(GameBootstrap game)
        {
            I = this;
            g = game;
            holder = new GameObject("ValleyNpcs").transform;
            holder.SetParent(transform, false);
            badgeTex = BuildBadgeTex();
            npcs.Clear();
            completed.Clear();

            AddNpc(NpcId.Kerem, 0, "npc_kerem", "npc_kerem_role", "npc_kerem_g", "npc_kerem_d",
                FindSpot(Cfg.CampCell.x - 4, Cfg.CampCell.y + 3),
                new[]
                {
                    new NpcQuest { id = "q_kerem_1", titleKey = "q_k1_t", descKey = "q_k1_d", reqItem = "crop", reqCount = 3, rewardGold = 65, rewardSeeds = 4 },
                    new NpcQuest { id = "q_kerem_2", titleKey = "q_k2_t", descKey = "q_k2_d", reqCabinLevel = 1, rewardGold = 120, rewardWood = 6 },
                });

            AddNpc(NpcId.Deniz, 1, "npc_deniz", "npc_deniz_role", "npc_deniz_g", "npc_deniz_d",
                FindSpot(Cfg.CampCell.x + 7, Cfg.CampCell.y - 2),
                new[]
                {
                    new NpcQuest { id = "q_deniz_1", titleKey = "q_d1_t", descKey = "q_d1_d", anyFish = true, reqCount = 2, rewardGold = 95, rewardSeeds = 3 },
                });

            AddNpc(NpcId.Mira, 2, "npc_mira", "npc_mira_role", "npc_mira_g", "npc_mira_d",
                FindSpot(Cfg.CampCell.x + 6, Cfg.CampCell.y + 4),
                new[]
                {
                    new NpcQuest { id = "q_mira_1", titleKey = "q_m1_t", descKey = "q_m1_d", anyOreOrStone = true, reqCount = 6, rewardGold = 110, rewardSeeds = 2 },
                });
        }

        Vector3 FindSpot(int ix, int iz)
        {
            WorldGrid grid = g.Grid;
            for (int r = 0; r <= 8; r++)
                for (int dz = -r; dz <= r; dz++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int tx = ix + dx, tz = iz + dz;
                        if (!grid.InPlay(tx, tz)) continue;
                        int gi = grid.Idx(tx, tz);
                        if (grid.terrain[gi] == Terrain.Water || grid.obj[gi] != ObjType.None || grid.crop[gi] > 0) continue;
                        Vector3 p = Cfg.CellCenter(tx, tz);
                        if (grid.CanStand(p, 0.25f)) return p;
                    }
            return Cfg.CellCenter(ix, iz);
        }

        void AddNpc(NpcId id, int col, string nameK, string roleK, string greetK, string doneK, Vector3 pos, NpcQuest[] quests)
        {
            var root = new GameObject("Npc_" + id).transform;
            root.SetParent(holder, false);
            root.position = pos;
            GameObject card = PixelSprites.CreateCard("Body", root, PixelSprites.Npcs, col, 0, 4, 1, 1.88f, 1.88f, true, true, 0.55f, true);
            Transform sp = card.transform.Find("Sprite");
            Renderer sr = sp != null ? sp.GetComponent<Renderer>() : card.GetComponentInChildren<Renderer>();
            PixelSprites.SetCell(sr, col, 0, 4, 1, false, Color.white);

            // Floating exclamation badge above NPC head
            var bg = new GameObject("QuestBadge");
            bg.transform.SetParent(root, false);
            bg.transform.localPosition = new Vector3(0f, 1.52f, 0f);
            bg.transform.localScale = new Vector3(0.46f, 0.46f, 1f);
            bg.AddComponent<MeshFilter>().sharedMesh = PixelSprites.UnitSpriteQuad;
            var br = bg.AddComponent<MeshRenderer>();
            br.sharedMaterial = MatLib.SpriteBlend(badgeTex);
            br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            br.receiveShadows = false;

            npcs.Add(new NpcEntry
            {
                id = id, spriteCol = col, nameKey = nameK, roleKey = roleK, greetKey = greetK, doneKey = doneK,
                pos = pos, root = root, spriteR = sr, badgeR = br, phase = col * 1.9f, quests = quests
            });
        }

        public NpcEntry FindNear(Vector3 p, float maxDist)
        {
            NpcEntry best = null;
            float bd = maxDist * maxDist;
            for (int i = 0; i < npcs.Count; i++)
            {
                float dx = npcs[i].pos.x - p.x, dz = npcs[i].pos.z - p.z;
                float d2 = dx * dx + dz * dz;
                if (d2 < bd) { bd = d2; best = npcs[i]; }
            }
            return best;
        }

        public void OpenDialog(NpcEntry npc)
        {
            if (npc == null || g == null) return;
            ActiveNpc = npc;
            // Fisherman Deniz gifts you your first Fishing Rod right away!
            if (npc.id == NpcId.Deniz && !g.HasRod)
            {
                g.HasRod = true;
                g.Sfx("harvest", 0.9f);
                g.Toast(Loc.T("t_got_rod"));
            }
            if (g.Modal != null) g.Modal.Open(ModalKind.Npc);
        }

        public NpcQuest GetActiveQuest(NpcEntry npc)
        {
            if (npc == null || npc.quests == null) return null;
            for (int i = 0; i < npc.quests.Length; i++)
                if (!completed.Contains(npc.quests[i].id)) return npc.quests[i];
            return null;
        }

        public int QuestProgress(NpcQuest q)
        {
            if (q == null || g == null || g.Economy == null) return 0;
            if (q.reqCabinLevel > 0) return g.CabinLevel >= q.reqCabinLevel ? 1 : 0;
            if (q.anyFish)
            {
                int sum = 0;
                for (int i = 0; i < EconomySystem.Catalog.Length; i++)
                    if (EconomySystem.Catalog[i].category == "fish") sum += g.Economy.GetCount(EconomySystem.Catalog[i].id);
                return sum;
            }
            if (q.anyOreOrStone)
            {
                int sum = g.Inv.stone;
                for (int i = 0; i < EconomySystem.Catalog.Length; i++)
                    if (EconomySystem.Catalog[i].category == "ore" || EconomySystem.Catalog[i].category == "relic") sum += g.Economy.GetCount(EconomySystem.Catalog[i].id);
                return sum;
            }
            return g.Economy.GetCount(q.reqItem);
        }

        public int QuestTarget(NpcQuest q) { return q == null ? 1 : (q.reqCabinLevel > 0 ? 1 : Mathf.Max(1, q.reqCount)); }

        public bool CanComplete(NpcQuest q)
        {
            return q != null && !completed.Contains(q.id) && QuestProgress(q) >= QuestTarget(q);
        }

        public bool CompleteQuest(NpcQuest q)
        {
            if (!CanComplete(q) || g == null) return false;
            if (q.reqCabinLevel <= 0 && !q.anyFish && !q.anyOreOrStone && !string.IsNullOrEmpty(q.reqItem))
                g.Economy.AddItem(q.reqItem, -q.reqCount);
            else if (q.anyFish) ConsumeCategory("fish", q.reqCount);
            else if (q.anyOreOrStone) ConsumeStoneOrOre(q.reqCount);

            completed.Add(q.id);
            if (q.rewardGold > 0) g.Economy.AddGold(q.rewardGold);
            if (q.rewardSeeds > 0) g.Inv.seed += q.rewardSeeds;
            if (q.rewardWood > 0) g.Inv.wood += q.rewardWood;
            g.Sfx("grow", 0.95f);
            g.Toast(Loc.F("t_quest_done", q.rewardGold));
            g.SaveGame();
            return true;
        }

        void ConsumeCategory(string cat, int need)
        {
            for (int i = 0; i < EconomySystem.Catalog.Length && need > 0; i++)
            {
                if (EconomySystem.Catalog[i].category != cat) continue;
                int have = g.Economy.GetCount(EconomySystem.Catalog[i].id);
                int take = Mathf.Min(have, need);
                if (take > 0) { g.Economy.AddItem(EconomySystem.Catalog[i].id, -take); need -= take; }
            }
        }

        void ConsumeStoneOrOre(int need)
        {
            int takeStone = Mathf.Min(g.Inv.stone, need);
            if (takeStone > 0) { g.Inv.stone -= takeStone; need -= takeStone; }
            if (need > 0) ConsumeCategory("ore", need);
        }

        public bool BuyOffer(ShopOffer o)
        {
            if (o == null || g == null || g.Economy == null) return false;
            if (o.isRod && g.HasRod) return false;
            if (o.isTractor && g.HasTractor) return false;
            if (!g.Economy.SpendGold(o.goldCost))
            {
                g.Toast(Loc.T("t_no_gold"));
                g.Sfx("click", 0.5f);
                return false;
            }
            if (o.isRod) { g.HasRod = true; g.Toast(Loc.T("t_got_rod")); }
            else if (o.isTractor) { g.UnlockTractor(); }
            else
            {
                g.Economy.AddItem(o.itemId, o.qty);
                g.Toast(Loc.F("t_bought", Loc.T(o.nameKey)));
            }
            g.Sfx("harvest", 0.85f);
            g.SaveGame();
            return true;
        }

        public void Tick(float dt)
        {
            if (g == null || g.Cam == null) return;
            Vector3 pp = g.Player != null ? g.Player.Pos : Cfg.CampCenter;
            Quaternion camRot = g.Cam.transform.rotation;
            float now = Time.time;
            for (int i = 0; i < npcs.Count; i++)
            {
                NpcEntry n = npcs[i];
                if (n.root == null) continue;
                float dx = pp.x - n.pos.x, dz = pp.z - n.pos.z;
                if (dx * dx + dz * dz < 25f) n.flipX = dx < -0.15f;
                float bob = Mathf.Sin(now * 2.2f + n.phase) * 0.02f;
                n.root.position = new Vector3(n.pos.x, bob, n.pos.z);
                PixelSprites.SetCell(n.spriteR, n.spriteCol, 0, 4, 1, n.flipX, Color.white);

                NpcQuest aq = GetActiveQuest(n);
                bool showBadge = aq != null || (n.id == NpcId.Deniz && !g.HasRod);
                if (n.badgeR != null)
                {
                    n.badgeR.gameObject.SetActive(showBadge);
                    if (showBadge)
                    {
                        n.badgeR.transform.localPosition = new Vector3(0f, 1.48f + Mathf.Sin(now * 4.2f + n.phase) * 0.06f, 0.55f);
                        n.badgeR.transform.rotation = camRot;
                        bool ready = CanComplete(aq) || (n.id == NpcId.Deniz && !g.HasRod);
                        MatLib.Set(n.badgeR, ready ? Cfg.Hex("ffe058") : Cfg.Hex("f2ead8"));
                    }
                }
            }
        }

        public string[] ExportCompleted()
        {
            var arr = new string[completed.Count];
            completed.CopyTo(arr);
            return arr;
        }

        public void ImportCompleted(string[] ids)
        {
            completed.Clear();
            if (ids != null) for (int i = 0; i < ids.Length; i++) if (!string.IsNullOrEmpty(ids[i])) completed.Add(ids[i]);
        }

        static Texture2D BuildBadgeTex()
        {
            const int sz = 12;
            var t = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "NpcBadge" };
            string[] art = {
                "...oooooo...",
                "..oyyyyyyo..",
                ".oyyyooyyyo.",
                ".oyyyooyyyo.",
                ".oyyyooyyyo.",
                ".oyyyooyyyo.",
                ".oyyyyyyyyo.",
                ".oyyyooyyyo.",
                "..oyyyyyyo..",
                "...ooyyoo...",
                "....oooo....",
                "............"
            };
            Color32 o = new Color32(27, 24, 40, 255);
            Color32 y = new Color32(255, 244, 212, 255);
            var px = new Color32[sz * sz];
            for (int r = 0; r < sz; r++)
                for (int c = 0; c < sz; c++)
                {
                    char ch = art[r][c];
                    if (ch == 'o') px[(sz - 1 - r) * sz + c] = o;
                    else if (ch == 'y') px[(sz - 1 - r) * sz + c] = y;
                }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }
    }
}
