using System.Collections.Generic;
using UnityEngine;

namespace MeuPequenoReino
{
    /// <summary>
    /// Minimal functional dual-channel audio router (Music + SFX) obeying GamePreferences.
    /// Provides real independent Unity AudioSource channels ready for future soundtrack and UI/world
    /// sound assets without introducing unrelated soundtrack or sound-design content.
    /// </summary>
    public sealed class GameAudioRouter : MonoBehaviour
    {
        public AudioSource MusicChannel { get; private set; }
        public AudioSource SfxChannel { get; private set; }

        private readonly List<AudioSource> registeredMusic = new();
        private readonly List<AudioSource> registeredSfx = new();

        public void EnsureInitialized()
        {
            if (MusicChannel == null)
            {
                var musicGo = new GameObject("AudioChannel_Music");
                musicGo.transform.SetParent(transform, false);
                MusicChannel = musicGo.AddComponent<AudioSource>();
                MusicChannel.playOnAwake = false;
                MusicChannel.loop = true;
                MusicChannel.spatialBlend = 0f;
            }

            if (SfxChannel == null)
            {
                var sfxGo = new GameObject("AudioChannel_SFX");
                sfxGo.transform.SetParent(transform, false);
                SfxChannel = sfxGo.AddComponent<AudioSource>();
                SfxChannel.playOnAwake = false;
                SfxChannel.loop = false;
                SfxChannel.spatialBlend = 0f;
            }

            ApplyPreferences();
        }

        public void RegisterChannel(AudioSource source, bool isMusic)
        {
            if (source == null)
                return;
            var list = isMusic ? registeredMusic : registeredSfx;
            if (!list.Contains(source))
                list.Add(source);
            ApplyPreferences();
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            GamePreferences.Changed += ApplyPreferences;
            EnsureInitialized();
        }

        private void OnDisable()
        {
            GamePreferences.Changed -= ApplyPreferences;
        }

        public void ApplyPreferences()
        {
            GamePreferences.EnsureLoaded();
            float musicVol = GamePreferences.EffectiveMusicVolume;
            bool musicMuted = GamePreferences.MusicMuted || musicVol <= 0.001f;
            float sfxVol = GamePreferences.EffectiveSfxVolume;
            bool sfxMuted = GamePreferences.SfxMuted || sfxVol <= 0.001f;

            ApplyToSource(MusicChannel, musicVol, musicMuted);
            ApplyToSource(SfxChannel, sfxVol, sfxMuted);

            for (int i = registeredMusic.Count - 1; i >= 0; i--)
            {
                if (registeredMusic[i] == null) { registeredMusic.RemoveAt(i); continue; }
                ApplyToSource(registeredMusic[i], musicVol, musicMuted);
            }
            for (int i = registeredSfx.Count - 1; i >= 0; i--)
            {
                if (registeredSfx[i] == null) { registeredSfx.RemoveAt(i); continue; }
                ApplyToSource(registeredSfx[i], sfxVol, sfxMuted);
            }
        }

        private static void ApplyToSource(AudioSource source, float volume, bool muted)
        {
            if (source == null)
                return;
            source.volume = volume;
            source.mute = muted;
        }
    }
}
