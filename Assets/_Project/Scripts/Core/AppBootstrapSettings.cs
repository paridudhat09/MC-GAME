using UnityEngine;

namespace ScrapRecyclingFactoryTycoon.Core
{
    /// <summary>
    /// Applies M0 mobile device configuration on startup: 60 FPS cap,
    /// portrait orientation lock, and screen sleep timeout behavior.
    /// </summary>
    public class AppBootstrapSettings : MonoBehaviour
    {
        [Header("Frame Rate & Orientation")]
        [SerializeField] private int _targetFrameRate = 60;
        [SerializeField] private bool _preventScreenSleep = true;

        private void Awake()
        {
            Application.targetFrameRate = _targetFrameRate;
            QualitySettings.vSyncCount = 0;

            Screen.orientation = ScreenOrientation.Portrait;
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;

            if (_preventScreenSleep)
            {
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }
        }
    }
}
