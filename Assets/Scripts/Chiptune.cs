using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// すべての おとを その場で 合成する ちいさな チップチューン。
/// 音源ファイルは ひとつも つかわない。
/// </summary>
public class Chiptune : MonoBehaviour
{
    public enum Wave { Square, Triangle, Saw, Noise }

    public static Chiptune I { get; private set; }
    public bool Muted { get; private set; }

    const int Rate = 44100;
    AudioSource _sfx, _bgm;
    readonly Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();
    Coroutine _bgmRoutine;
    string _bgmName;

    public static Chiptune Create(Transform parent)
    {
        var go = Ggd.Node(parent, "Chiptune");
        var c = go.AddComponent<Chiptune>();
        I = c;
        c._sfx = go.AddComponent<AudioSource>();
        c._sfx.playOnAwake = false;
        c._bgm = go.AddComponent<AudioSource>();
        c._bgm.playOnAwake = false;
        c._bgm.volume = 0.5f;
        return c;
    }

    public void SetMuted(bool m)
    {
        Muted = m;
        AudioListener.volume = m ? 0f : 1f;
    }

    // ---------------- おんぱの せいせい ----------------
    AudioClip Clip(float freq, float dur, Wave wave, float vol)
    {
        string key = freq.ToString("F0") + "|" + dur.ToString("F2") + "|" + wave + "|" + vol.ToString("F2");
        if (_cache.TryGetValue(key, out var cached)) return cached;

        int n = Mathf.Max(64, Mathf.RoundToInt(Rate * dur));
        var data = new float[n];
        float phase = 0f, step = freq / Rate;
        var rs = new System.Random(1337);

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            // ファミコンらしく、たちあがりは するどく、きえぎわは しぜんに
            float env = Mathf.Exp(-4.5f * t) * Mathf.Min(1f, i / 220f);
            float s;
            switch (wave)
            {
                case Wave.Triangle: s = 4f * Mathf.Abs(phase - 0.5f) - 1f; break;
                case Wave.Saw: s = phase * 2f - 1f; break;
                case Wave.Noise: s = (float)rs.NextDouble() * 2f - 1f; break;
                default: s = phase < 0.5f ? 1f : -1f; break;
            }
            data[i] = s * env * vol;
            phase += step;
            if (phase >= 1f) phase -= 1f;
        }

