using System;
using UnityEngine;

namespace ScrapRecyclingFactoryTycoon.Economy
{
    /// <summary>
    /// ScriptableObject balancing profile for automated factory bots
    /// (Collector Bot, Loader Bot, Repair Drone, Seller AI).
    /// </summary>
    [CreateAssetMenu(fileName = "WorkerData", menuName = "ScrapRecyclingFactoryTycoon/Worker Data")]
    public class WorkerDataSO : ScriptableObject
    {
        [Header("Identity")]
        public string workerId = "collector";
        public string displayName = "Collector Bot";
        [TextArea(1, 2)] public string roleDescription = "Collects raw scrap from trucks to conveyor.";
        [Min(1)] public int unlockStage = 1;
        public Color accentColor = new Color(0.24f, 0.72f, 0.98f);

        [Header("Costs & Levels")]
        [Min(1)] public double hireCost = 250.0;
        [Min(1)] public double baseUpgradeCost = 150.0;
        [Min(1.01f)] public float costGrowth = 1.15f;
        [Min(1)] public int maxLevel = 100;

        [Header("Stats & Economy Bonus")]
        [Min(0.5f)] public float baseSpeed = 2.0f;
        [Min(0f)] public float speedPerLevel = 0.2f;
        [Min(1)] public int baseCapacity = 2;
        [Min(0)] public int capacityPerFiveLevels = 1;
        [Min(0f)] public float incomeBonusPerLevel = 0.05f;

        /// <summary>
        /// Cost to hire initially (if not unlocked) or upgrade to next level.
        /// </summary>
        public double GetActionCost(int currentLevel, bool unlocked)
        {
            if (!unlocked) return Math.Ceiling(hireCost);
            return Math.Ceiling(baseUpgradeCost * Math.Pow(costGrowth, Math.Max(0, currentLevel)));
        }

        /// <summary>
        /// Fractional multiplier boost added to factory workerBonus when unlocked.
        /// </summary>
        public double GetIncomeBonusFraction(int level, bool unlocked)
        {
            if (!unlocked || level <= 0) return 0.0;
            return level * (double)incomeBonusPerLevel;
        }

        public float GetSpeed(int level) => baseSpeed + Mathf.Max(0, level - 1) * speedPerLevel;

        public int GetCapacity(int level) => baseCapacity + (Math.Max(0, level - 1) / 5) * capacityPerFiveLevels;
    }
}
