using UnityEngine;

// Простые звуки, сгенерированные кодом (файлы не нужны).
public static class Sfx
{
    public const int Click = 0, Good = 1, Bad = 2;
    static AudioClip[] clips;

    static AudioClip Tone(float freq, float dur)
    {
        int rate = 44100;
        int n = (int)(rate * dur);
        var data = new float[n];
        for (int i = 0; i < n; i++)
            data[i] = Mathf.Sin(2f * Mathf.PI * freq * i / rate) * (1f - (float)i / n) * 0.4f;
        var c = AudioClip.Create("tone", n, 1, rate, false);
        c.SetData(data, 0);
        return c;
    }

    public static void Play(int kind)
    {
        var f = GameFlow.I;
        if (f == null || f.Audio == null) return;
        if (clips == null) clips = new AudioClip[] { Tone(660f, 0.05f), Tone(880f, 0.18f), Tone(200f, 0.25f) };
        f.Audio.PlayOneShot(clips[kind], Prefs.Sfx);
    }
}
