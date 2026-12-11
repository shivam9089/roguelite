using System;
using System.IO;
using UnityEngine;

namespace Roguelite
{
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int bestWave;
        public int bestKills;
        public float bestTime;
        public int totalRuns;
        public int totalKills;
        public float masterVolume = 0.8f;
        public bool screenShake = true;
    }

    /// <summary>
    /// JSON save file in persistentDataPath (IndexedDB on WebGL). Writes go to a temp file first so a crash
    /// mid-write can't corrupt the save; a corrupt file is backed up and replaced with defaults.
    /// </summary>
    public static class SaveSystem
    {
        /// <summary>Tests point this at a temp file so they never touch the real save.</summary>
        public static string PathOverride;

        static SaveData data;

        public static string FilePath => PathOverride ?? Path.Combine(Application.persistentDataPath, "save.json");
        public static SaveData Data => data ??= Load();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => data = null;

        /// <summary>Drop the cached data so the next access re-reads the file.</summary>
        public static void Reload() => data = null;

        static SaveData Load()
        {
            string path = FilePath;
            if (!File.Exists(path)) return new SaveData();
            try
            {
                var loaded = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                return Migrate(loaded ?? new SaveData());
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] Save file unreadable, starting fresh. Backup at {path}.corrupt\n{e.Message}");
                File.Copy(path, path + ".corrupt", overwrite: true);
                return new SaveData();
            }
        }

        static SaveData Migrate(SaveData loaded)
        {
            // Example for the future:
            // if (loaded.version < 2) { loaded.newField = default; }
            loaded.version = SaveData.CurrentVersion;
            return loaded;
        }

        public static void Save()
        {
            string path = FilePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(Data, prettyPrint: true));
            if (File.Exists(path)) File.Delete(path);
            File.Move(temp, path);
        }

        /// <summary>Updates lifetime stats and bests, then saves. Returns true for a new best (highest wave, ties broken by kills).</summary>
        public static bool RecordRun(int wave, int kills, float timeSurvived)
        {
            var d = Data;
            d.totalRuns++;
            d.totalKills += kills;
            bool isBest = wave > d.bestWave || (wave == d.bestWave && kills > d.bestKills);
            if (isBest)
            {
                d.bestWave = wave;
                d.bestKills = kills;
                d.bestTime = timeSurvived;
            }
            Save();
            return isBest;
        }
    }
}
