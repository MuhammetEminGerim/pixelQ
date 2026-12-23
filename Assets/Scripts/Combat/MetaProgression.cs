using System.IO;
using UnityEngine;

namespace Filiz
{
    public enum MetaStat : byte
    {
        Damage = 0,
        MaxHp = 1,
        Speed = 2,
        MagnetXp = 3,
        LuckCrit = 4,
        GoldGain = 5
    }

    [System.Serializable]
    public class MetaSaveData
    {
        public int bankGold;
        public int bestKills;
        public int totalKills;
        public int totalRuns;
        public float bestTime;
        public int unlockedAch;
        public int selectedHero;
        public int[] ranks = new int[6];
    }

    /// <summary>Permanent between-run progression saved to meta_roguelite.json (Megabonk / Brotato style).</summary>
    public class MetaProgression
    {
        public const int StatCount = 6;
        public const int MaxRank = 5;
        public MetaSaveData Data { get; private set; }

        static string MetaPath
        {
            get
            {
                string dir = string.IsNullOrEmpty(SaveSystem.OverrideDir) ? Application.persistentDataPath : SaveSystem.OverrideDir;
                return Path.Combine(dir, "meta_roguelite.json");
            }
        }

        public void Load()
        {
            Data = new MetaSaveData();
            try
            {
                if (File.Exists(MetaPath))
                {
                    string json = File.ReadAllText(MetaPath);
                    MetaSaveData d = JsonUtility.FromJson<MetaSaveData>(json);
                    if (d != null) Data = d;
                }
            }
            catch (System.Exception) { }
            if (Data.ranks == null || Data.ranks.Length != StatCount)
            {
                var fixedRanks = new int[StatCount];
                if (Data.ranks != null)
                    for (int i = 0; i < Mathf.Min(Data.ranks.Length, StatCount); i++) fixedRanks[i] = Mathf.Clamp(Data.ranks[i], 0, MaxRank);
                Data.ranks = fixedRanks;
            }
            HeroCatalog.Selected = (HeroId)Mathf.Clamp(Data.selectedHero, 0, HeroCatalog.Count - 1);
        }

        public void Save()
        {
            if (Data == null) return;
            try
            {
                string dir = Path.GetDirectoryName(MetaPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(MetaPath, JsonUtility.ToJson(Data, true));
            }
            catch (System.Exception) { }
        }

        public int GetRank(MetaStat s)
        {
            if (Data == null || Data.ranks == null) return 0;
            return Mathf.Clamp(Data.ranks[(int)s], 0, MaxRank);
        }

        public int UpgradeCost(MetaStat s)
        {
            int r = GetRank(s);
            if (r >= MaxRank) return 0;
            int[] baseCosts = { 35, 35, 30, 30, 40, 45 };
            return baseCosts[(int)s] + r * 35 + r * r * 15;
        }

        public bool CanBuy(MetaStat s)
        {
            int r = GetRank(s);
            return Data != null && r < MaxRank && Data.bankGold >= UpgradeCost(s);
        }

        public bool Buy(MetaStat s)
        {
            if (!CanBuy(s)) return false;
            Data.bankGold -= UpgradeCost(s);
            Data.ranks[(int)s]++;
            Save();
            return true;
        }

        public void RecordRun(float timeSec, int kills, int goldEarned, bool save = true)
        {
            if (Data == null) Load();
            Data.bankGold += Mathf.Max(0, goldEarned);
            Data.totalKills += Mathf.Max(0, kills);
            Data.totalRuns++;
            if (kills > Data.bestKills) Data.bestKills = kills;
            if (timeSec > Data.bestTime) Data.bestTime = timeSec;
            if (save) Save();
        }

        // Permanent stat multipliers applied at the start of every run
        public float DamageMul { get { return 1f + GetRank(MetaStat.Damage) * 0.12f; } }
        public int BonusMaxHp { get { return GetRank(MetaStat.MaxHp); } }
        public float SpeedMul { get { return 1f + GetRank(MetaStat.Speed) * 0.06f; } }
        public float DashCdMul { get { return Mathf.Max(0.55f, 1f - GetRank(MetaStat.Speed) * 0.08f); } }
        public float XpMul { get { return 1f + GetRank(MetaStat.MagnetXp) * 0.12f; } }
        public float MagnetMul { get { return 1f + GetRank(MetaStat.MagnetXp) * 0.18f; } }
        public float CritBonus { get { return GetRank(MetaStat.LuckCrit) * 0.05f; } }
        public float LuckBonus { get { return GetRank(MetaStat.LuckCrit) * 0.14f; } }
        public float GoldMul { get { return 1f + GetRank(MetaStat.GoldGain) * 0.20f; } }
    }
}
