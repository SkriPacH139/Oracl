using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }
    private AudioSource _sfxSource;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        _sfxSource = gameObject.AddComponent<AudioSource>();
        _sfxSource.volume = 0.5f;
    }

    public void PlayClickSound()
    {
        int sampleRate = 44100;
        float duration = 0.04f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float envelope = 1f - ((float)i / sampleCount);
            samples[i] = Mathf.Sin(2 * Mathf.PI * 600 * i / sampleRate) * envelope * 0.5f;
        }

        AudioClip clip = AudioClip.Create("Click", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        _sfxSource.PlayOneShot(clip);
    }
}