using System;
using UnityEngine;

namespace PaintRush
{
    public enum MenuCue { Focus, Click, Open, Back, Start, Pause, Resume, Victory, Defeat }

    // The listener supplies master gain. The two UI sources and gameplay call sites supply bus gain.
    public sealed class MenuAudio : MonoBehaviour
    {
        private const int SampleRate = 24000;
        private const string Prefix = "PaintRush.Audio.";
        private static MenuAudio instance;
        private readonly AudioClip[] cues = new AudioClip[9];
        private AudioSource effects;
        private AudioSource ambience;
        private bool titleActive;
        private float ambienceBlend;

        public static float Master => PlayerPrefs.GetFloat(Prefix + "Master", .85f);
        public static float Music => PlayerPrefs.GetFloat(Prefix + "Music", .65f);
        public static float Sfx => PlayerPrefs.GetFloat(Prefix + "Sfx", .8f);

        private static MenuAudio Get()
        {
            if (instance == null)
                instance = new GameObject("PaintRush Audio").AddComponent<MenuAudio>();
            return instance;
        }

        public static void EnterScene(bool title)
        {
            var audio = Get();
            audio.titleActive = title;
            AudioListener.volume = Master;
        }

        public static void SetVolume(string channel, float value)
        {
            PlayerPrefs.SetFloat(Prefix + channel, Mathf.Clamp01(value));
            AudioListener.volume = Master;
            Get().ApplyVolumes();
        }

        public static void SaveSettings() => PlayerPrefs.Save();

        public static void Play(MenuCue cue)
        {
            var audio = Get();
            audio.effects.PlayOneShot(audio.cues[(int)cue]);
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            effects = CreateSource();
            ambience = CreateSource();
            ambience.loop = true;
            ambience.clip = Synthesize("Factory ambience", 8f, (t, _) =>
                .17f * Wave(55f, t) + .08f * Wave(82.5f, t) + .035f * Wave(110f, t)
                + .035f * Wave(165f, t) * Wave(.25f, t));

            cues[(int)MenuCue.Focus] = Tone("Selection", .075f, 480f, 610f);
            cues[(int)MenuCue.Click] = Tone("Switch", .12f, 360f, 560f);
            cues[(int)MenuCue.Open] = Tone("Panel open", .23f, 240f, 670f);
            cues[(int)MenuCue.Back] = Tone("Panel close", .19f, 460f, 245f);
            cues[(int)MenuCue.Start] = Tone("Factory activation", .43f, 125f, 580f);
            cues[(int)MenuCue.Pause] = Tone("Suspend", .27f, 490f, 185f);
            cues[(int)MenuCue.Resume] = Tone("Resume", .28f, 195f, 620f);
            cues[(int)MenuCue.Victory] = Result("Factory restored", true);
            cues[(int)MenuCue.Defeat] = Result("Mission failed", false);
            ApplyVolumes();
        }

        private AudioSource CreateSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            return source;
        }

        private void Update()
        {
            bool audible = titleActive && !PaintRushNavigation.IsLoading;
            if (audible && !ambience.isPlaying)
                ambience.Play();
            ambienceBlend = Mathf.MoveTowards(ambienceBlend, audible ? 1f : 0f, Time.unscaledDeltaTime * 1.8f);
            ApplyVolumes();
            if (!audible && ambienceBlend <= 0f && ambience.isPlaying)
                ambience.Stop();
        }

        private void ApplyVolumes()
        {
            effects.volume = Sfx * .55f;
            ambience.volume = Music * ambienceBlend * .42f;
        }

        private static AudioClip Tone(string name, float duration, float from, float to)
        {
            return Synthesize(name, duration, (t, x) =>
            {
                float cycles = from * t + (to - from) * t * x * .5f;
                return (Wave(1f, cycles) * .75f + Wave(2f, cycles) * .22f) * Envelope(x);
            });
        }

        private static AudioClip Result(string name, bool success)
        {
            float[] notes = success ? new[] { 261.63f, 329.63f, 392f, 523.25f } : new[] { 220f, 174.61f, 110f };
            return Synthesize(name, 1.2f, (t, x) =>
            {
                float sample = 0f;
                for (int i = 0; i < notes.Length; i++)
                {
                    float age = t - i * .13f;
                    if (age < 0f) break;
                    sample += Wave(notes[i], age) * Mathf.Min(age * 85f, 1f) * Mathf.Exp(-age * 4.5f);
                }
                return sample * Mathf.Min(1f, (1f - x) * 8f) * .55f;
            });
        }

        private static float Envelope(float x) => Mathf.Min(x * 25f, 1f) * (1f - x) * (1f - x);
        private static float Wave(float frequency, float time) => Mathf.Sin(2f * Mathf.PI * frequency * time);

        private static AudioClip Synthesize(string name, float seconds, Func<float, float, float> sample)
        {
            var data = new float[Mathf.RoundToInt(seconds * SampleRate)];
            for (int i = 0; i < data.Length; i++)
                data[i] = sample((float)i / SampleRate, (float)i / data.Length);
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
