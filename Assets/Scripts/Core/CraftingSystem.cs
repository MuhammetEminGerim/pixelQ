using UnityEngine;

namespace Filiz
{
    public enum CraftKind { PlaceBuild, UpgradeCabin, UpgradeFarmhouse, SeedPack }

    public sealed class CraftRecipe
    {
        public string id, nameKey, descKey, icon;
        public CraftKind kind;
        public BuildKind buildKind;
        public int wood, stone, fiber, gold;
    }

    /// <summary>LIFE-01: Workbench crafting & homestead upgrade recipes (Sprinklers, Cabin/Farmhouse, Garden Decor, Seed Packs).</summary>
    public class CraftingSystem
    {
        public static readonly CraftRecipe[] Recipes =
        {
            new CraftRecipe { id = "cabin",     nameKey = "r_cabin",     descKey = "r_cabin_d",     icon = "cabin",     kind = CraftKind.UpgradeCabin,     wood = 14, stone = 8, fiber = 6, gold = 50 },
            new CraftRecipe { id = "farmhouse", nameKey = "r_farmhouse", descKey = "r_farmhouse_d", icon = "cabin",     kind = CraftKind.UpgradeFarmhouse, wood = 24, stone = 16, fiber = 10, gold = 160 },
            new CraftRecipe { id = "sprinkler", nameKey = "r_sprinkler", descKey = "r_sprinkler_d", icon = "sprinkler", kind = CraftKind.PlaceBuild,       buildKind = BuildKind.Sprinkler, wood = 4, stone = 4 },
            new CraftRecipe { id = "seedpack",  nameKey = "r_seedpack",  descKey = "r_seedpack_d",  icon = "seedbag",   kind = CraftKind.SeedPack,         gold = 20 },
            new CraftRecipe { id = "lantern",   nameKey = "r_lantern",   descKey = "r_lantern_d",   icon = "gold",      kind = CraftKind.PlaceBuild,       buildKind = BuildKind.Lantern,   wood = 3, stone = 2 },
            new CraftRecipe { id = "planter",   nameKey = "r_planter",   descKey = "r_planter_d",   icon = "fiber",     kind = CraftKind.PlaceBuild,       buildKind = BuildKind.Planter,   wood = 3, fiber = 2 },
            new CraftRecipe { id = "bench",     nameKey = "r_bench",     descKey = "r_bench_d",     icon = "wood",      kind = CraftKind.PlaceBuild,       buildKind = BuildKind.Bench,     wood = 4 },
            new CraftRecipe { id = "well",      nameKey = "r_well",      descKey = "r_well_d",      icon = "bucket",    kind = CraftKind.PlaceBuild,       buildKind = BuildKind.Well,      wood = 4, stone = 6 },
            new CraftRecipe { id = "pier",      nameKey = "r_pier",      descKey = "r_pier_d",      icon = "wood",      kind = CraftKind.PlaceBuild,       buildKind = BuildKind.Pier,      wood = 4 },
        };

        GameBootstrap g;

        public void Init(GameBootstrap game) { g = game; }

        public bool IsAlreadyDone(CraftRecipe r)
        {
            if (g == null || r == null) return false;
            if (r.kind == CraftKind.UpgradeCabin) return g.CabinLevel >= 1;
            if (r.kind == CraftKind.UpgradeFarmhouse) return g.CabinLevel >= 2;
            return false;
        }

        public bool IsUnlocked(CraftRecipe r)
        {
            if (g == null || r == null) return false;
            if (r.kind == CraftKind.UpgradeFarmhouse) return g.CabinLevel >= 1;
            return true;
        }

        public bool CanAfford(CraftRecipe r)
        {
            if (g == null || r == null || IsAlreadyDone(r) || !IsUnlocked(r)) return false;
            return g.Inv.wood >= r.wood && g.Inv.stone >= r.stone && g.Inv.fiber >= r.fiber && g.Inv.gold >= r.gold;
        }

        public bool Craft(CraftRecipe r)
        {
            if (!CanAfford(r))
            {
                if (g != null)
                {
                    g.Toast(Loc.T(g.Inv.gold < r.gold ? "t_no_gold" : "f_no_resource"));
                    g.Sfx("click", 0.5f);
                }
                return false;
            }

            if (r.kind == CraftKind.PlaceBuild)
            {
                // Enters live placement mode for the selected build item (resources deducted on actual tile placement)
                if (g.Modal != null) g.Modal.Close();
                g.Player.SetBuild(r.buildKind);
                g.Sfx("click", 0.8f);
                return true;
            }

            g.Inv.wood -= r.wood;
            g.Inv.stone -= r.stone;
            g.Inv.fiber -= r.fiber;
            g.Inv.gold -= r.gold;

            if (r.kind == CraftKind.SeedPack)
            {
                g.Inv.seed += 4;
                g.Sfx("craft", 0.85f);
                g.Toast(Loc.F("t_crafted", Loc.T(r.nameKey)));
                return true;
            }

            if (r.kind == CraftKind.UpgradeCabin || r.kind == CraftKind.UpgradeFarmhouse)
            {
                int targetLvl = r.kind == CraftKind.UpgradeFarmhouse ? 2 : 1;
                g.Sfx("craft", 0.95f);
                g.UpgradeHome(targetLvl);
                if (g.Modal != null) g.Modal.Close();
                return true;
            }
            return false;
        }
    }
}
