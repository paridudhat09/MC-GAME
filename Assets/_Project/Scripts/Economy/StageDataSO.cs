using UnityEngine;

namespace ScrapRecyclingFactoryTycoon.Economy
{
    /// <summary>
    /// ScriptableObject defining factory stages (1 to 10): unlock cost, multipliers,
    /// camera bounds, and bot caps.
    /// </summary>
    [CreateAssetMenu(fileName = "StageData", menuName = "ScrapRecyclingFactoryTycoon/Stage Data")]
    public class StageDataSO : ScriptableObject
    {
        [Header("Stage Identity")]
        [Range(1, 10)] public int stageNumber = 1;
        public string stageName = "Small Scrap Yard";

        [Header("Progression & Multipliers")]
        [Min(0)] public double unlockCost = 0.0;
        [Min(0)] public double recommendedIncomePerSec = 5.0;
        [Min(1f)] public float stageMultiplier = 1.0f;
        [Min(1f)] public float rebirthStageBonus = 1.0f;
        [Min(1)] public int maxActiveBots = 2;

        [Header("Isometric Camera Bounds")]
        public Vector2 panMin = new Vector2(-8f, -8f);
        public Vector2 panMax = new Vector2(8f, 8f);
        public float minOrthoZoom = 5f;
        public float maxOrthoZoom = 14f;
    }
}
