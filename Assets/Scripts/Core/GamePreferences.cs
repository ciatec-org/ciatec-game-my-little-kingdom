using System;
using UnityEngine;

namespace MeuPequenoReino
{
    /// <summary>
    /// Persistent player-facing presentation and audio preferences stored in PlayerPrefs.
    /// Strictly separated from scientific telemetry, session progression, scoring, and experimental difficulty.
    /// </summary>
    public static class GamePreferences
    {
        public const int VolumeStepCount = 5;
        public const float DefaultMusicVolume = 0.8f;
        public const float DefaultSfxVolume = 0.8f;

        private const string DefaultPrefix = "MPR_Pref_";
        private static string keyPrefix = DefaultPrefix;
        private static bool loaded;

        private static float musicVolume = DefaultMusicVolume;
        private static bool musicMuted;
        private static float sfxVolume = DefaultSfxVolume;
        private static bool sfxMuted;
        private static bool fullscreen = true;
        private static bool reducedMotion;

        public static event Action Changed;

        public static float MusicVolume { get { EnsureLoaded(); return musicVolume; } }
        public static bool MusicMuted { get { EnsureLoaded(); return musicMuted; } }
        public static float EffectiveMusicVolume => MusicMuted ? 0f : MusicVolume;

        public static float SfxVolume { get { EnsureLoaded(); return sfxVolume; } }
        public static bool SfxMuted { get { EnsureLoaded(); return sfxMuted; } }
        public static float EffectiveSfxVolume => SfxMuted ? 0f : SfxVolume;

        public static bool Fullscreen { get { EnsureLoaded(); return fullscreen; } }
        public static bool ReducedMotion { get { EnsureLoaded(); return reducedMotion; } }

        public static int MusicSteps => Mathf.Clamp(Mathf.RoundToInt(MusicVolume * VolumeStepCount), 0, VolumeStepCount);
        public static int SfxSteps => Mathf.Clamp(Mathf.RoundToInt(SfxVolume * VolumeStepCount), 0, VolumeStepCount);

        public static void EnsureLoaded()
        {
            if (loaded)
                return;
            Load();
        }

