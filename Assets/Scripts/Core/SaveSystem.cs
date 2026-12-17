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
    }

    public static class Settings
    {
        public static float music = 0.8f;
        public static float sfx = 0.85f;
        public static bool fullscreen = true;

        public static SettingsData ToData()
        {
            return new SettingsData { music = music, sfx = sfx, fullscreen = fullscreen, lang = (int)Loc.Cur };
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

        public static SaveData Load()
        {
            try
            {
                if (!File.Exists(SavePath)) return null;
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                if (d == null || d.version != SaveData.Version) return null;
                int n = Cfg.N * Cfg.N;
                if (d.terrain == null || d.terrain.Length != n || d.obj == null || d.obj.Length != n || d.crop == null || d.crop.Length != n
                    || d.hp == null || d.hp.Length != n || d.regrowDay == null || d.regrowDay.Length != n || d.watered == null || d.watered.Length != n) return null;
                return d;
            }
            catch (System.Exception e)
            {
                Debug.Log("[Filiz] Load failed: " + e.Message);
                return null;
            }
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
