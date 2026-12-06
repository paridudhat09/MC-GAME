using System.Collections.Generic;
using UnityEngine;

namespace ScrapRecyclingFactoryTycoon.Core
{
    /// <summary>
    /// Resource-loaded bundle holding the project's default background music track and
    /// named SFX library so AudioManager hydrates cleanly from any scene launch.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioLibrary", menuName = "ScrapTycoon/Audio Library")]
    public class AudioLibrarySO : ScriptableObject
    {
        public AudioClip defaultMusic;
        public AudioClip victoryMusic;
        public AudioClip defaultClick;
        public List<AudioManager.NamedClip> sfxCues = new List<AudioManager.NamedClip>();
    }
}
