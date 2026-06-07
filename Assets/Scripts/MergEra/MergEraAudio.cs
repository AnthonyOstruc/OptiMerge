using UnityEngine;

namespace MergEra
{
    /// Singleton audio manager. Generates simple procedural SFX at startup (sine-based
    /// envelopes) so the game has audible feedback without bundled audio assets.
    /// Mute state is persisted via PlayerPrefs.
    public class MergEraAudio : MonoBehaviour
    {
        public static MergEraAudio Instance { get; private set; }

        const string MutePrefsKey = "MergEra.Audio.Muted";
        const int SampleRate = 44100;

        AudioSource source;
        AudioClip merge;
        AudioClip mergeBig;
        AudioClip levelUp;
        AudioClip click;
        AudioClip coin;
        AudioClip gameOver;
        AudioClip chaos;
        AudioClip combo;

        public bool Muted { get; private set; }
        public System.Action<bool> OnMuteChanged;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;

            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;

            Muted = PlayerPrefs.GetInt(MutePrefsKey, 0) == 1;

            BuildClips();
        }

        void BuildClips()
        {
            merge    = MakeSweep(440f, 880f, 0.10f, 0.55f);
            mergeBig = MakeSweep(330f, 1320f, 0.18f, 0.75f);
            levelUp  = MakeChord(new[] { 523f, 659f, 784f }, 0.50f, 0.55f); // C5, E5, G5
            click    = MakeTone(820f, 0.04f, 0.40f);
            coin     = MakeSweep(900f, 1500f, 0.10f, 0.55f);
            gameOver = MakeSweep(220f, 90f, 0.55f, 0.65f);
            chaos    = MakeNoise(0.30f, 0.55f);
            combo    = MakeSweep(660f, 990f, 0.12f, 0.55f);
        }

        public void SetMuted(bool muted)
        {
            Muted = muted;
            PlayerPrefs.SetInt(MutePrefsKey, muted ? 1 : 0);
            PlayerPrefs.Save();
            OnMuteChanged?.Invoke(muted);
        }

        public void ToggleMute() => SetMuted(!Muted);

        public void PlayMerge() => Play(merge);
        public void PlayBigMerge() => Play(mergeBig);
        public void PlayLevelUp() => Play(levelUp);
        public void PlayClick() => Play(click);
        public void PlayCoin() => Play(coin);
        public void PlayGameOver() => Play(gameOver);
        public void PlayChaos() => Play(chaos);
        public void PlayCombo() => Play(combo);

        void Play(AudioClip clip)
        {
            if (Muted || clip == null || source == null) return;
            source.PlayOneShot(clip);
        }

        // ===== Procedural clip generators =====

        static AudioClip MakeTone(float frequency, float duration, float volume)
        {
            int samples = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float env = Envelope(t, duration);
                data[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * env * volume;
            }
            return Bake(data, "Tone");
        }

        static AudioClip MakeSweep(float startFreq, float endFreq, float duration, float volume)
        {
            int samples = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float k = t / duration;
                float freq = Mathf.Lerp(startFreq, endFreq, k);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = Envelope(t, duration);
                data[i] = Mathf.Sin(phase) * env * volume;
            }
            return Bake(data, "Sweep");
        }

        static AudioClip MakeChord(float[] freqs, float duration, float volume)
        {
            int samples = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[samples];
            float perVoice = volume / Mathf.Max(1, freqs.Length);
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float env = Envelope(t, duration);
                float s = 0f;
                for (int v = 0; v < freqs.Length; v++)
                {
                    // Stagger voices slightly so the chord arpeggiates.
                    float onset = v * 0.06f;
                    if (t < onset) continue;
                    s += Mathf.Sin(2f * Mathf.PI * freqs[v] * (t - onset)) * perVoice;
                }
                data[i] = s * env;
            }
            return Bake(data, "Chord");
        }

        static AudioClip MakeNoise(float duration, float volume)
        {
            int samples = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[samples];
            var rnd = new System.Random();
            float prev = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float env = Envelope(t, duration);
                float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
                // Low-pass via simple one-pole filter so it sounds like a whoosh, not buzz.
                prev = Mathf.Lerp(prev, white, 0.15f);
                data[i] = prev * env * volume;
            }
            return Bake(data, "Noise");
        }

        static float Envelope(float t, float duration)
        {
            // Quick attack, gentle decay.
            float attack = Mathf.Min(t / 0.01f, 1f);
            float release = Mathf.Min((duration - t) / Mathf.Max(0.001f, duration * 0.5f), 1f);
            return Mathf.Clamp01(attack) * Mathf.Clamp01(release);
        }

        static AudioClip Bake(float[] data, string name)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
