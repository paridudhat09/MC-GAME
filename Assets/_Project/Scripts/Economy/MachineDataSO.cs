using System;
using UnityEngine;

namespace ScrapRecyclingFactoryTycoon.Economy
{
    /// <summary>
    /// ScriptableObject balancing profile for each factory processing machine
    /// (Sorter, Shredder, Washer, Melter, Packer).
    /// </summary>
    [CreateAssetMenu(fileName = "MachineData", menuName = "ScrapRecyclingFactoryTycoon/Machine Data")]
    public class MachineDataSO : ScriptableObject
    {
        [Header("Identity")]
        public string machineId = "sorter";
        public string displayName = "Sorter";
        [TextArea(1, 2)] public string description = "Separates raw plastic, metal, and glass scrap.";
        [Min(1)] public int unlockStage = 1;
        public Color accentColor = new Color(0.20f, 0.56f, 0.96f);

        [Header("Economy & Scaling")]
        [Min(1)] public double baseCost = 50.0;
        [Min(1.01f)] public float costGrowth = 1.15f;
        [Min(0.1f)] public double baseOutputPerSec = 5.0;
        [Min(1)] public int maxLevel = 250;

        [Header("Machine Speed & Quality")]
        [Min(0.1f)] public float baseSpeed = 1.0f;
        [Min(0f)] public float speedPerLevel = 0.04f;
        [Min(1f)] public float baseQuality = 1.0f;

        /// <summary>
        /// Single-level upgrade cost: baseCost * costGrowth^currentLevel.
        /// </summary>
        public double GetUpgradeCost(int currentLevel)
        {
            int lvl = Math.Max(0, currentLevel);
            return Math.Ceiling(baseCost * Math.Pow(costGrowth, lvl));
        }

        /// <summary>
        /// Closed-form geometric series cost for upgrading count levels starting from currentLevel.
        /// </summary>
        public double GetBulkUpgradeCost(int currentLevel, int count)
        {
            if (count <= 0) return 0.0;
            int lvl = Math.Max(0, currentLevel);
            int clampedCount = Math.Min(count, Math.Max(0, maxLevel - lvl));
            if (clampedCount <= 0) return 0.0;
            if (clampedCount == 1) return GetUpgradeCost(lvl);

            double g = costGrowth;
            double first = baseCost * Math.Pow(g, lvl);
            double total = first * ((Math.Pow(g, clampedCount) - 1.0) / (g - 1.0));
            return Math.Ceiling(total);
        }

        /// <summary>
        /// Computes how many full levels can be purchased with availableCoins.
        /// </summary>
        public int GetMaxAffordableCount(int currentLevel, double availableCoins)
        {
            int lvl = Math.Max(0, currentLevel);
            int remaining = Math.Max(0, maxLevel - lvl);
            if (remaining <= 0 || availableCoins <= 0.0) return 0;

            double g = costGrowth;
            double first = baseCost * Math.Pow(g, lvl);
            if (availableCoins < Math.Ceiling(first)) return 0;

            double ratio = 1.0 + (availableCoins * (g - 1.0) / first);
            int est = Math.Min(remaining, Math.Max(0, (int)Math.Floor(Math.Log(ratio) / Math.Log(g))));

            // Guard floating-point rounding near exact boundary
            while (est < remaining && GetBulkUpgradeCost(lvl, est + 1) <= availableCoins)
                est++;
            while (est > 0 && GetBulkUpgradeCost(lvl, est) > availableCoins)
                est--;

            return est;
        }

        /// <summary>
        /// Returns milestone multiplier (e.g. x2 output every 25 levels).
        /// </summary>
        public double GetMilestoneMultiplier(int level, int milestoneInterval = 25, float perMilestone = 2.0f)
        {
            if (level <= 0 || milestoneInterval <= 0) return 1.0;
            int milestones = level / milestoneInterval;
            return Math.Pow(perMilestone, milestones);
        }

        /// <summary>
        /// Output per second: baseOutput * level * milestoneMultiplier.
        /// </summary>
        public double GetOutputPerSec(int level, int milestoneInterval = 25, float perMilestone = 2.0f)
        {
            if (level <= 0) return 0.0;
            return baseOutputPerSec * level * GetMilestoneMultiplier(level, milestoneInterval, perMilestone);
        }

        /// <summary>
        /// Processing animation speed factor at the given level.
        /// </summary>
        public float GetSpeedAtLevel(int level)
        {
            return baseSpeed + Mathf.Max(0, level - 1) * speedPerLevel;
        }
    }
}
