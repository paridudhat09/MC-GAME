using UnityEngine;
using ScrapRecyclingFactoryTycoon.Economy;
using ScrapRecyclingFactoryTycoon.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ScrapRecyclingFactoryTycoon.Core
{
    /// <summary>
    /// Guarantees GameManager, EconomyManager, OfflineEarningsManager, UIManager, AudioManager,
    /// and SaveSystem persistence initialize even if Play Mode starts directly in Game.unity
    /// or MainMenu.unity instead of Boot.unity, and flushes Auto-Save cleanly on Editor Play Stop.
    /// </summary>
    public static class RuntimeAutoBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureCoreServicesWhenLaunchedDirectly()
        {
            if (GameManager.Instance == null)
            {
                if (Object.FindAnyObjectByType<AppBootstrapSettings>() == null)
                    new GameObject("AppBootstrap").AddComponent<AppBootstrapSettings>();

                new GameObject("GameManager").AddComponent<GameManager>();
                if (AudioManager.Instance == null)
                    new GameObject("AudioManager").AddComponent<AudioManager>();
                if (UIManager.Instance == null)
                    new GameObject("UIManager").AddComponent<UIManager>();
                if (SceneFader.Instance == null)
                    new GameObject("SceneFader").AddComponent<SceneFader>();
            }

            var catalog = Resources.Load<EconomyCatalogSO>("EconomyCatalog");

            if (EconomyManager.Instance == null)
            {
                var eco = new GameObject("EconomyManager").AddComponent<EconomyManager>();
                if (catalog != null)
                    eco.ConfigureCatalog(catalog.config, catalog.machines, catalog.workers, catalog.stages);
            }
            else
            {
                EconomyManager.Instance.SyncFromSaveData();
            }

            if (OfflineEarningsManager.Instance == null)
            {
                var off = new GameObject("OfflineEarningsManager").AddComponent<OfflineEarningsManager>();
                if (catalog != null && catalog.config != null)
                    off.SetConfig(catalog.config);
            }
        }

#if UNITY_EDITOR
        [InitializeOnLoadMethod]
        private static void RegisterEditorPlayStopAutoSave()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode && GameManager.Instance != null)
            {
                GameManager.Instance.SaveNow();
            }
        }
#endif
    }
}
