using System;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;

namespace ScrapRecyclingFactoryTycoon.States
{
    /// <summary>
    /// Tracks permanent state-completion milestone trophies across India:
    /// Bronze (10 states), Silver (20 states), Gold (30 states), and Diamond (36 states - Master Recycler of India).
    /// Awards one-time milestone gem bonuses and persists earned badges across New Game+ runs.
    /// </summary>
    public class TrophyManager : MonoBehaviour
    {
        public static TrophyManager Instance { get; private set; }

        public const int TierNone = 0;
        public const int TierBronze = 1;
        public const int TierSilver = 2;
        public const int TierGold = 3;
        public const int TierDiamond = 4;

        public const int BronzeThreshold = 10;
        public const int SilverThreshold = 20;
        public const int GoldThreshold = 30;
        public const int DiamondThreshold = 36;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            EventBus.OnStateCompleted += OnStateCompletedHandler;
            EventBus.OnGameStateChanged += OnGameStateChangedHandler;
        }

        private void OnDisable()
        {
            EventBus.OnStateCompleted -= OnStateCompletedHandler;
            EventBus.OnGameStateChanged -= OnGameStateChangedHandler;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("[TrophyManager]");
            go.AddComponent<TrophyManager>();
        }

        private void OnStateCompletedHandler(string _, string __) => EvaluateAndAwardTrophies(true);

        private void OnGameStateChangedHandler(GameState state)
        {
            if (state == GameState.Playing)
                EvaluateAndAwardTrophies(false);
        }

        /// <summary>Re-evaluates earned flags quietly after save loads/resets.</summary>
        public void SyncFromSaveData() => EvaluateAndAwardTrophies(false);

        /// <summary>
        /// Checks completed states against 10/20/30/36 milestones and awards any newly unlocked trophy.
        /// Returns highest newly unlocked tier (0 if none unlocked during this check).
        /// </summary>
        public int EvaluateAndAwardTrophies(bool awardBonusGems = true)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Data == null) return TierNone;

            int completed = GetEffectiveCompletedCount();
            int newlyUnlocked = TierNone;
            int totalGemBonus = 0;

            if (completed >= BronzeThreshold && !gm.Data.bronzeTrophyEarned)
            {
                gm.Data.bronzeTrophyEarned = true;
                newlyUnlocked = Math.Max(newlyUnlocked, TierBronze);
                totalGemBonus += 25;
            }
            if (completed >= SilverThreshold && !gm.Data.silverTrophyEarned)
            {
                gm.Data.silverTrophyEarned = true;
                newlyUnlocked = Math.Max(newlyUnlocked, TierSilver);
                totalGemBonus += 50;
            }
            if (completed >= GoldThreshold && !gm.Data.goldTrophyEarned)
            {
                gm.Data.goldTrophyEarned = true;
                newlyUnlocked = Math.Max(newlyUnlocked, TierGold);
                totalGemBonus += 100;
            }
            if (completed >= DiamondThreshold && !gm.Data.diamondTrophyEarned)
            {
                gm.Data.diamondTrophyEarned = true;
                gm.Data.greenIndiaCompleted = true;
                gm.Data.greenScore = 100f;
                newlyUnlocked = Math.Max(newlyUnlocked, TierDiamond);
                totalGemBonus += 250;
            }

            int highest = GetHighestTier();
            if (highest > gm.Data.trophyTier)
                gm.Data.trophyTier = highest;

            if (newlyUnlocked > TierNone)
            {
                if (awardBonusGems && totalGemBonus > 0)
                    gm.AddGems(totalGemBonus);

                gm.SaveNow();
                EventBus.RaiseTrophyEarned(newlyUnlocked, GetTrophyTitle(newlyUnlocked));
            }

            return newlyUnlocked;
        }

        public bool HasTrophy(int tier)
        {
            var d = GameManager.Instance != null ? GameManager.Instance.Data : null;
            if (d == null) return false;

            switch (tier)
            {
                case TierBronze: return d.bronzeTrophyEarned || d.trophyTier >= TierBronze;
                case TierSilver: return d.silverTrophyEarned || d.trophyTier >= TierSilver;
                case TierGold: return d.goldTrophyEarned || d.trophyTier >= TierGold;
                case TierDiamond: return d.diamondTrophyEarned || d.trophyTier >= TierDiamond || d.greenIndiaCompleted;
                default: return false;
            }
        }

        public int GetHighestTier()
        {
            if (HasTrophy(TierDiamond)) return TierDiamond;
            if (HasTrophy(TierGold)) return TierGold;
            if (HasTrophy(TierSilver)) return TierSilver;
            if (HasTrophy(TierBronze)) return TierBronze;
            return TierNone;
        }

        public string GetHighestTrophyName()
        {
            int tier = GetHighestTier();
            return tier == TierNone ? "NONE YET" : GetTrophyTitle(tier);
        }

        public static string GetTrophyTitle(int tier)
        {
            switch (tier)
            {
                case TierBronze: return "BRONZE RECYCLER";
                case TierSilver: return "SILVER RECYCLER";
                case TierGold: return "GOLD RECYCLER";
                case TierDiamond: return "MASTER RECYCLER OF INDIA";
                default: return "ASPIRING RECYCLER";
            }
        }

        public static string GetTrophyShortBadge(int tier)
        {
            switch (tier)
            {
                case TierBronze: return "BRZ";
                case TierSilver: return "SLV";
                case TierGold: return "GLD";
                case TierDiamond: return "IND";
                default: return "-";
            }
        }

        public static int GetTrophyRequirement(int tier)
        {
            switch (tier)
            {
                case TierBronze: return BronzeThreshold;
                case TierSilver: return SilverThreshold;
                case TierGold: return GoldThreshold;
                case TierDiamond: return DiamondThreshold;
                default: return 0;
            }
        }

        public static Color GetTrophyColor(int tier)
        {
            switch (tier)
            {
                case TierBronze: return new Color(0.84f, 0.52f, 0.24f, 1f);
                case TierSilver: return new Color(0.82f, 0.87f, 0.94f, 1f);
                case TierGold: return new Color(1.00f, 0.82f, 0.28f, 1f);
                case TierDiamond: return new Color(0.24f, 0.92f, 0.68f, 1f);
                default: return new Color(0.42f, 0.48f, 0.58f, 1f);
            }
        }

        public string GetNextMilestoneText()
        {
            int done = GetEffectiveCompletedCount();
            if (done < BronzeThreshold) return $"NEXT TROPHY: BRONZE ({done}/{BronzeThreshold})";
            if (done < SilverThreshold) return $"NEXT TROPHY: SILVER ({done}/{SilverThreshold})";
            if (done < GoldThreshold) return $"NEXT TROPHY: GOLD ({done}/{GoldThreshold})";
            if (done < DiamondThreshold) return $"NEXT TROPHY: DIAMOND ({done}/{DiamondThreshold})";
            return "TROPHY: MASTER RECYCLER OF INDIA";
        }

        private static int GetEffectiveCompletedCount()
        {
            var spm = StateProgressionManager.Instance;
            if (spm != null) return spm.GetCompletedStateCount();
            var d = GameManager.Instance != null ? GameManager.Instance.Data : null;
            return d != null ? d.stateCompletionCount : 0;
        }
    }
}
