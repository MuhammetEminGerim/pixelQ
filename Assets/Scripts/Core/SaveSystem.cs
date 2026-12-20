using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Filiz
{
    [System.Serializable]
    public class CellDelta
    {
        public int i;
        public int t, o, c, ct, h, r;
        public bool w;
    }

    [System.Serializable]
    public class SaveData
    {
        public const int Version = 2;
        public int version = Version;
        public int seed;
        public int day;
        public float hour;
        public bool rotMode;
        public int weather;
        // Legacy v1 full arrays (null in compact v2 files; hydrated on Load for callers).
        public int[] terrain;
        public int[] obj;
        public int[] crop;
        public int[] cropType;
        public int[] hp;
        public int[] regrowDay;
        public bool[] watered;
        // v2 delta-only grid.
        public int gridSize;
        public CellDelta[] deltas;
        public int wood, stone, fiber, seedCount, cropCount;
        public int gold, pendingGold, cabinLevel;
        public bool hasRod, hasTractor;
        public ItemCount[] extraItems;
        public ItemCount[] pendingShip;
        public string[] discoveredIds;
        public string[] completedQuests;
        public string[] openedChests;
        public int harvested, built, killed, chopped;
        public float px, pz, yaw;
        public float tractorX, tractorZ;
        public int hpPlayer;
    }

    [System.Serializable]
    public class SettingsData
    {
        public float music = 0.8f;
        public float sfx = 0.85f;
        public bool fullscreen = true;
        public int lang = 0;
        public bool retroPixel = false;
    }

    public static class Settings
    {
        public static float music = 0.8f;
        public static float sfx = 0.85f;
        public static bool fullscreen = true;
        public static bool retroPixel = false;

        public static SettingsData ToData()
        {
            return new SettingsData { music = music, sfx = sfx, fullscreen = fullscreen, lang = (int)Loc.Cur, retroPixel = retroPixel };
        }
    }

    public static class SaveSystem
    {
        /// <summary>Testlerde gerçek kayit dizini yerine geçici bir klasör kullanmak için.</summary>
        public static string OverrideDir;

        static string Dir
        {
            get { return string.IsNullOrEmpty(OverrideDir) ? Application.persistentDataPath : OverrideDir; }
        }

        public static string SavePath { get { return Path.Combine(Dir, "save.json"); } }
        public static string SettingsPath { get { return Path.Combine(Dir, "settings.json"); } }

        public const int LegacyN = 44;
        public const int LegacyOffset = (Cfg.N - LegacyN) / 2;
        public const int LegacyN96 = 96;

        static readonly Dictionary<int, WorldGrid> baselines = new Dictionary<int, WorldGrid>();

        static WorldGrid Baseline(int seed)
        {
            WorldGrid g;
            if (!baselines.TryGetValue(seed, out g))
            {
                g = new WorldGrid();
                g.Generate(seed);
                baselines[seed] = g;
            }
            return g;
        }

        static bool SameCell(WorldGrid b, int i, Terrain t, ObjType o, byte c, byte ct, byte h, int r, bool w)
        {
            return b.terrain[i] == t && b.obj[i] == o && b.crop[i] == c && b.cropType[i] == ct && b.hp[i] == h && b.regrowDay[i] == r && b.watered[i] == w;
        }

        /// <summary>Compacts full v2 arrays into delta-only cells against deterministic baseline.</summary>
        public static void BuildDeltas(SaveData d, WorldGrid grid)
        {
            d.version = SaveData.Version;
            d.gridSize = Cfg.N;
            WorldGrid b = Baseline(d.seed);
            var list = new List<CellDelta>(128);
            int n = Cfg.N * Cfg.N;
            for (int i = 0; i < n; i++)
            {
                if (SameCell(b, i, grid.terrain[i], grid.obj[i], grid.crop[i], grid.cropType[i], grid.hp[i], grid.regrowDay[i], grid.watered[i])) continue;
                list.Add(new CellDelta
                {
                    i = i, t = (int)grid.terrain[i], o = (int)grid.obj[i], c = grid.crop[i], ct = grid.cropType[i], h = grid.hp[i], r = grid.regrowDay[i], w = grid.watered[i]
                });
            }
            d.deltas = list.ToArray();
            d.terrain = null; d.obj = null; d.crop = null; d.cropType = null; d.hp = null; d.regrowDay = null; d.watered = null;
        }

        public static bool Save(SaveData d)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                if (d.version >= 2 && d.terrain == null && d.deltas == null) d.deltas = new CellDelta[0];
                File.WriteAllText(SavePath, JsonUtility.ToJson(d));
                return true;
            }
            catch (System.Exception e)
            {
                Debug.Log("[Filiz] Save failed: " + e.Message);
                return false;
            }
        }

        public static SaveData Load()
        {
            try
            {
                if (!File.Exists(SavePath)) return null;
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                if (d == null || d.version < 1 || d.version > SaveData.Version) return null;
                int n = Cfg.N * Cfg.N;
                if (d.terrain == null || d.terrain.Length == 0)
                {
                    if (d.version < 2 || d.gridSize != Cfg.N) return null;
                    return HydrateDelta(d);
                }
                if (d.terrain.Length == n && d.obj != null && d.obj.Length == n && d.crop != null && d.crop.Length == n
                    && d.hp != null && d.hp.Length == n && d.regrowDay != null && d.regrowDay.Length == n && d.watered != null && d.watered.Length == n)
                    return d;
                int side = (int)System.Math.Sqrt(d.terrain.Length);
                if (side != LegacyN && side != LegacyN96) return null;
                if (d.obj == null || d.obj.Length != side * side || d.crop == null || d.crop.Length != side * side
                    || d.hp == null || d.hp.Length != side * side || d.regrowDay == null || d.regrowDay.Length != side * side || d.watered == null || d.watered.Length != side * side)
                    return null;
                return MigrateLegacy(d, side);
            }
            catch (System.Exception e)
            {
                Debug.Log("[Filiz] Load failed: " + e.Message);
                return null;
            }
        }

        static SaveData HydrateDelta(SaveData src)
        {
            int n = Cfg.N * Cfg.N;
            WorldGrid b = Baseline(src.seed);
            var d = new SaveData
            {
                version = SaveData.Version, seed = src.seed, day = src.day, hour = src.hour, rotMode = src.rotMode, weather = src.weather,
                gridSize = Cfg.N, wood = src.wood, stone = src.stone, fiber = src.fiber, seedCount = src.seedCount, cropCount = src.cropCount,
                gold = src.gold, pendingGold = src.pendingGold, cabinLevel = src.cabinLevel, hasRod = src.hasRod, hasTractor = src.hasTractor,
                extraItems = src.extraItems, pendingShip = src.pendingShip, discoveredIds = src.discoveredIds, completedQuests = src.completedQuests, openedChests = src.openedChests,
                harvested = src.harvested, built = src.built, killed = src.killed, chopped = src.chopped,
                px = src.px, pz = src.pz, yaw = src.yaw, hpPlayer = src.hpPlayer,
                terrain = new int[n], obj = new int[n], crop = new int[n], cropType = new int[n], hp = new int[n], regrowDay = new int[n], watered = new bool[n]
            };
            for (int i = 0; i < n; i++)
            {
                d.terrain[i] = (int)b.terrain[i]; d.obj[i] = (int)b.obj[i];
                d.crop[i] = b.crop[i]; d.cropType[i] = b.cropType[i]; d.hp[i] = b.hp[i]; d.regrowDay[i] = b.regrowDay[i]; d.watered[i] = b.watered[i];
            }
            if (src.deltas != null)
            {
                for (int k = 0; k < src.deltas.Length; k++)
                {
                    CellDelta c = src.deltas[k];
                    if (c == null || c.i < 0 || c.i >= n) continue;
                    d.terrain[c.i] = c.t; d.obj[c.i] = c.o; d.crop[c.i] = (byte)c.c; d.cropType[c.i] = (byte)c.ct; d.hp[c.i] = (byte)c.h;
                    d.regrowDay[c.i] = c.r; d.watered[c.i] = c.w;
                }
            }
            return d;
        }

        static SaveData MigrateLegacy(SaveData old, int side)
        {
            int n = Cfg.N * Cfg.N;
            var fresh = Baseline(old.seed);
            var d = new SaveData
            {
                version = SaveData.Version, seed = old.seed, day = old.day, hour = old.hour, rotMode = old.rotMode, weather = old.weather,
                wood = old.wood, stone = old.stone, fiber = old.fiber, seedCount = old.seedCount, cropCount = old.cropCount,
                gold = old.gold, pendingGold = old.pendingGold, cabinLevel = old.cabinLevel, hasRod = old.hasRod, hasTractor = old.hasTractor,
                extraItems = old.extraItems, pendingShip = old.pendingShip, discoveredIds = old.discoveredIds, completedQuests = old.completedQuests, openedChests = old.openedChests,
                harvested = old.harvested, built = old.built, killed = old.killed, chopped = old.chopped,
                px = old.px, pz = old.pz, yaw = old.yaw, hpPlayer = old.hpPlayer,
                terrain = new int[n], obj = new int[n], crop = new int[n], cropType = new int[n], hp = new int[n], regrowDay = new int[n], watered = new bool[n]
            };
            for (int i = 0; i < n; i++)
            {
                d.terrain[i] = (int)fresh.terrain[i]; d.obj[i] = (int)fresh.obj[i];
                d.crop[i] = fresh.crop[i]; d.hp[i] = fresh.hp[i]; d.regrowDay[i] = fresh.regrowDay[i]; d.watered[i] = fresh.watered[i];
            }
            int off = (Cfg.N - side) / 2;
            int oldN = side * side;
            for (int oz = 0; oz < side; oz++)
                for (int ox = 0; ox < side; ox++)
                {
                    int oi = oz * side + ox;
                    int nx = ox + off, nz = oz + off;
                    if (nx < 0 || nz < 0 || nx >= Cfg.N || nz >= Cfg.N) continue;
                    int ni = nz * Cfg.N + nx;
                    d.terrain[ni] = old.terrain[oi]; d.obj[ni] = old.obj[oi];
                    d.crop[ni] = old.crop[oi]; d.hp[ni] = old.hp[oi];
                    d.regrowDay[ni] = old.regrowDay[oi]; d.watered[ni] = old.watered[oi];
                }
            return d;
        }

        public static void DeleteSave()
        {
            try
            {
                if (File.Exists(SavePath)) File.Delete(SavePath);
            }
            catch (System.Exception) { }
        }

        public static SettingsData LoadSettings()
        {
            try
            {
                if (!File.Exists(SettingsPath)) return new SettingsData();
                var s = JsonUtility.FromJson<SettingsData>(File.ReadAllText(SettingsPath));
                return s ?? new SettingsData();
            }
            catch (System.Exception)
            {
                return new SettingsData();
            }
        }

        public static bool SaveSettings(SettingsData s)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllText(SettingsPath, JsonUtility.ToJson(s));
                return true;
            }
            catch (System.Exception e)
            {
                Debug.Log("[Filiz] Settings save failed: " + e.Message);
                return false;
            }
        }
    }
}
