using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    public enum CardRarity : byte { Common = 0, Rare = 1, Epic = 2, Legendary = 3 }
    public enum WeaponId : byte { Sunblade = 0, Scythes = 1, Lightning = 2, Fireball = 3, Boomerang = 4, Shockwave = 5 }

    public enum CardEffect : byte
    {
        WepSunblade, WepScythes, WepLightning, WepFireball, WepBoomerang, WepShockwave,
        StatDamage, StatAtkSpeed, StatMoveSpeed, StatCrit, StatMagnet, StatMaxHp, StatProjectile, StatLifeSteal, StatDashBomb, StatOverdrive
    }

    public class UpgradeCard
    {
        public CardEffect effect;
        public CardRarity rarity;
        public string titleKey;
        public string descKey;
        public string iconKey;
        public int weaponIdx; // -1 if passive stat
        public int nextLevel;
        public float value;
    }

    /// <summary>Live run progression, XP/levels, 6 stackable weapons, combo counter, and 3-card rarity draft.</summary>
    public class RunProgression
    {
        public const int WeaponCount = 6;
        public const int MaxWeaponLv = 5;
        public const float VictoryTimeSec = 600f; // 10-minute climax victory (or endless survival)

        GameBootstrap g;

        public bool Active { get; private set; }
        public bool DraftOpen { get; private set; }
        public bool RunOver { get; private set; }
        public bool Victory { get; private set; }
        public bool AutoAttack = true;

        public float RunTime { get; private set; }
        public int Wave { get { return 1 + Mathf.FloorToInt(RunTime / 45f); } }
        public int Level { get; private set; }
        public int Xp { get; private set; }
        public int XpToNext { get; private set; }
        public int Kills { get; private set; }
        public int BossesKilled { get; private set; }
        public int Combo { get; private set; }
        public int MaxCombo { get; private set; }
        public float ComboTimer { get; private set; }
        public int RunGold { get; private set; }
        public int RerollsUsed { get; private set; }
        public int PendingDrafts { get; private set; }
        public string DraftHeaderKey { get; private set; }

        public readonly int[] WeaponLv = new int[WeaponCount];
        public readonly List<UpgradeCard> Choices = new List<UpgradeCard>(3);

        // Live computed build stats
        public int MaxHp { get; private set; }
        public float DamageMul { get; private set; }
        public float AttackSpeedMul { get; private set; }
        public float MoveSpeedMul { get; private set; }
        public float CleaveRangeMul { get; private set; }
        public float CritChance { get; private set; }
        public float CritMul { get; private set; }
        public float MagnetRadius { get; private set; }
        public float XpMul { get; private set; }
        public float GoldMul { get; private set; }
        public float LifeStealChance { get; private set; }
        public int BonusProj { get; private set; }
        public float DashCdMul { get; private set; }
        public int DashBombLv { get; private set; }
        public float Luck { get; private set; }

        public float XpProgress01 { get { return XpToNext > 0 ? Mathf.Clamp01((float)Xp / XpToNext) : 0f; } }
        public int RerollCost { get { return 15 + RerollsUsed * 10; } }
        public bool IsPausedByUI { get { return DraftOpen || RunOver; } }

        public void Init(GameBootstrap game) { g = game; ResetStats(); }

        void ResetStats()
        {
            MetaProgression m = g != null ? g.Meta : null;
            Level = 1;
            Xp = 0;
            XpToNext = CalcXpNeed(1);
            RunTime = 0f;
            Kills = 0;
            BossesKilled = 0;
            Combo = 0;
            MaxCombo = 0;
            ComboTimer = 0f;
            RunGold = 0;
            RerollsUsed = 0;
            PendingDrafts = 0;
            DraftOpen = false;
            RunOver = false;
            Victory = false;
            DraftHeaderKey = "draft_title";
            Choices.Clear();

            for (int i = 0; i < WeaponCount; i++) WeaponLv[i] = 0;
            WeaponLv[(int)WeaponId.Sunblade] = 1;

            MaxHp = Cfg.MaxHp + (m != null ? m.BonusMaxHp : 0);
            DamageMul = m != null ? m.DamageMul : 1f;
            AttackSpeedMul = 1f;
            MoveSpeedMul = m != null ? m.SpeedMul : 1f;
            CleaveRangeMul = 1f;
            CritChance = 0.14f + (m != null ? m.CritBonus : 0f);
            CritMul = 1.85f;
            MagnetRadius = 3.2f * (m != null ? m.MagnetMul : 1f);
            XpMul = m != null ? m.XpMul : 1f;
            GoldMul = m != null ? m.GoldMul : 1f;
            LifeStealChance = 0f;
            BonusProj = 0;
            DashCdMul = m != null ? m.DashCdMul : 1f;
            DashBombLv = 0;
            Luck = m != null ? m.LuckBonus : 0f;
        }

        public static int CalcXpNeed(int lv)
        {
            return 10 + (lv - 1) * 8 + (lv - 1) * (lv - 1) * 2;
        }

        public void StartRun()
        {
            ResetStats();
            Active = true;
            if (g != null && g.Player != null)
            {
                g.Player.Hp = MaxHp;
                g.Player.Invuln = 0.6f;
                g.Player.SelectTool((int)Tool.Axe);
                g.Player.CancelBuild();
                g.Player.CancelAuto();
            }
            if (g != null && g.Zombies != null) g.Zombies.ResetForRun();
            if (g != null && g.XpOrbs != null) g.XpOrbs.ClearAll();
            if (g != null && g.Weapons != null) g.Weapons.ResetForRun();
            if (g != null && g.Shrines != null) g.Shrines.ResetForRun();
        }

        public void StopRun()
        {
            Active = false;
            DraftOpen = false;
            RunOver = false;
        }

        public void Tick(float dt)
        {
            if (!Active || IsPausedByUI) return;
            RunTime += dt;
            if (ComboTimer > 0f)
            {
                ComboTimer -= dt;
                if (ComboTimer <= 0f) Combo = 0;
            }
            if (RunTime >= VictoryTimeSec && !RunOver) EndRun(true);
        }

        public void AddXp(int baseAmt)
        {
            if (!Active || RunOver || baseAmt <= 0) return;
            int gain = Mathf.Max(1, Mathf.RoundToInt(baseAmt * XpMul));
            Xp += gain;
            while (Xp >= XpToNext)
            {
                Xp -= XpToNext;
                Level++;
                XpToNext = CalcXpNeed(Level);
                PendingDrafts++;
                if (g != null)
                {
                    g.Sfx("levelup", 0.95f);
                    if (g.Player != null)
                    {
                        PixelVfxSystem.Play(VfxKind.HarvestSparkle, g.Player.Pos + Vector3.up * 0.7f, Cfg.Hex("ffe068"), 2.1f, 0.65f);
                        if (g.Combat != null && g.Combat.Numbers != null)
                            g.Combat.Numbers.Spawn(g.Player.Pos + Vector3.up * 0.4f, "LEVEL " + Level + "!", Cfg.Hex("ffe068"), true);
                    }
                }
            }
            if (PendingDrafts > 0 && !DraftOpen) OpenNextDraft("draft_title", false);
        }

        public void AddGold(int baseAmt)
        {
            if (baseAmt <= 0) return;
            RunGold += Mathf.Max(1, Mathf.RoundToInt(baseAmt * GoldMul));
        }

        public void TriggerBonusDraft(string headerKey, bool guaranteedRare)
        {
            if (!Active || RunOver) return;
            PendingDrafts++;
            if (!DraftOpen) OpenNextDraft(headerKey, guaranteedRare);
        }

        public void OnEnemyKilled(Vector3 pos, int xpVal, int goldVal, bool elite, bool boss)
        {
            if (!Active) return;
            Kills++;
            if (boss) BossesKilled++;
            Combo++;
            ComboTimer = 3.6f;
            if (Combo > MaxCombo) MaxCombo = Combo;

            if (LifeStealChance > 0f && g != null && g.Player != null && g.Player.Hp < MaxHp && Random.value < LifeStealChance)
            {
                g.Player.Hp = Mathf.Min(MaxHp, g.Player.Hp + 1);
                if (g.Combat != null && g.Combat.Numbers != null)
                    g.Combat.Numbers.Spawn(g.Player.Pos, "+1 HP", Cfg.Hex("72f28e"), false);
            }

            if (g != null && g.XpOrbs != null)
            {
                g.XpOrbs.SpawnXp(pos, xpVal, boss ? OrbKind.XpBoss : (elite ? OrbKind.XpBig : (xpVal >= 5 ? OrbKind.XpMed : OrbKind.XpSmall)));
                if (goldVal > 0) g.XpOrbs.SpawnGold(pos, goldVal);
                if (!boss && Random.value < (elite ? 0.45f : 0.025f)) g.XpOrbs.SpawnHeart(pos);
                if (elite && Random.value < 0.22f) g.XpOrbs.SpawnMagnet(pos);
            }
            if ((elite || boss) && g != null && g.Shrines != null)
            {
                g.Shrines.SpawnChestAt(pos);
            }
            if (boss && g != null)
            {
                g.Toast(Loc.T("t_boss_down"));
                if (BossesKilled >= 3) EndRun(true);
            }
        }

        public void OpenNextDraft(string headerKey = "draft_title", bool guaranteedRare = false)
        {
            DraftHeaderKey = headerKey;
            DraftOpen = true;
            RollChoices(guaranteedRare);
        }

        public void RollChoices(bool guaranteedRare = false)
        {
            Choices.Clear();
            var pool = BuildCandidatePool();
            for (int slot = 0; slot < 3 && pool.Count > 0; slot++)
            {
                int idx = Random.Range(0, pool.Count);
                CardEffect eff = pool[idx];
                pool.RemoveAt(idx);
                CardRarity rar = RollRarity(guaranteedRare);
                Choices.Add(CreateCard(eff, rar));
            }
        }

        List<CardEffect> BuildCandidatePool()
        {
            var list = new List<CardEffect>(16);
            for (int w = 0; w < WeaponCount; w++)
                if (WeaponLv[w] < MaxWeaponLv) list.Add((CardEffect)w);
            list.Add(CardEffect.StatDamage);
            list.Add(CardEffect.StatAtkSpeed);
            list.Add(CardEffect.StatMoveSpeed);
            list.Add(CardEffect.StatCrit);
            list.Add(CardEffect.StatMagnet);
            list.Add(CardEffect.StatMaxHp);
            list.Add(CardEffect.StatProjectile);
            list.Add(CardEffect.StatLifeSteal);
            if (DashBombLv < 4) list.Add(CardEffect.StatDashBomb);
            list.Add(CardEffect.StatOverdrive);
            return list;
        }

        CardRarity RollRarity(bool guaranteedRare)
        {
            float r = Random.value - Luck * 0.16f;
            if (r < 0.09f) return CardRarity.Legendary;
            if (r < 0.28f) return CardRarity.Epic;
            if (r < 0.62f || guaranteedRare) return CardRarity.Rare;
            return CardRarity.Common;
        }

        UpgradeCard CreateCard(CardEffect eff, CardRarity rar)
        {
            float mul = rar == CardRarity.Legendary ? 2.1f : rar == CardRarity.Epic ? 1.55f : rar == CardRarity.Rare ? 1.25f : 1.0f;
            int wIdx = (int)eff < WeaponCount ? (int)eff : -1;
            int nextLv = wIdx >= 0 ? WeaponLv[wIdx] + 1 : 0;
            switch (eff)
            {
                case CardEffect.WepSunblade: return new UpgradeCard { effect = eff, rarity = rar, titleKey = "c_w_sunblade", descKey = "c_w_sunblade_d", iconKey = "w_sunblade", weaponIdx = 0, nextLevel = nextLv };
                case CardEffect.WepScythes: return new UpgradeCard { effect = eff, rarity = rar, titleKey = "c_w_scythes", descKey = "c_w_scythes_d", iconKey = "w_scythes", weaponIdx = 1, nextLevel = nextLv };
                case CardEffect.WepLightning: return new UpgradeCard { effect = eff, rarity = rar, titleKey = "c_w_lightning", descKey = "c_w_lightning_d", iconKey = "w_lightning", weaponIdx = 2, nextLevel = nextLv };
                case CardEffect.WepFireball: return new UpgradeCard { effect = eff, rarity = rar, titleKey = "c_w_fireball", descKey = "c_w_fireball_d", iconKey = "w_fireball", weaponIdx = 3, nextLevel = nextLv };
                case CardEffect.WepBoomerang: return new UpgradeCard { effect = eff, rarity = rar, titleKey = "c_w_boomerang", descKey = "c_w_boomerang_d", iconKey = "w_boomerang", weaponIdx = 4, nextLevel = nextLv };
                case CardEffect.WepShockwave: return new UpgradeCard { effect = eff, rarity = rar, titleKey = "c_w_shockwave", descKey = "c_w_shockwave_d", iconKey = "w_shockwave", weaponIdx = 5, nextLevel = nextLv };
                case CardEffect.StatDamage: return new UpgradeCard { effect = eff, rarity = rar, titleKey = "c_s_dmg", descKey = "c_s_dmg_d", iconKey = "s_dmg", weaponIdx = -1, value = Mathf.Round(18f * mul) };
                case CardEffect.StatAtkSpeed: return new UpgradeCard { effect = eff, rarity = rar, titleKey = "c_s_spd", descKey = "c_s_spd_d", iconKey = "s_spd", weaponIdx = -1, value = Mathf.Round(15f * mul) };
                case CardEffect.StatMoveSpeed: return new UpgradeCard { effect = eff, rarity = rar, titleKey = "c_s_move", descKey = "c_s_move_d", iconKey = "s_move", weaponIdx = -1, value = Mathf.Round(10f * mul) };
                case CardEffect.StatCrit: return new UpgradeCard { effect = eff, rarity = rar, titleKey = "c_s_crit", descKey = "c_s_crit_d", iconKey = "s_crit", weaponIdx = -1, value = Mathf.Round(10f * mul) };
                case CardEffect.StatMagnet: return new UpgradeCard { effect = eff, rarity = rar, titleKey = "c_s_mag", descKey = "c_s_mag_d", iconKey = "s_mag", weaponIdx = -1, value = Mathf.Round(30f * mul) };
                case CardEffect.StatMaxHp: return new UpgradeCard { effect = eff, rarity = rar, titleKey = "c_s_hp", descKey = "c_s_hp_d", iconKey = "s_hp", weaponIdx = -1, value = rar >= CardRarity.Epic ? 3f : 2f };
                case CardEffect.StatProjectile: return new UpgradeCard { effect = eff, rarity = rar < CardRarity.Rare ? CardRarity.Rare : rar, titleKey = "c_s_proj", descKey = "c_s_proj_d", iconKey = "s_proj", weaponIdx = -1, value = rar == CardRarity.Legendary ? 2f : 1f };
                case CardEffect.StatLifeSteal: return new UpgradeCard { effect = eff, rarity = rar, titleKey = "c_s_leech", descKey = "c_s_leech_d", iconKey = "s_leech", weaponIdx = -1, value = Mathf.Round(5f * mul) };
                case CardEffect.StatDashBomb: return new UpgradeCard { effect = eff, rarity = rar < CardRarity.Rare ? CardRarity.Rare : rar, titleKey = "c_s_dash", descKey = "c_s_dash_d", iconKey = "s_dash", weaponIdx = -1, value = 1f };
                default: return new UpgradeCard { effect = CardEffect.StatOverdrive, rarity = CardRarity.Legendary, titleKey = "c_s_over", descKey = "c_s_over_d", iconKey = "s_over", weaponIdx = -1, value = 22f };
            }
        }

        public bool PickCard(int index)
        {
            if (!DraftOpen || index < 0 || index >= Choices.Count) return false;
            UpgradeCard c = Choices[index];
            ApplyCard(c);
            PendingDrafts = Mathf.Max(0, PendingDrafts - 1);
            if (g != null) g.Sfx("grow", 0.85f);
            if (PendingDrafts > 0) RollChoices(false);
            else DraftOpen = false;
            return true;
        }

        public bool RerollDraft()
        {
            if (!DraftOpen || RunGold < RerollCost) return false;
            RunGold -= RerollCost;
            RerollsUsed++;
            RollChoices(false);
            if (g != null) g.Sfx("click", 0.75f);
            return true;
        }

        void ApplyCard(UpgradeCard c)
        {
            if (c.weaponIdx >= 0 && c.weaponIdx < WeaponCount)
            {
                WeaponLv[c.weaponIdx] = Mathf.Min(MaxWeaponLv, WeaponLv[c.weaponIdx] + 1);
                if (c.weaponIdx == (int)WeaponId.Sunblade)
                {
                    DamageMul += 0.14f;
                    CleaveRangeMul += 0.12f;
                }
                if (g != null && g.Weapons != null) g.Weapons.OnWeaponUpgraded((WeaponId)c.weaponIdx);
                return;
            }
            switch (c.effect)
            {
                case CardEffect.StatDamage: DamageMul += c.value / 100f; break;
                case CardEffect.StatAtkSpeed: AttackSpeedMul += c.value / 100f; break;
                case CardEffect.StatMoveSpeed: MoveSpeedMul += c.value / 100f; DashCdMul = Mathf.Max(0.45f, DashCdMul * 0.92f); break;
                case CardEffect.StatCrit: CritChance = Mathf.Min(0.85f, CritChance + c.value / 100f); CritMul += 0.2f; break;
                case CardEffect.StatMagnet: MagnetRadius *= (1f + c.value / 100f); XpMul += 0.1f; break;
                case CardEffect.StatMaxHp:
                    int add = Mathf.RoundToInt(c.value);
                    MaxHp += add;
                    if (g != null && g.Player != null) g.Player.Hp = Mathf.Min(MaxHp, g.Player.Hp + add);
                    break;
                case CardEffect.StatProjectile: BonusProj += Mathf.RoundToInt(c.value); break;
                case CardEffect.StatLifeSteal: LifeStealChance = Mathf.Min(0.35f, LifeStealChance + c.value / 100f); break;
                case CardEffect.StatDashBomb: DashBombLv++; break;
                case CardEffect.StatOverdrive:
                    DamageMul += 0.22f; AttackSpeedMul += 0.18f; MoveSpeedMul += 0.10f;
                    break;
            }
        }

        public void EndRun(bool victory)
        {
            if (RunOver) return;
            RunOver = true;
            DraftOpen = false;
            Victory = victory;
            int bonus = victory ? 120 : 0;
            RunGold += bonus;
            if (g != null && g.Meta != null)
                g.Meta.RecordRun(RunTime, Kills, RunGold, g.CanSave);
            if (g != null) g.Sfx(victory ? "levelup" : "hurt", 0.95f);
        }

        public int ComputeHitDamage(int baseDmg, out bool crit)
        {
            crit = Random.value < CritChance;
            float dmg = baseDmg * DamageMul * (crit ? CritMul : 1f);
            return Mathf.Max(1, Mathf.RoundToInt(dmg));
        }
    }
}
