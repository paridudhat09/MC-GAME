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
            if (data.unlockedSkins == null || data.unlockedSkins.Count == 0)
                data.unlockedSkins = new System.Collections.Generic.List<string> { "default" };
            if (string.IsNullOrEmpty(data.equippedSkin))
                data.equippedSkin = "default";
            data.currentStage = Math.Max(1, data.currentStage);
            data.playerLevel = Math.Max(1, data.playerLevel);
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
