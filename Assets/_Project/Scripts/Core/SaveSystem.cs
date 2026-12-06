using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace ScrapRecyclingFactoryTycoon.Core
{
    /// <summary>
    /// Handles atomic JSON persistence, SHA-256 checksum verification, backup fallback recovery,
    /// schema migration, and device-clock tampering checks.
    /// </summary>
    public static class SaveSystem
    {
        private const string MainFileName = "srft_save_main.json";
        private const string BackupFileName = "srft_save_backup.json";
        private const string ChecksumSalt = "SRFT_TYCOON_V1_GUARD";
        private static readonly TimeSpan ClockTolerance = TimeSpan.FromMinutes(5);

        [Serializable]
        private class SaveEnvelope
        {
            public string payload;
            public string checksum;
        }

        public static string MainPath => Path.Combine(Application.persistentDataPath, MainFileName);
        public static string BackupPath => Path.Combine(Application.persistentDataPath, BackupFileName);

        /// <summary>
        /// True if the last load or save detected that the system clock moved backwards.
        /// </summary>
        public static bool ClockTamperDetected { get; private set; }

        /// <summary>
        /// Saves the provided SaveData atomically with checksum and backup rotation.
        /// </summary>
        public static bool Save(SaveData data)
        {
            if (data == null) return false;

            try
            {
                long nowTicks = DateTime.UtcNow.Ticks;
                if (IsClockTampered(data, nowTicks))
                {
                    ClockTamperDetected = true;
                }
                else
                {
                    data.lastKnownUtcTicks = Math.Max(data.lastKnownUtcTicks, nowTicks);
                }

                data.lastSavedUtcTicks = nowTicks;
                data.version = SaveData.CurrentSchemaVersion;

                string payload = JsonUtility.ToJson(data, false);
                var envelope = new SaveEnvelope
                {
                    payload = payload,
                    checksum = ComputeChecksum(payload)
                };
                string serialized = JsonUtility.ToJson(envelope, false);

                string dir = Path.GetDirectoryName(MainPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                if (File.Exists(MainPath))
                    File.Copy(MainPath, BackupPath, true);

                File.WriteAllText(MainPath, serialized, Encoding.UTF8);
                EventBus.RaiseSaveCompleted();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Save failed: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Loads SaveData from primary storage, falling back to backup if corrupt, or creating defaults.
        /// </summary>
        public static SaveData Load()
        {
            ClockTamperDetected = false;

            if (TryReadEnvelope(MainPath, out SaveData primary))
                return MigrateIfNeeded(primary);

            if (TryReadEnvelope(BackupPath, out SaveData backup))
            {
                Debug.LogWarning("[SaveSystem] Primary save corrupt or missing; restored from backup.");
                return MigrateIfNeeded(backup);
            }

            return SaveData.CreateDefault();
        }

        /// <summary>
        /// Checks whether the device UTC clock moved backwards beyond the allowed tolerance.
        /// </summary>
        public static bool IsClockTampered(SaveData data, long utcNowTicks)
        {
            if (data == null || data.lastKnownUtcTicks <= 0)
                return false;

            return utcNowTicks + ClockTolerance.Ticks < data.lastKnownUtcTicks;
        }

        /// <summary>
        /// Deletes primary and backup save files from disk.
        /// </summary>
        public static void DeleteAllSaves()
        {
            try
            {
                if (File.Exists(MainPath)) File.Delete(MainPath);
                if (File.Exists(BackupPath)) File.Delete(BackupPath);
                ClockTamperDetected = false;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] DeleteAllSaves failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Builds a full Stage 10 completed showcase SaveData (all 10 stages, all 6 machines,
        /// all 5 bots, and all 4 Eco City Districts active) for inspecting the complete factory.
        /// </summary>
        public static SaveData CreateFullCompletePreviewSave()
        {
            var data = SaveData.CreateDefault();
            data.currentStage = 10;
            data.starterBuildStep = 2;
            data.automationUnlocked = true;
            data.tutorialCompleted = true;
            data.coins = 85000000.0;
            data.lifetimeCoinsThisRun = 1500000000.0;
            data.lifetimeCoinsAllTime = 2500000000.0;
            data.gems = 500;
            data.greenPoints = 15;
            data.greenScore = 100f;
            data.rebirthCount = 1;
            data.playerLevel = 25;
            data.totalOrdersCompleted = 24;
            data.orderStreak = 6;
            data.totalShipments = 18;

            data.machines.Add(new LevelEntry { id = "sorter", level = 50, unlocked = true });
            data.machines.Add(new LevelEntry { id = "shredder", level = 35, unlocked = true });
            data.machines.Add(new LevelEntry { id = "washer", level = 30, unlocked = true });
            data.machines.Add(new LevelEntry { id = "melter", level = 25, unlocked = true });
            data.machines.Add(new LevelEntry { id = "packer", level = 25, unlocked = true });
            data.machines.Add(new LevelEntry { id = "dock_packer", level = 25, unlocked = true });

            data.workers.Add(new LevelEntry { id = "collector", level = 10, unlocked = true });
            data.workers.Add(new LevelEntry { id = "loader", level = 8, unlocked = true });
            data.workers.Add(new LevelEntry { id = "repair", level = 6, unlocked = true });
            data.workers.Add(new LevelEntry { id = "seller", level = 6, unlocked = true });
            data.workers.Add(new LevelEntry { id = "packer_bot", level = 6, unlocked = true });

            data.districts.Add(new LevelEntry { id = "city_suburbs", level = 5, unlocked = true });
            data.districts.Add(new LevelEntry { id = "city_harbor", level = 4, unlocked = true });
            data.districts.Add(new LevelEntry { id = "city_solar", level = 3, unlocked = true });
            data.districts.Add(new LevelEntry { id = "city_metro", level = 2, unlocked = true });
            return data;
        }

        private static bool TryReadEnvelope(string path, out SaveData data)
        {
            data = null;
            if (!File.Exists(path)) return false;

            try
            {
                string raw = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(raw)) return false;

                var env = JsonUtility.FromJson<SaveEnvelope>(raw);
                if (env == null || string.IsNullOrEmpty(env.payload) || string.IsNullOrEmpty(env.checksum))
                    return false;

                string expected = ComputeChecksum(env.payload);
                if (!string.Equals(env.checksum, expected, StringComparison.Ordinal))
                    return false;

                data = JsonUtility.FromJson<SaveData>(env.payload);
                if (data == null) return false;

                if (IsClockTampered(data, DateTime.UtcNow.Ticks))
                    ClockTamperDetected = true;

                return true;
            }
            catch
            {
                return false;
            }
        }

        private static SaveData MigrateIfNeeded(SaveData data)
        {
            if (data.settings == null) data.settings = new GameSettingsData();
            if (data.machines == null) data.machines = new System.Collections.Generic.List<LevelEntry>();
            if (data.workers == null) data.workers = new System.Collections.Generic.List<LevelEntry>();
            if (data.districts == null) data.districts = new System.Collections.Generic.List<LevelEntry>();
            if (data.stateProgress == null) data.stateProgress = new System.Collections.Generic.List<StateProgressEntry>();
            for (int i = 0; i < data.stateProgress.Count; i++)
            {
                var sp = data.stateProgress[i];
                if (sp == null) continue;
                if (sp.machines == null) sp.machines = new System.Collections.Generic.List<LevelEntry>();
                if (sp.workers == null) sp.workers = new System.Collections.Generic.List<LevelEntry>();
                sp.currentStage = Math.Max(1, sp.currentStage);
            }
            if (string.IsNullOrEmpty(data.currentStateId)) data.currentStateId = "gujarat";
            if (data.unlockedSkins == null || data.unlockedSkins.Count == 0)
                data.unlockedSkins = new System.Collections.Generic.List<string> { "default" };
            if (string.IsNullOrEmpty(data.equippedSkin))
                data.equippedSkin = "default";
            data.currentStage = Math.Max(1, data.currentStage);
            data.playerLevel = Math.Max(1, data.playerLevel);
            data.trophyTier = Math.Max(0, Math.Min(4, data.trophyTier));
            data.newGamePlusLevel = Math.Max(0, data.newGamePlusLevel);
            if (data.trophyTier >= 1) data.bronzeTrophyEarned = true;
            if (data.trophyTier >= 2) data.silverTrophyEarned = true;
            if (data.trophyTier >= 3) data.goldTrophyEarned = true;
            if (data.trophyTier >= 4 || data.greenIndiaCompleted)
            {
                data.diamondTrophyEarned = true;
                data.trophyTier = 4;
            }
            data.version = SaveData.CurrentSchemaVersion;
            return data;
        }

        private static string ComputeChecksum(string payload)
        {
            using var sha = SHA256.Create();
            byte[] bytes = Encoding.UTF8.GetBytes(payload + ChecksumSalt);
            byte[] hash = sha.ComputeHash(bytes);
            var sb = new StringBuilder(hash.Length * 2);
            foreach (byte b in hash)
                sb.Append(b.ToString("x2"));
            return sb.ToString();
        }
    }
}
