using UnityEngine;

namespace HamsterHoard
{
    internal sealed class HoardAudio
    {
        const string MusicKey = "HamsterHoard.MusicVolume";
        const string EffectsKey = "HamsterHoard.EffectsVolume";
        const string VibrationKey = "HamsterHoard.Vibration";
        readonly AudioSource music, effects, ui;
        readonly AudioClip tap;
        internal float MusicVolume { get; private set; }
        internal float EffectsVolume { get; private set; }
        internal bool Vibration { get; private set; }
        internal static bool HasVibration => Application.isMobilePlatform && SystemInfo.supportsVibration;

        internal HoardAudio(GameObject owner, HoardVisuals art)
        {
            effects = owner.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            music = owner.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.clip = art.MusicLoop;
            ui = owner.AddComponent<AudioSource>();
            ui.playOnAwake = false;
            ui.pitch = 1.25f;
            if (art.MergeSounds?.Length > 0) tap = art.MergeSounds[0];
            SetMusic(PlayerPrefs.GetFloat(MusicKey, .65f));
            SetEffects(PlayerPrefs.GetFloat(EffectsKey, .8f));
            Vibration = PlayerPrefs.GetInt(VibrationKey, 1) != 0;
        }

        internal void StartMusic()
        {
            if (music.clip && !music.isPlaying) music.Play();
        }

        internal void SetMusic(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
            music.volume = MusicVolume * .54f;
            PlayerPrefs.SetFloat(MusicKey, MusicVolume);
        }

        internal void SetEffects(float value)
        {
            EffectsVolume = Mathf.Clamp01(value);
            effects.volume = EffectsVolume * .7f;
            ui.volume = EffectsVolume * .25f;
            PlayerPrefs.SetFloat(EffectsKey, EffectsVolume);
        }

        internal void SetVibration(bool enabled)
        {
            Vibration = enabled;
            PlayerPrefs.SetInt(VibrationKey, enabled ? 1 : 0);
        }

        internal void Pulse()
        {
#if UNITY_ANDROID || UNITY_IOS
            if (Vibration && HasVibration) Handheld.Vibrate();
#endif
        }

        internal void PlayTap()
        {
            if (tap && EffectsVolume > 0) ui.PlayOneShot(tap);
            StartMusic();
        }

        internal void PlayMerge(AudioClip clip, float pitch)
        {
            effects.clip = clip;
            effects.pitch = pitch;
            effects.Play();
        }

        internal void StopEffects() => effects.Stop();
    }
}
