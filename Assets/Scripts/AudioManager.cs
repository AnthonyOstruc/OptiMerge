using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    private AudioSource source;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
    }

    public void PlayMerge(int newLevel)
    {
        float baseFreq = 330f * Mathf.Pow(1.12f, Mathf.Max(0, newLevel - 1));
        AudioClip clip = SynthPop(baseFreq, 0.22f, pitchSweep: true);
        source.PlayOneShot(clip, 0.75f);
    }

    public void PlaySpawn()
    {
        AudioClip clip = SynthPop(220f, 0.08f, pitchSweep: false);
        source.PlayOneShot(clip, 0.35f);
    }

    AudioClip SynthPop(float startFreq, float duration, bool pitchSweep)
    {
        const int sampleRate = 44100;
        int sampleCount = Mathf.Max(1, (int)(sampleRate * duration));
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleRate;
            float envelope = Mathf.Exp(-t * 12f);
            float freq = pitchSweep ? startFreq * (1f + t * 4f) : startFreq;
            float wave = Mathf.Sin(2f * Mathf.PI * freq * t);
            wave += 0.3f * Mathf.Sin(4f * Mathf.PI * freq * t);
            samples[i] = wave * envelope * 0.4f;
        }

        AudioClip clip = AudioClip.Create("synth_pop", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
