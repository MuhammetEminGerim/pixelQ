using System.IO;
using UnityEngine;

namespace Filiz
{
    [System.Serializable]
    public class SaveData
    {
        public const int Version = 1;
        public int version = Version;
        public int seed;
        public int day;
        public float hour;
        public bool rotMode;
        public int[] terrain;
        public int[] obj;
        public int[] crop;
        public int[] hp;
        public int[] regrowDay;
        public bool[] watered;
        public int wood, stone, fiber, seedCount, cropCount;
        public int harvested, built, killed, chopped;
        public float px, pz, yaw;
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

        public static bool Save(SaveData d)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllText(SavePath, JsonUtility.ToJson(d));
                return true;
            }
            catch (System.Exception e)
            {
                Debug.Log("[Filiz] Save failed: " + e.Message);
                return false;
            }
        }

        public const int LegacyN = 44;
        public const int LegacyOffset = (Cfg.N - LegacyN) / 2;

        public static SaveData Load()
        {
            try
            {
                if (!File.Exists(SavePath)) return null;
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                if (d == null || d.version != SaveData.Version) return null;
                int n = Cfg.N * Cfg.N;
                bool cur = d.terrain != null && d.terrain.Length == n && d.obj != null && d.obj.Length == n && d.crop != null && d.crop.Length == n
                    && d.hp != null && d.hp.Length == n && d.regrowDay != null && d.regrowDay.Length == n && d.watered != null && d.watered.Length == n;
                if (cur) return d;
                int oldN = LegacyN * LegacyN;
                bool legacy = d.terrain != null && d.terrain.Length == oldN && d.obj != null && d.obj.Length == oldN && d.crop != null && d.crop.Length == oldN
                    && d.hp != null && d.hp.Length == oldN && d.regrowDay != null && d.regrowDay.Length == oldN && d.watered != null && d.watered.Length == oldN;
                if (!legacy) return null;
                return MigrateLegacy(d);
            }
            catch (System.Exception e)
            {
                Debug.Log("[Filiz] Load failed: " + e.Message);
                return null;
            }
        }

        static SaveData MigrateLegacy(SaveData old)
        {
            int n = Cfg.N * Cfg.N;
            var fresh = new WorldGrid();
            fresh.Generate(old.seed);
            var d = new SaveData
            {
                version = SaveData.Version, seed = old.seed, day = old.day, hour = old.hour, rotMode = old.rotMode,
                wood = old.wood, stone = old.stone, fiber = old.fiber, seedCount = old.seedCount, cropCount = old.cropCount,
                harvested = old.harvested, built = old.built, killed = old.killed, chopped = old.chopped,
                px = old.px, pz = old.pz, yaw = old.yaw, hpPlayer = old.hpPlayer,
                terrain = new int[n], obj = new int[n], crop = new int[n], hp = new int[n], regrowDay = new int[n], watered = new bool[n]
            };
            for (int i = 0; i < n; i++)
            {
                d.terrain[i] = (int)fresh.terrain[i]; d.obj[i] = (int)fresh.obj[i];
                d.crop[i] = fresh.crop[i]; d.hp[i] = fresh.hp[i]; d.regrowDay[i] = fresh.regrowDay[i]; d.watered[i] = fresh.watered[i];
            }
            int off = LegacyOffset;
            for (int oz = 0; oz < LegacyN; oz++)
                for (int ox = 0; ox < LegacyN; ox++)
                {
                    int oi = oz * LegacyN + ox;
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
