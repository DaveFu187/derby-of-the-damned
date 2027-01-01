using UnityEngine;

namespace DerbyOfTheDamned
{
    /// <summary>
    /// Tiny procedural sound cues (no audio assets needed). Clips are generated once and
    /// played through a 2D AudioSource so the orthographic camera distance does not mute them.
    /// </summary>
    public static class DerbySfx
    {
        private const int SampleRate = 44100;
        private static AudioClip _whip;
        private static AudioClip _sprint;
        private static AudioClip _pump;
        private static AudioSource _source;

        private static AudioClip _whistle;
        private static AudioClip _thud;

        public static AudioClip WhipClip { get { if (_whip == null) _whip = BuildSweep("DerbyWhip", 0.35f, 380f, 1500f, 0.5f); return _whip; } }
        public static AudioClip SprintClip { get { if (_sprint == null) _sprint = BuildSweep("DerbySprint", 0.32f, 220f, 880f, 0.45f); return _sprint; } }
        public static AudioClip PumpClip { get { if (_pump == null) _pump = BuildSweep("DerbyPump", 0.055f, 900f, 620f, 0.35f); return _pump; } }
        public static AudioClip WhistleClip { get { if (_whistle == null) _whistle = BuildWhistle("DerbyWhistle", 0.42f); return _whistle; } }
        public static AudioClip ThudClip { get { if (_thud == null) _thud = BuildSweep("DerbyThud", 0.24f, 150f, 45f, 0.9f); return _thud; } }

        public static void PlayWhip(Vector3 position) { Play(WhipClip, 0.9f); }
        public static void PlaySprint(Vector3 position) { Play(SprintClip, 0.85f); }
        public static void PlayPump(Vector3 position) { Play(PumpClip, 0.5f); }
        public static void PlayWhistle(Vector3 position) { Play(WhistleClip, 0.95f); }
        public static void PlayThud(Vector3 position) { Play(ThudClip, 0.95f); }

        private static void Play(AudioClip clip, float volume)
        {
            if (clip == null) return;
            if (_source == null)
            {
                GameObject go = new GameObject("DerbySfx");
                go.hideFlags = HideFlags.HideAndDontSave;
                _source = go.AddComponent<AudioSource>();
                _source.playOnAwake = false;
                _source.spatialBlend = 0f;
                _source.loop = false;
                _source.volume = 1f;
            }
            if (!_source.gameObject.activeInHierarchy) return;
            _source.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        private static AudioClip BuildWhistle(string name, float seconds)
        {
            int samples = Mathf.Max(64, Mathf.RoundToInt(seconds * SampleRate));
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float frequency = 2350f + 160f * Mathf.Sin(t * 36f * Mathf.PI * 2f);
                phase += 2f * Mathf.PI * frequency / SampleRate;
                float envelope = Mathf.Clamp01(t * 30f) * Mathf.Clamp01((1f - t) * 12f);
                float wave = Mathf.Sin(phase) + 0.2f * Mathf.Sin(phase * 2f);
                data[i] = Mathf.Clamp(wave * envelope * 0.30f, -0.95f, 0.95f);
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildSweep(string name, float seconds, float startHz, float endHz, float volume)
        {
            int samples = Mathf.Max(64, Mathf.RoundToInt(seconds * SampleRate));
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float frequency = Mathf.Lerp(startHz, endHz, t);
                phase += 2f * Mathf.PI * frequency / SampleRate;
                float envelope = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)) * (1f - 0.55f * t);
                float wave = Mathf.Sin(phase) + 0.35f * Mathf.Sin(phase * 2f) + 0.15f * Mathf.Sin(phase * 3f);
                data[i] = Mathf.Clamp(wave * envelope * volume * 0.42f, -0.95f, 0.95f);
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
