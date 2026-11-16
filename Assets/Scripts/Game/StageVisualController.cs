using UnityEngine;
using ScrapTycoon.Core;

namespace ScrapTycoon.Game
{
    /// <summary>
    /// Reveals modular 3D factory expansions (upper tiers, silos, cranes, containers)
    /// as the player progresses from Stage 1 up to Stage 7.
    /// </summary>
    public class StageVisualController : MonoBehaviour
    {
        public GameObject[] StageGroups;

        private void Start()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged += RefreshStageVisuals;
            RefreshStageVisuals();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged -= RefreshStageVisuals;
        }

        public void RefreshStageVisuals()
        {
            if (StageGroups == null) return;
            int stage = GameManager.Instance != null ? GameManager.Instance.CurrentStage : 1;
            for (int i = 0; i < StageGroups.Length; i++)
            {
                if (StageGroups[i] != null)
                    StageGroups[i].SetActive((i + 2) <= stage);
            }
        }
    }
}
