using UnityEngine;
using System.Collections.Generic;

// Day 20 : every sound in the game is calculated here, so there is no audio file to download.
public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;
    const int Rate = 44100;

    public static System.Action<string> played;     // other scripts can listen (used by the test recorder)
    public readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private AudioSource sfx;
    public AudioSource music;

    void Awake()
    {
        if (instance) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);

        sfx = gameObject.AddComponent<AudioSource>();
        music = gameObject.AddComponent<AudioSource>();

        clips["collect"] = Notes(0.09f, 784, 988, 1319, 1568);
        clips["power"] = Notes(0.07f, 523, 659, 784, 1047, 1319);
        clips["win"] = Notes(0.16f, 523, 659, 784, 1047, 784, 1047);
        clips["lose"] = Notes(0.22f, 392, 330, 262, 196);
        clips["tick"] = Notes(0.06f, 1200);
        clips["jump"] = Sweep(0.18f, 300, 700, 0f);
        clips["hit"] = Sweep(0.35f, 180, 50, 0.6f);
        clips["alert"] = Notes(0.08f, 880, 1175, 880, 1175);

        music.clip = MusicLoop();
        music.loop = true;
        ApplyVolume();
        music.Play();
    }

    public void Play(string clipName)
    {
        sfx.PlayOneShot(clips[clipName]);
        played?.Invoke(clipName);
    }

    public void ApplyVolume()
    {
        music.volume = PlayerPrefs.GetFloat("music", 0.5f) * 0.5f;
        sfx.volume = PlayerPrefs.GetFloat("sfx", 0.8f);
    }

    static AudioClip Make(string clipName, float[] data)
    {
        AudioClip clip = AudioClip.Create(clipName, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static void AddNote(float[] data, float start, float length, float frequency, float volume)
    {
        int from = (int)(start * Rate);
        for (int i = 0; i < length * Rate && from + i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float fade = Mathf.Exp(-4f * t / length) * Mathf.Min(1f, t * 200f);
            float wave = Mathf.Sin(2f * Mathf.PI * frequency * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * frequency * t);
            data[from + i] += wave * fade * volume;
        }
    }

    static AudioClip Notes(float step, params float[] frequencies)
    {
        float[] data = new float[(int)((frequencies.Length * step + 0.3f) * Rate)];
        for (int i = 0; i < frequencies.Length; i++) AddNote(data, i * step, 0.3f, frequencies[i], 0.35f);
        return Make("notes", data);
    }

    static AudioClip Sweep(float length, float from, float to, float noise)
    {
        float[] data = new float[(int)(length * Rate)];
        System.Random random = new System.Random(1);
        float phase = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float k = (float)i / data.Length;
            phase += 2f * Mathf.PI * Mathf.Lerp(from, to, k) / Rate;
            data[i] = (Mathf.Sin(phase) * (1f - noise) + ((float)random.NextDouble() * 2f - 1f) * noise) * (1f - k) * 0.6f;
        }
        return Make("sweep", data);
    }

    static AudioClip MusicLoop()
    {
        float[][] chords = { new[] { 262f, 330f, 392f }, new[] { 220f, 262f, 330f }, new[] { 175f, 220f, 262f }, new[] { 196f, 247f, 294f } };
        const float beat = 0.25f;
        float[] data = new float[(int)(chords.Length * 8 * beat * Rate)];
        for (int c = 0; c < chords.Length; c++)
        {
            for (int b = 0; b < 8; b++)
            {
                float time = (c * 8 + b) * beat;
                AddNote(data, time, 0.45f, chords[c][new[] { 0, 1, 2, 1, 0, 2, 1, 2 }[b]] * 2f, 0.12f);
                if (b % 4 == 0) AddNote(data, time, 0.8f, chords[c][0] * 0.5f, 0.3f);
            }
        }
        return Make("music", data);
    }
}
