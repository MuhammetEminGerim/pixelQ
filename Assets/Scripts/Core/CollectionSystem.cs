using System.Collections.Generic;
using UnityEngine;

namespace Filiz
{
    /// <summary>LIFE-03: Collection Book (Doğa & Keşif Defteri) tracking 22 valley items with permanent chill passive bonuses.</summary>
    public class CollectionSystem
    {
        readonly HashSet<string> discovered = new HashSet<string>();
        GameBootstrap g;

        public int TotalCount { get { return EconomySystem.Catalog.Length; } }
        public int DiscoveredCount { get { return discovered.Count; } }
        public float SpeedMultiplier { get; private set; } = 1f;
        public float FishingZoneBonus { get; private set; } = 0f;

        public void Init(GameBootstrap game)
        {
            g = game;
            discovered.Clear();
            RecalcBonuses();
        }

        public bool IsDiscovered(string id)
        {
            return !string.IsNullOrEmpty(id) && discovered.Contains(id);
        }

        public bool Discover(string id, bool silent = false)
        {
            if (g == null || g.Economy == null || string.IsNullOrEmpty(id)) return false;
            if (g.Economy.GetDef(id) == null) return false;
            if (!discovered.Add(id)) return false;
            RecalcBonuses();
            if (!silent)
            {
                g.Sfx("discover", 0.85f);
                g.Toast(Loc.F("t_discover", g.Economy.ItemName(id), discovered.Count, TotalCount));
            }
            return true;
        }

        void RecalcBonuses()
        {
            int n = discovered.Count;
            float sell = n >= 16 ? 1.25f : (n >= 4 ? 1.10f : 1.0f);
            SpeedMultiplier = n >= 8 ? 1.12f : 1.0f;
            FishingZoneBonus = n >= 12 ? 0.14f : 0f;
            if (g != null && g.Economy != null) g.Economy.SellBonusMultiplier = sell;
        }

        public string[] Export()
        {
            var arr = new string[discovered.Count];
            discovered.CopyTo(arr);
            return arr;
        }

        public void Import(string[] ids)
        {
            discovered.Clear();
            if (ids != null)
                for (int i = 0; i < ids.Length; i++)
                    if (!string.IsNullOrEmpty(ids[i])) discovered.Add(ids[i]);
            RecalcBonuses();
        }
    }
}
