using System;
using System.Collections.Generic;

namespace ScrapRecyclingFactoryTycoon.Core
{
    /// <summary>
    /// Serializable key-level record for machines, workers, and city districts.
    /// </summary>
    [Serializable]
    public class LevelEntry
    {
        public string id;
        public int level;
        public bool unlocked;
    }

    /// <summary>
    /// Serializable buyer order contract persisted cleanly across sessions.
    /// </summary>
    [Serializable]
    public class BuyerOrderEntry
    {
        public string orderId;
        public string buyerName;
        public string resourceName;
        public string resourceType;
        public int requiredUnits;
        public int deliveredUnits;
        public double coinReward;
        public int gemReward;
        public float remainingSeconds;
        public float durationSeconds;
        public int minStage;
    }

    /// <summary>
    /// Serializable per-state progression entry for India Map multi-state system.
    /// Tracks unlock/completion status and stores a full factory snapshot when switching states.
    /// </summary>
    [Serializable]
    public class StateProgressEntry
    {
        public string stateId;
        public int highestStage;         // 0 = not started, 1-10
        public bool completed;           // true if Stage 10 state completion claimed
        public bool unlocked;            // true if player can enter this state
        public double lifetimeCoinsInState;

        // Per-state factory snapshot (M14)
        public bool hasSnapshot;
        public int currentStage = 1;
        public double coins = 500.0;
        public double lifetimeCoinsThisRun = 500.0;
        public int starterBuildStep = 0;
        public bool automationUnlocked = false;
        public List<LevelEntry> machines = new List<LevelEntry>();
        public List<LevelEntry> workers = new List<LevelEntry>();
    }

    /// <summary>
    /// Serializable player settings block persisted across sessions.
    /// </summary>
    [Serializable]
    public class GameSettingsData
    {
        public bool musicEnabled = true;
        public bool sfxEnabled = true;
        public bool vibrationEnabled = true;
        public float musicVolume = 0.8f;
        public float sfxVolume = 1.0f;
        public string languageCode = "en";
        public int qualityLevel = 1;
        public int targetFps = 60;
        public bool notificationsEnabled = true;
    }

    /// <summary>
    /// Complete root save state persisted as JSON with versioning and anti-tamper metadata.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentSchemaVersion = 1;

        public int version = CurrentSchemaVersion;

        // Economy & Progression
        public double coins = 150.0;
        public double lifetimeCoinsThisRun = 150.0;
        public double lifetimeCoinsAllTime = 150.0;
        public int gems = 15;
        public int greenPoints = 0;
        public float greenScore = 5f;
        public int currentStage = 1;
        public int rebirthCount = 0;
        public int playerLevel = 1;
        public float playerXp = 0f;
        public int totalOrdersCompleted = 0;
        public int orderStreak = 0;
        public int totalShipments = 0;

        // Machines, Workers, City, Skins
        public List<LevelEntry> machines = new List<LevelEntry>();
        public List<LevelEntry> workers = new List<LevelEntry>();
        public List<LevelEntry> districts = new List<LevelEntry>();
        public List<BuyerOrderEntry> activeOrders = new List<BuyerOrderEntry>();
        public List<string> unlockedSkins = new List<string> { "default" };
        public string equippedSkin = "default";

        // Timestamps & Anti-Tamper (UTC ticks)
        public long lastSavedUtcTicks = 0;
        public long lastKnownUtcTicks = 0;
        public long lastDailyClaimUtcTicks = 0;
        public int dailyLoginStreak = 0;
        public long lastFreeGiftUtcTicks = 0;
        public float boost2xRemainingSeconds = 0f;

        // India Map State Progression (M12)
        public string currentStateId = "gujarat";
        public int stateCompletionCount = 0;
        public int stateMasteryPoints = 0;
        public List<StateProgressEntry> stateProgress = new List<StateProgressEntry>();

        // Green India Finale & Trophies (M15)
        public bool greenIndiaCompleted = false;
        public int trophyTier = 0;               // 0=None, 1=Bronze(10), 2=Silver(20), 3=Gold(30), 4=Diamond(36)
        public bool bronzeTrophyEarned = false;
        public bool silverTrophyEarned = false;
        public bool goldTrophyEarned = false;
        public bool diamondTrophyEarned = false;
        public int newGamePlusLevel = 0;         // 0=Normal, 1+=New Game+ (2x difficulty & boosted rewards)

        // Onboarding & Automation Progression
        public bool adsRemoved = false;
        public bool starterPackClaimed = false;
        public bool tutorialCompleted = false;
        public int tutorialStep = 0;
        public int starterBuildStep = 0;      // 0: Truck Arrived, 1: Track Built, 2: Sorter Built
        public bool automationUnlocked = false;
        public bool rateUsPrompted = false;

        // Settings
        public GameSettingsData settings = new GameSettingsData();

        /// <summary>
        /// Creates a fresh default save state for a new player.
        /// </summary>
        public static SaveData CreateDefault()
        {
            long now = DateTime.UtcNow.Ticks;
            return new SaveData
            {
                version = CurrentSchemaVersion,
                lastSavedUtcTicks = now,
                lastKnownUtcTicks = now,
                settings = new GameSettingsData()
            };
        }
    }
}