        public static void Load()
        {
            musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(keyPrefix + "MusicVol", DefaultMusicVolume));
            musicMuted = PlayerPrefs.GetInt(keyPrefix + "MusicMute", 0) != 0;
            sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(keyPrefix + "SfxVol", DefaultSfxVolume));
            sfxMuted = PlayerPrefs.GetInt(keyPrefix + "SfxMute", 0) != 0;
            fullscreen = PlayerPrefs.HasKey(keyPrefix + "Fullscreen")
                ? PlayerPrefs.GetInt(keyPrefix + "Fullscreen", 1) != 0
                : Screen.fullScreen;
            reducedMotion = PlayerPrefs.GetInt(keyPrefix + "ReducedMotion", 0) != 0;
            loaded = true;
        }

        public static void ApplyDisplayPreference()
        {
            EnsureLoaded();
#if !UNITY_EDITOR
            Screen.fullScreenMode = fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            Screen.fullScreen = fullscreen;
#endif
        }

        public static void SetMusicVolume(float volume)
        {
            EnsureLoaded();
            float clamped = Mathf.Clamp01(volume);
            if (Mathf.Approximately(musicVolume, clamped) && (clamped <= 0.001f || !musicMuted))
                return;
            musicVolume = clamped;
            if (musicVolume > 0.001f)
                musicMuted = false;
            Save();
            Changed?.Invoke();
        }

        public static void StepMusicVolume(int deltaSteps)
        {
            EnsureLoaded();
            int next = Mathf.Clamp(MusicSteps + deltaSteps, 0, VolumeStepCount);
            if (next == 0)
            {
                musicVolume = 0f;
                musicMuted = true;
            }
            else
            {
                musicVolume = next / (float)VolumeStepCount;
                musicMuted = false;
            }
            Save();
            Changed?.Invoke();
        }

        public static void SetMusicMuted(bool muted)
        {
            EnsureLoaded();
            if (musicMuted == muted)
                return;
            musicMuted = muted;
            if (!musicMuted && musicVolume <= 0.001f)
                musicVolume = 1f / VolumeStepCount;
            Save();
            Changed?.Invoke();
        }

        public static void ToggleMusicMuted() => SetMusicMuted(!MusicMuted);

        public static void SetSfxVolume(float volume)
        {
            EnsureLoaded();
            float clamped = Mathf.Clamp01(volume);
            if (Mathf.Approximately(sfxVolume, clamped) && (clamped <= 0.001f || !sfxMuted))
                return;
            sfxVolume = clamped;
            if (sfxVolume > 0.001f)
                sfxMuted = false;
            Save();
            Changed?.Invoke();
        }

        public static void StepSfxVolume(int deltaSteps)
        {
            EnsureLoaded();
            int next = Mathf.Clamp(SfxSteps + deltaSteps, 0, VolumeStepCount);
            if (next == 0)
            {
                sfxVolume = 0f;
                sfxMuted = true;
            }
            else
            {
                sfxVolume = next / (float)VolumeStepCount;
                sfxMuted = false;
            }
            Save();
            Changed?.Invoke();
        }

        public static void SetSfxMuted(bool muted)
        {
            EnsureLoaded();
            if (sfxMuted == muted)
                return;
            sfxMuted = muted;
            if (!sfxMuted && sfxVolume <= 0.001f)
                sfxVolume = 1f / VolumeStepCount;
            Save();
            Changed?.Invoke();
        }

        public static void ToggleSfxMuted() => SetSfxMuted(!SfxMuted);

        public static void SetFullscreen(bool enabled, bool applyToScreen = true)
        {
            EnsureLoaded();
            if (fullscreen == enabled && !applyToScreen)
                return;
            fullscreen = enabled;
            if (applyToScreen)
                ApplyDisplayPreference();
            Save();
            Changed?.Invoke();
        }

        public static void ToggleFullscreen() => SetFullscreen(!Fullscreen, applyToScreen: true);

        public static void SetReducedMotion(bool enabled)
        {
            EnsureLoaded();
            if (reducedMotion == enabled)
                return;
            reducedMotion = enabled;
            Save();
            Changed?.Invoke();
        }

        public static void ToggleReducedMotion() => SetReducedMotion(!ReducedMotion);

        public static void Save()
        {
            PlayerPrefs.SetFloat(keyPrefix + "MusicVol", musicVolume);
            PlayerPrefs.SetInt(keyPrefix + "MusicMute", musicMuted ? 1 : 0);
            PlayerPrefs.SetFloat(keyPrefix + "SfxVol", sfxVolume);
            PlayerPrefs.SetInt(keyPrefix + "SfxMute", sfxMuted ? 1 : 0);
            PlayerPrefs.SetInt(keyPrefix + "Fullscreen", fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(keyPrefix + "ReducedMotion", reducedMotion ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void UseTestScope(string prefix)
        {
            keyPrefix = string.IsNullOrEmpty(prefix) ? DefaultPrefix : prefix;
            loaded = false;
            Load();
            Changed?.Invoke();
        }

        public static void ClearActiveScope()
        {
            PlayerPrefs.DeleteKey(keyPrefix + "MusicVol");
            PlayerPrefs.DeleteKey(keyPrefix + "MusicMute");
            PlayerPrefs.DeleteKey(keyPrefix + "SfxVol");
            PlayerPrefs.DeleteKey(keyPrefix + "SfxMute");
            PlayerPrefs.DeleteKey(keyPrefix + "Fullscreen");
            PlayerPrefs.DeleteKey(keyPrefix + "ReducedMotion");
            PlayerPrefs.Save();
            loaded = false;
            Load();
            Changed?.Invoke();
        }
    }
}
