using UnityEngine;

namespace HamsterHoard
{
    internal sealed class HoardAudio
    {
        const string MusicKey = "HamsterHoard.MusicVolume";
        const string EffectsKey = "HamsterHoard.EffectsVolume";
        const string VibrationKey = "HamsterHoard.Vibration";
        readonly AudioSource music, effects, ui, cues;
        readonly AudioClip swap, wood, pop, chime, hurt, won, lost;
        float nextHit;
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
            cues = owner.AddComponent<AudioSource>();
            cues.playOnAwake = false;
            swap = Pluck("Slide", .09f, 410, 620);
            wood = Pluck("Snap", .08f, 340, 185);
            pop = Pluck("Crumb", .11f, 690, 255);
            chime = Pluck("Chest", .18f, 880, 880, 1, 1.5f, 2);
            hurt = Pluck("Castle", .22f, 294, 120, 1, .75f);
            won = Pluck("Day clear", .24f, 523.25f, 523.25f, 1, 1.25f, 1.5f, 2);
            lost = Pluck("Retreat", .35f, 392, 365, 1, .84f, .75f, .5f);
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
            cues.volume = EffectsVolume * .48f;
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

        // A short attack and a squared release avoid clicks on the percussive notes.
        static AudioClip Pluck(string name, float seconds, float start, float end, params float[] notes)
        {
            const int rate = 24000;
            int length = Mathf.RoundToInt(rate * seconds), spacing = length / 2;
            var samples = new float[length + Mathf.Max(0,notes.Length - 1)*spacing];
            for (int n = 0; n < Mathf.Max(1, notes.Length); n++)
            {
                float phase = 0, pitch = notes.Length == 0 ? 1 : notes[n];
                for (int i = 0; i < length; i++)
                {
                    float t = (float)i / length;
                    phase += Mathf.PI * 2 * Mathf.Lerp(start,end,t) * pitch / rate;
                    float envelope = Mathf.Min(1, i / 84f) * (1 - t) * (1 - t);
                    samples[n*spacing+i] += envelope * (.42f*Mathf.Sin(phase) + .09f*Mathf.Sin(phase*2.01f));
                }
            }
            AudioClip sound = AudioClip.Create(name,samples.Length,1,rate,false);
            sound.SetData(samples,0);
            return sound;
        }

        internal void Slide() => cues.PlayOneShot(swap,.38f);
        internal void Snap() => cues.PlayOneShot(wood,.48f);
        internal void Reward() => cues.PlayOneShot(chime,.74f);
        internal void Victory() => cues.PlayOneShot(won);
        internal void Damage(bool defeat) => cues.PlayOneShot(defeat ? lost : hurt);
        internal void Hit()
        {
            if (Time.unscaledTime < nextHit) return;
            nextHit = Time.unscaledTime + .065f;
            cues.PlayOneShot(pop,.43f);
        }

        internal void StopEffects()
        {
            cues.Stop();
            effects.Stop();
        }

        internal void Dispose()
        {
            foreach (var clip in new[] {swap,wood,pop,chime,hurt,won,lost}) Object.Destroy(clip);
        }
    }
}