        var clip = AudioClip.Create(key, n, 1, Rate, false);
        clip.SetData(data, 0);
        _cache[key] = clip;
        return clip;
    }

    public void Tone(float freq, float dur, Wave wave = Wave.Square, float vol = 0.35f, float delay = 0f)
    {
        if (freq <= 0f) return;
        if (delay <= 0f) _sfx.PlayOneShot(Clip(freq, dur, wave, 1f), vol);
        else StartCoroutine(DelayedTone(freq, dur, wave, vol, delay));
    }

    IEnumerator DelayedTone(float freq, float dur, Wave wave, float vol, float delay)
    {
        yield return new WaitForSeconds(delay);
        _sfx.PlayOneShot(Clip(freq, dur, wave, 1f), vol);
    }

    // ---------------- こうかおん ----------------
    public void Typing() { Tone(1500f, 0.02f, Wave.Square, 0.05f); }
    public void Cursor() { Tone(760f, 0.05f, Wave.Square, 0.22f); }
    public void Confirm() { Tone(880f, 0.06f); Tone(1320f, 0.09f, Wave.Square, 0.28f, 0.06f); }
    public void Denied() { Tone(180f, 0.14f, Wave.Square, 0.25f); }
    public void Talk() { Tone(620f, 0.08f, Wave.Triangle, 0.3f); Tone(880f, 0.11f, Wave.Triangle, 0.26f, 0.07f); }

    public void Hit()
    {
        Tone(190f, 0.11f, Wave.Square, 0.35f);
        Tone(95f, 0.18f, Wave.Saw, 0.3f, 0.02f);
        Tone(2000f, 0.05f, Wave.Noise, 0.12f);
    }

    public void Crit()
    {
        Tone(250f, 0.1f, Wave.Saw, 0.45f);
        Tone(120f, 0.3f, Wave.Square, 0.4f, 0.05f);
        Tone(58f, 0.5f, Wave.Saw, 0.35f, 0.1f);
        Tone(1200f, 0.12f, Wave.Noise, 0.2f);
    }

    public void Weak() { Tone(320f, 0.05f, Wave.Triangle, 0.18f); }
    public void Hurt() { Tone(300f, 0.09f, Wave.Saw, 0.34f); Tone(140f, 0.22f, Wave.Saw, 0.3f, 0.05f); }

    public void Roar()
    {
        Tone(72f, 0.65f, Wave.Saw, 0.45f);
        Tone(48f, 0.9f, Wave.Square, 0.38f, 0.1f);
        Tone(300f, 0.35f, Wave.Noise, 0.12f);
    }

    public void Ko()
    {
        Tone(420f, 0.1f, Wave.Square, 0.35f);
        Tone(300f, 0.12f, Wave.Square, 0.35f, 0.1f);
        Tone(190f, 0.55f, Wave.Square, 0.35f, 0.23f);
    }

    public void Fanfare()
    {
        float[] f = { 523f, 659f, 784f, 1046f };
        for (int i = 0; i < f.Length; i++) Tone(f[i], 0.18f, Wave.Square, 0.3f, i * 0.11f);
    }

    public void Splash()
    {
        Tone(400f, 0.5f, Wave.Noise, 0.3f);
        Tone(90f, 0.6f, Wave.Saw, 0.25f, 0.04f);
    }

    // ---------------- BGM ----------------
    struct Track { public float Step; public float[] Lead; public float[] Bass; }

    static readonly Dictionary<string, Track> Tracks = new Dictionary<string, Track>
    {
        { "field", new Track { Step = 0.150f,
            Lead = new[]{440f,0,523f,0,587f,0,523f,0,440f,0,392f,0,440f,0,0,0},
            Bass = new[]{220f,0,0,0,165f,0,0,0,196f,0,0,0,220f,0,0,0} } },
        { "tense", new Track { Step = 0.140f,
            Lead = new[]{294f,0,349f,0,294f,0,262f,0,233f,0,262f,0,294f,0,0,0},
            Bass = new[]{147f,147f,0,0,131f,131f,0,0,117f,117f,0,0,131f,0,0,0} } },
        { "boss", new Track { Step = 0.105f,
            Lead = new[]{659f,659f,0,784f,0,659f,0,587f,523f,523f,0,587f,0,659f,784f,0},
            Bass = new[]{165f,165f,165f,165f,131f,131f,131f,131f,110f,110f,110f,110f,123f,123f,123f,123f} } },
        { "calm", new Track { Step = 0.210f,
            Lead = new[]{523f,0,0,587f,0,0,659f,0,784f,0,0,659f,0,587f,0,0},
            Bass = new[]{262f,0,0,0,196f,0,0,0,220f,0,0,0,262f,0,0,0} } },
    };

    public void Bgm(string name)
    {
        if (_bgmName == name) return;
        _bgmName = name;
        if (_bgmRoutine != null) { StopCoroutine(_bgmRoutine); _bgmRoutine = null; }
        if (string.IsNullOrEmpty(name) || !Tracks.ContainsKey(name)) return;
        _bgmRoutine = StartCoroutine(BgmLoop(Tracks[name]));
    }

    IEnumerator BgmLoop(Track t)
    {
        int i = 0;
        while (true)
        {
            int k = i % 16;
            if (t.Lead[k] > 0f) _bgm.PlayOneShot(Clip(t.Lead[k], 0.13f, Wave.Square, 1f), 0.11f);
            if (t.Bass[k] > 0f) _bgm.PlayOneShot(Clip(t.Bass[k], 0.16f, Wave.Triangle, 1f), 0.17f);
            i++;
            yield return new WaitForSeconds(t.Step);
        }
    }
}
