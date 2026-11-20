using UnityEngine;

namespace ScrapRecyclingFactoryTycoon.Economy
{
    /// <summary>
    /// Global economy tuning constants for idle income ticks, upgrade curves,
    /// milestone bonuses, offline cap/rate, and Eco Rebirth prestige math.
    /// </summary>
    [CreateAssetMenu(fileName = "EconomyConfig", menuName = "ScrapRecyclingFactoryTycoon/Economy Config")]
    public class EconomyConfigSO : ScriptableObject
    {
        [Header("Idle Production Tick")]
        [Min(0.05f)] public float tickIntervalSeconds = 0.1f;
        public double startingBaseIncomePerSec = 4.0;

        [Header("Upgrade & Milestone Curves")]
        [Min(1.01f)] public float defaultCostGrowth = 1.15f;
        [Min(5)] public int milestoneInterval = 25;
        [Min(1.1f)] public float milestoneMultiplier = 2.0f;

        [Header("Multipliers")]
        [Min(0f)] public float greenPointBonusPerPoint = 0.10f;
        [Min(1f)] public float temporaryBoostMultiplier = 2.0f;

        [Header("Offline Earnings")]
        [Min(0.1f)] public float maxOfflineHours = 8.0f;
        [Range(0.05f, 1f)] public float offlineRateMultiplier = 0.5f;
        [Min(1f)] public float minOfflineSecondsToShowPopup = 60.0f;

        [Header("Player XP")]
        public double baseXpPerLevel = 100.0;
        [Min(1.05f)] public float xpLevelGrowth = 1.35f;
        public float xpPerCoinFactor = 0.25f;

        [Header("Eco Rebirth Formula")]
        public double rebirthLifetimeDivisor = 1_000_000_000.0;
        [Min(1)] public int rebirthMinStage = 10;
    }
}
