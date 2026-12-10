using UnityEngine;

namespace PaintRush
{
    internal enum PaintImpactReaction { Surface, Correct, Wrong }

    internal sealed class PaintShotAudio : MonoBehaviour
    {
        private const int SampleRate = 24000;
        private readonly AudioSource[] impactVoices = new AudioSource[4];
        private readonly AudioClip[] fire = new AudioClip[3];
        private AudioSource local;
        private AudioClip splash, accepted, rejected, empty;
        private int nextVoice;

        internal void Initialize(AudioSource source)
        {
            local = source != null ? source : gameObject.AddComponent<AudioSource>();
            local.playOnAwake = false;
            for (int i = 0; i < impactVoices.Length; i++)
            {
                var voice = new GameObject("Paint impact voice");
                voice.transform.SetParent(transform, false);
                impactVoices[i] = voice.AddComponent<AudioSource>();
                impactVoices[i].playOnAwake = false;
                impactVoices[i].spatialBlend = .65f;
                impactVoices[i].minDistance = 2.5f;
                impactVoices[i].maxDistance = 23f;
            }
            fire[0] = MakeCue("Red paint launch", .115f, 340f, .3f);
            fire[1] = MakeCue("Blue paint launch", .115f, 465f, .28f);
            fire[2] = MakeCue("Yellow paint launch", .115f, 565f, .26f);
            splash = MakeCue("Paint splash", .145f, 155f, .82f);
            accepted = MakeCue("Socket accepted", .22f, 740f, .04f, true);
            rejected = MakeCue("Colour rejected", .13f, 220f, .07f);
            empty = MakeCue("Empty paint chamber", .056f, 115f, .65f);
        }

        internal void Launch(PaintColor color, AudioClip authored) =>
            PlayLocal(authored != null ? authored : fire[(int)color - 1], .58f);

        internal void Empty(AudioClip authored) => PlayLocal(authored != null ? authored : empty, .49f);

        private void PlayLocal(AudioClip clip, float gain)
        {
            float volume = MenuAudio.Sfx * gain;
            if (clip != null && volume > 0f) local.PlayOneShot(clip, volume);
        }

        internal void Land(Vector3 point, PaintImpactReaction reaction, AudioClip authoredSplash, AudioClip authoredReaction)
        {
            float volume = MenuAudio.Sfx;
            if (volume <= 0f) return;
            AudioSource voice = impactVoices[nextVoice];
            nextVoice = (nextVoice + 1) % impactVoices.Length;
            voice.Stop();
            voice.transform.position = point;
            voice.PlayOneShot(authoredSplash != null ? authoredSplash : splash, volume * .52f);
            if (reaction == PaintImpactReaction.Correct)
                voice.PlayOneShot(authoredReaction != null ? authoredReaction : accepted, volume * .56f);
            else if (reaction == PaintImpactReaction.Wrong)
                voice.PlayOneShot(authoredReaction != null ? authoredReaction : rejected, volume * .42f);
        }

        private static AudioClip MakeCue(string label, float duration, float frequency, float noiseMix, bool rise = false)
        {
            var samples = new float[Mathf.RoundToInt(SampleRate * duration)];
            uint noise = 2166136261;
            float phase = 0f;
            float filtered = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / samples.Length;
                noise = unchecked(noise * 1664525u + 1013904223u);
                filtered = Mathf.Lerp(filtered, (noise >> 8) / 8388608f - 1f, .29f);
                float pitch = rise ? (t < .45f ? 1f : 1.5f) : Mathf.Lerp(1.35f, .62f, t);
                phase += 2f * Mathf.PI * frequency * pitch / SampleRate;
                float tone = Mathf.Sin(phase) * .68f + Mathf.Sin(phase * 2f) * .22f;
                float envelope = Mathf.Min(t * 30f, 1f) * Mathf.Pow(1f - t, 2.4f);
                samples[i] = Mathf.Lerp(tone, filtered, noiseMix) * envelope * .72f;
            }
            AudioClip clip = AudioClip.Create(label, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            foreach (AudioClip clip in fire) if (clip != null) Destroy(clip);
            if (splash != null) Destroy(splash);
            if (accepted != null) Destroy(accepted);
            if (rejected != null) Destroy(rejected);
            if (empty != null) Destroy(empty);
        }
    }
}
