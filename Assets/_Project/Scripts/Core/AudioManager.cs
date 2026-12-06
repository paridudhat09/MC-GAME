using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrapRecyclingFactoryTycoon.Core
{
    /// <summary>
    /// Persistent audio and haptic feedback service synced with GameSettingsData.
    /// Supports named SFX cues and safe playback even before clips are populated.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Serializable]
        public class NamedClip
        {
            public string cueName;
            public AudioClip clip;
        }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource _musicSource;
        [SerializeField] private AudioSource _sfxSource;

        [Header("Cue Library")]
        [SerializeField] private AudioClip _defaultMusicClip;
        [SerializeField] private AudioClip _victoryMusicClip;
        [SerializeField] private AudioClip _defaultClickClip;
        [SerializeField] private List<NamedClip> _sfxCues = new List<NamedClip>();

        private readonly Dictionary<string, AudioClip> _cueLookup = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> _cueLastPlayedTime = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        public bool HasMusicClip => _defaultMusicClip != null;
        public AudioClip VictoryMusicClip => _victoryMusicClip;
        public int CueCount => _cueLookup.Count;
        public bool IsMusicPlaying => _musicSource != null && _musicSource.isPlaying;
        public bool IsPlayingVictoryMusic => _musicSource != null && _victoryMusicClip != null && _musicSource.clip == _victoryMusicClip && _musicSource.isPlaying;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureAudioSources();
            LoadFallbackLibraryIfNeeded();
            RebuildCueMap();
        }

        private void OnEnable()
        {
            EventBus.OnSettingsChanged += ApplySettings;
        }

        private void OnDisable()
        {
            EventBus.OnSettingsChanged -= ApplySettings;
        }

        private void Start()
        {
            ApplySettings();
            if (_defaultMusicClip != null)
                PlayMusic(_defaultMusicClip);
        }

        /// <summary>
        /// Applies current music and SFX settings from GameManager.
        /// </summary>
        public void ApplySettings()
        {
            var settings = GameManager.Instance != null && GameManager.Instance.Data != null
                ? GameManager.Instance.Data.settings
                : null;

            if (settings == null) return;

            if (_musicSource != null)
            {
                _musicSource.mute = !settings.musicEnabled;
                _musicSource.volume = Mathf.Clamp01(settings.musicVolume);
            }

            if (_sfxSource != null)
            {
                _sfxSource.mute = !settings.sfxEnabled;
                _sfxSource.volume = Mathf.Clamp01(settings.sfxVolume);
            }
        }

        /// <summary>
        /// Plays the default UI click sound effect.
        /// </summary>
        public void PlayClick()
        {
            if (_defaultClickClip != null)
                PlaySfx(_defaultClickClip);
            else
                PlayCue("click");
        }

        /// <summary>
        /// Plays a registered SFX cue by name if present and SFX is enabled (with 55ms anti-spam throttle).
        /// </summary>
        public void PlayCue(string cueName)
        {
            if (string.IsNullOrEmpty(cueName)) return;
            float now = Time.unscaledTime;
            if (_cueLastPlayedTime.TryGetValue(cueName, out float last) && now - last < 0.055f)
                return;
            if (_cueLookup.TryGetValue(cueName, out AudioClip clip) && clip != null)
            {
                _cueLastPlayedTime[cueName] = now;
                PlaySfx(clip);
            }
        }

        /// <summary>
        /// Plays a one-shot AudioClip through the SFX source.
        /// </summary>
        public void PlaySfx(AudioClip clip, float volumeScale = 1f)
        {
            if (clip == null || _sfxSource == null || _sfxSource.mute) return;
            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }

        /// <summary>
        /// Starts or swaps looping background music.
        /// </summary>
        public void PlayMusic(AudioClip musicClip)
        {
            if (musicClip == null || _musicSource == null) return;
            if (_musicSource.clip == musicClip && _musicSource.isPlaying) return;
            _musicSource.clip = musicClip;
            _musicSource.loop = true;
            _musicSource.Play();
        }

        /// <summary>
        /// Switches BGM cleanly to the celebratory Green India victory track (M15).
        /// </summary>
        public void PlayVictoryMusic()
        {
            LoadFallbackLibraryIfNeeded();
            if (_victoryMusicClip != null)
                PlayMusic(_victoryMusicClip);
            PlayCue("stage_unlock");
        }

        /// <summary>
        /// Restores the primary factory groove background music loop.
        /// </summary>
        public void PlayDefaultMusic()
        {
            LoadFallbackLibraryIfNeeded();
            if (_defaultMusicClip != null)
                PlayMusic(_defaultMusicClip);
        }

        /// <summary>
        /// Triggers mobile haptic feedback when vibration is enabled in settings.
        /// </summary>
        public void TriggerHaptic()
        {
            var settings = GameManager.Instance != null && GameManager.Instance.Data != null
                ? GameManager.Instance.Data.settings
                : null;
            if (settings != null && !settings.vibrationEnabled) return;

#if UNITY_ANDROID && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        private void EnsureAudioSources()
        {
            if (_musicSource == null)
            {
                var musicGo = new GameObject("MusicSource");
                musicGo.transform.SetParent(transform, false);
                _musicSource = musicGo.AddComponent<AudioSource>();
                _musicSource.loop = true;
                _musicSource.playOnAwake = false;
            }

            if (_sfxSource == null)
            {
                var sfxGo = new GameObject("SfxSource");
                sfxGo.transform.SetParent(transform, false);
                _sfxSource = sfxGo.AddComponent<AudioSource>();
                _sfxSource.loop = false;
                _sfxSource.playOnAwake = false;
            }
        }

        private void LoadFallbackLibraryIfNeeded()
        {
            if (_defaultMusicClip != null && _victoryMusicClip != null && _sfxCues.Count > 0)
                return;

            var lib = Resources.Load<AudioLibrarySO>("AudioLibrary");
            if (lib == null) return;

            if (_defaultMusicClip == null)
                _defaultMusicClip = lib.defaultMusic;
            if (_victoryMusicClip == null)
                _victoryMusicClip = lib.victoryMusic;
            if (_defaultClickClip == null)
                _defaultClickClip = lib.defaultClick;
            if ((_sfxCues == null || _sfxCues.Count == 0) && lib.sfxCues != null && lib.sfxCues.Count > 0)
                _sfxCues = new List<NamedClip>(lib.sfxCues);
        }

        private void RebuildCueMap()
        {
            _cueLookup.Clear();
            foreach (var item in _sfxCues)
            {
                if (item != null && !string.IsNullOrEmpty(item.cueName) && item.clip != null)
                    _cueLookup[item.cueName] = item.clip;
            }
        }
    }
}
