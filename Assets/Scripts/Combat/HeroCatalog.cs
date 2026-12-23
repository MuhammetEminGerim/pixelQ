using UnityEngine;

namespace Filiz
{
    public enum HeroId : byte { SunRanger = 0, StormMage = 1, CrimsonKnight = 2 }

    public struct HeroDef
    {
        public HeroId id;
        public string nameKey;
        public string roleKey;
        public string perkKey;
        public string iconKey;
        public WeaponId startWeapon;
        public int hpDelta;
        public float dmgBonus;
        public float atkSpdBonus;
        public float moveBonus;
        public float critBonus;
        public float magnetMul;
        public int dashCharges;
        public bool thorns;
        public Color accent;
        public Color spriteTint;
    }

    /// <summary>3 playable roguelite heroes with distinct starting weapons, perks, portraits, and visual identities.</summary>
    public static class HeroCatalog
    {
        public const int Count = 3;
        public static HeroId Selected = HeroId.SunRanger;

        public static readonly HeroDef[] All =
        {
            new HeroDef
            {
                id = HeroId.SunRanger,
                nameKey = "h_ranger_n", roleKey = "h_ranger_r", perkKey = "h_ranger_p", iconKey = "hero_0",
                startWeapon = WeaponId.Sunblade,
                hpDelta = 0, dmgBonus = 0.05f, atkSpdBonus = 0.05f, moveBonus = 0.06f, critBonus = 0.14f, magnetMul = 1.0f,
                dashCharges = 2, thorns = false,
                accent = Cfg.Hex("ffca42"), spriteTint = Color.white
            },
            new HeroDef
            {
                id = HeroId.StormMage,
                nameKey = "h_mage_n", roleKey = "h_mage_r", perkKey = "h_mage_p", iconKey = "hero_1",
                startWeapon = WeaponId.Lightning,
                hpDelta = -1, dmgBonus = 0.08f, atkSpdBonus = 0.25f, moveBonus = 0.04f, critBonus = 0.06f, magnetMul = 1.30f,
                dashCharges = 1, thorns = false,
                accent = Cfg.Hex("54dcff"), spriteTint = new Color(0.84f, 0.94f, 1.08f, 1f)
            },
            new HeroDef
            {
                id = HeroId.CrimsonKnight,
                nameKey = "h_knight_n", roleKey = "h_knight_r", perkKey = "h_knight_p", iconKey = "hero_2",
                startWeapon = WeaponId.Scythes,
                hpDelta = 3, dmgBonus = 0.22f, atkSpdBonus = 0f, moveBonus = -0.04f, critBonus = 0.04f, magnetMul = 1.0f,
                dashCharges = 1, thorns = true,
                accent = Cfg.Hex("ff5a6c"), spriteTint = new Color(1.08f, 0.88f, 0.86f, 1f)
            }
        };

        public static HeroDef Current { get { return All[Mathf.Clamp((int)Selected, 0, Count - 1)]; } }
    }
}
