using UnityEngine;

namespace ScrapRecyclingFactoryTycoon.States
{
    /// <summary>
    /// ScriptableObject defining one Indian state/UT for the multi-state progression map.
    /// Each state is a "world" the player completes by finishing Stages 1-10 within it.
    /// </summary>
    [CreateAssetMenu(fileName = "IndianState", menuName = "ScrapRecyclingFactoryTycoon/Indian State")]
    public class IndianStateSO : ScriptableObject
    {
        [Header("Identity")]
        public string stateId = "gujarat";
        public string displayName = "Gujarat";
        [TextArea(1, 2)] public string specialtyName = "Scrap Hub";
        [TextArea(1, 3)] public string specialtyDescription = "Ship-breaking capital of India.";

        [Header("Progression")]
        [Range(1, 36)] public int unlockOrder = 1;
        [Range(1, 5)]  public int difficultyTier = 1;

        [Header("Economy Modifiers")]
        [Min(1f)]   public float costMultiplier = 1.0f;
        [Min(0.1f)] public float incomeMultiplier = 1.0f;
        [Min(0f)]   public float specialtyBonusPercent = 10f;
        [Min(0f)]   public double passiveIncomePerSec = 0.5;

        [Header("Map Position (Normalized 0-1)")]
        public Vector2 mapPosition = new Vector2(0.5f, 0.5f);

        [Header("Visuals")]
        public Color stateColor = new Color(0.2f, 0.7f, 0.4f, 1f);
        public string emoji = "🏭";
    }
}
