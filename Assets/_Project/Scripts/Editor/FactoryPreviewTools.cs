using UnityEditor;
using UnityEngine;
using ScrapRecyclingFactoryTycoon.Core;
using ScrapRecyclingFactoryTycoon.Economy;
using ScrapRecyclingFactoryTycoon.Factory;
using ScrapRecyclingFactoryTycoon.UI;
using ScrapRecyclingFactoryTycoon.Workers;

namespace ScrapRecyclingFactoryTycoon.Editor
{
    /// <summary>
    /// Editor menu utilities for toggling between the Full-Complete Stage 10 Showcase save
    /// and a clean Stage 1 Step 0 player start before final builds.
    /// </summary>
    public static class FactoryPreviewTools
    {
        [MenuItem("Tools/Scrap Tycoon/Enable Full Complete Preview (All Stages 1-10)")]
        public static void EnableFullCompletePreview()
        {
            SaveData preview = SaveSystem.CreateFullCompletePreviewSave();
            SaveSystem.Save(preview);

            if (Application.isPlaying && GameManager.Instance != null)
            {
                GameManager.Instance.ApplyCustomSaveData(preview);
                EconomyManager.Instance?.SyncFromSaveData();
                Object.FindAnyObjectByType<StageManager>()?.RefreshStageVisuals(false);
                Object.FindAnyObjectByType<FactoryStarterController>()?.ApplyProgressionState(false);
                Object.FindAnyObjectByType<BotFleetController>()?.RefreshFleet(null);
                Object.FindAnyObjectByType<IncomingTruckController>()?.ResetFullLoad(false);
                Object.FindAnyObjectByType<ExportDeliveryTruck>()?.ResetEmptyDocked(false);
                Object.FindAnyObjectByType<HUDController>()?.RefreshAll();
            }

            Debug.Log("[ScrapTycoon] Full Complete Preview Save (Stage 10, all 6 machines, all 5 bots, all 4 city districts) activated!");
        }

        [MenuItem("Tools/Scrap Tycoon/Reset Save To Fresh Stage 1")]
        public static void ResetToFreshStage1()
        {
            SaveSystem.DeleteAllSaves();

            if (Application.isPlaying)
            {
                Object.FindAnyObjectByType<FactoryStarterController>()?.ResetProgressAndRestart();
                Object.FindAnyObjectByType<BotFleetController>()?.RefreshFleet(null);
                Object.FindAnyObjectByType<ExportDeliveryTruck>()?.ResetEmptyDocked(false);
                Object.FindAnyObjectByType<HUDController>()?.RefreshAll();
            }

            Debug.Log("[ScrapTycoon] Progress cleanly reset to fresh Stage 1 Step 0 start.");
        }
    }
}
