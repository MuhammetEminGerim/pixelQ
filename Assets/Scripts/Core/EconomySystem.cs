using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    [System.Serializable]
    public class ItemCount
    {
        public string id;
        public int count;
    }

    public sealed class ItemDef
    {
        public string id, tr, en, icon;
        public int sellPrice;
        public string category;
    }

    /// <summary>LIFE-01: Gold currency, item value catalog, extra bag items (crops/fish/ores/relics), and Shipping Crate overnight payout.</summary>
    public class EconomySystem
    {
        public static readonly ItemDef[] Catalog =
        {
            new ItemDef { id = "crop",       tr = "Kabak",          en = "Pumpkin",       icon = "crop",  sellPrice = 16, category = "crop" },
            new ItemDef { id = "carrot",     tr = "Havuç",          en = "Carrot",        icon = "crop",  sellPrice = 12, category = "crop" },
            new ItemDef { id = "strawberry", tr = "Çilek",          en = "Strawberry",    icon = "crop",  sellPrice = 24, category = "crop" },
            new ItemDef { id = "corn",       tr = "Mısır",          en = "Corn",          icon = "crop",  sellPrice = 20, category = "crop" },
            new ItemDef { id = "moonflower", tr = "Ay Çiçeği",      en = "Moonflower",    icon = "crop",  sellPrice = 42, category = "crop" },
            new ItemDef { id = "wood",       tr = "Odun",           en = "Wood",          icon = "wood",  sellPrice = 3,  category = "mat"  },
            new ItemDef { id = "stone",      tr = "Taş",            en = "Stone",         icon = "stone", sellPrice = 4,  category = "mat"  },
            new ItemDef { id = "fiber",      tr = "Lif",            en = "Fiber",         icon = "fiber", sellPrice = 5,  category = "mat"  },
            new ItemDef { id = "fish_carp",  tr = "Göl Sazanı",     en = "Pond Carp",     icon = "fish",  sellPrice = 18, category = "fish" },
            new ItemDef { id = "fish_trout", tr = "Alabalık",       en = "River Trout",   icon = "fish",  sellPrice = 26, category = "fish" },
            new ItemDef { id = "fish_perch", tr = "Göl Levreği",    en = "Lake Perch",    icon = "fish",  sellPrice = 22, category = "fish" },
            new ItemDef { id = "fish_eel",   tr = "Yağmur Balığı",  en = "Rain Eel",      icon = "fish",  sellPrice = 38, category = "fish" },
            new ItemDef { id = "fish_koi",   tr = "Altın Sazan",    en = "Golden Koi",    icon = "fish",  sellPrice = 65, category = "fish" },
            new ItemDef { id = "fish_moon",  tr = "Ay Balığı",      en = "Moonfish",      icon = "fish",  sellPrice = 55, category = "fish" },
            new ItemDef { id = "ore_copper", tr = "Bakır Cevheri",  en = "Copper Ore",    icon = "ore",   sellPrice = 14, category = "ore"  },
            new ItemDef { id = "ore_iron",   tr = "Demir Cevheri",  en = "Iron Ore",      icon = "ore",   sellPrice = 22, category = "ore"  },
            new ItemDef { id = "ore_gold",   tr = "Altın Cevheri",  en = "Gold Ore",      icon = "ore",   sellPrice = 45, category = "ore"  },
            new ItemDef { id = "gem_ameth",  tr = "Ametist",        en = "Amethyst",      icon = "ore",   sellPrice = 60, category = "ore"  },
            new ItemDef { id = "fossil",     tr = "Eski Fosil",     en = "Ancient Fossil",icon = "stone", sellPrice = 50, category = "relic"},
            new ItemDef { id = "relic_coin", tr = "Antik Sikke",    en = "Ancient Coin",  icon = "gold",  sellPrice = 75, category = "relic"},
            new ItemDef { id = "relic_vase", tr = "Kil Testi",      en = "Clay Amphora",  icon = "crate", sellPrice = 80, category = "relic"},
            new ItemDef { id = "relic_gem",  tr = "Vadi Kristali",  en = "Valley Crystal",icon = "ore",   sellPrice = 95, category = "relic"},
        };

        readonly Dictionary<string, ItemDef> byId = new Dictionary<string, ItemDef>();
        readonly Dictionary<string, int> extraBag = new Dictionary<string, int>();
        readonly Dictionary<string, int> crateBag = new Dictionary<string, int>();
        GameBootstrap g;

        public int PendingGold { get; private set; }
        public int LastShippedGold { get; private set; }
        public int LastShippedCount { get; private set; }
        public float SellBonusMultiplier = 1f;

        public void Init(GameBootstrap game)
        {
            g = game;
            byId.Clear();
            for (int i = 0; i < Catalog.Length; i++) byId[Catalog[i].id] = Catalog[i];
            extraBag.Clear();
            crateBag.Clear();
            PendingGold = 0;
            LastShippedGold = 0;
            LastShippedCount = 0;
        }

        public ItemDef GetDef(string id)
        {
            ItemDef d;
            return id != null && byId.TryGetValue(id, out d) ? d : null;
        }

        public string ItemName(string id)
        {
            ItemDef d = GetDef(id);
            if (d == null) return id ?? "";
            return Loc.Cur == Lang.TR ? d.tr : d.en;
        }

        public int UnitPrice(string id)
        {
            ItemDef d = GetDef(id);
            if (d == null) return 0;
            return Mathf.Max(1, Mathf.RoundToInt(d.sellPrice * SellBonusMultiplier));
        }

        public int GetCount(string id)
        {
            if (g == null || string.IsNullOrEmpty(id)) return 0;
            switch (id)
            {
                case "wood": return g.Inv.wood;
                case "stone": return g.Inv.stone;
                case "fiber": return g.Inv.fiber;
                case "seed": return g.Inv.seed;
                case "crop": return g.Inv.crop;
                default:
                    int v;
                    return extraBag.TryGetValue(id, out v) ? v : 0;
            }
        }

        public static readonly string[] CropItemIds = { "crop", "carrot", "strawberry", "corn", "moonflower" };
        public static readonly string[] SeedItemIds = { "seed", "seed_carrot", "seed_strawberry", "seed_corn", "seed_moonflower" };

        public static string CropIdOf(int cropType) { return CropItemIds[Mathf.Clamp(cropType, 0, CropItemIds.Length - 1)]; }
        public static string SeedIdOf(int cropType) { return SeedItemIds[Mathf.Clamp(cropType, 0, SeedItemIds.Length - 1)]; }

        public int TotalSeedCount()
        {
            int sum = 0;
            for (int i = 0; i < SeedItemIds.Length; i++) sum += GetCount(SeedItemIds[i]);
            return sum;
        }

        public void AddItem(string id, int delta)
        {
            if (g == null || string.IsNullOrEmpty(id) || delta == 0) return;
            switch (id)
            {
                case "wood": g.Inv.wood = Mathf.Max(0, g.Inv.wood + delta); break;
                case "stone": g.Inv.stone = Mathf.Max(0, g.Inv.stone + delta); break;
                case "fiber": g.Inv.fiber = Mathf.Max(0, g.Inv.fiber + delta); break;
                case "seed": g.Inv.seed = Mathf.Max(0, g.Inv.seed + delta); break;
                case "crop": g.Inv.crop = Mathf.Max(0, g.Inv.crop + delta); break;
                default:
                    int cur = GetCount(id);
                    int next = Mathf.Max(0, cur + delta);
                    if (next == 0) extraBag.Remove(id); else extraBag[id] = next;
                    break;
            }
            if (delta > 0 && g.Collection != null) g.Collection.Discover(id);
        }

        public void AddGold(int amount)
        {
            if (g == null || amount == 0) return;
            g.Inv.gold = Mathf.Max(0, g.Inv.gold + amount);
        }

        public bool SpendGold(int amount)
        {
            if (g == null || amount < 0 || g.Inv.gold < amount) return false;
            g.Inv.gold -= amount;
            return true;
        }

        public int ShipItem(string id, int count)
        {
            int have = GetCount(id);
            int qty = Mathf.Clamp(count, 0, have);
            if (qty <= 0) return 0;
            int earn = UnitPrice(id) * qty;
            if (earn <= 0) return 0;
            AddItem(id, -qty);
            int prev;
            crateBag.TryGetValue(id, out prev);
            crateBag[id] = prev + qty;
            PendingGold += earn;
            g.Sfx("place", 0.75f);
            g.Toast(Loc.F("t_shipped", earn));
            return earn;
        }

        public int SellNow(string id, int count)
        {
            int have = GetCount(id);
            int qty = Mathf.Clamp(count, 0, have);
            if (qty <= 0) return 0;
            int earn = UnitPrice(id) * qty;
            if (earn <= 0) return 0;
            AddItem(id, -qty);
            AddGold(earn);
            g.Sfx("harvest", 0.85f);
            g.Toast(Loc.F("t_sold_now", earn));
            return earn;
        }

        public int ProcessOvernightShipping()
        {
            int total = PendingGold;
            int cnt = 0;
            foreach (var kv in crateBag) cnt += kv.Value;
            if (total > 0) AddGold(total);
            LastShippedGold = total;
            LastShippedCount = cnt;
            PendingGold = 0;
            crateBag.Clear();
            return total;
        }

        public ItemCount[] ExportExtra() { return ExportDict(extraBag); }
        public ItemCount[] ExportCrate() { return ExportDict(crateBag); }

        public void ImportState(ItemCount[] extra, ItemCount[] crate, int savedPendingGold)
        {
            extraBag.Clear();
            crateBag.Clear();
            if (extra != null)
                for (int i = 0; i < extra.Length; i++)
                    if (extra[i] != null && !string.IsNullOrEmpty(extra[i].id) && extra[i].count > 0) extraBag[extra[i].id] = extra[i].count;
            int calc = 0;
            if (crate != null)
                for (int i = 0; i < crate.Length; i++)
                    if (crate[i] != null && !string.IsNullOrEmpty(crate[i].id) && crate[i].count > 0)
                    {
                        crateBag[crate[i].id] = crate[i].count;
                        calc += UnitPrice(crate[i].id) * crate[i].count;
                    }
            PendingGold = savedPendingGold > 0 ? savedPendingGold : calc;
        }

        static ItemCount[] ExportDict(Dictionary<string, int> dict)
        {
            var list = new List<ItemCount>(dict.Count);
            foreach (var kv in dict) if (kv.Value > 0) list.Add(new ItemCount { id = kv.Key, count = kv.Value });
            return list.ToArray();
        }
    }
}
