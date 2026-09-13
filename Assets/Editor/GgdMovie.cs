#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;

/// <summary>
/// FrameRecorder が はいた れんばんの PNG と なまの PCM を、
/// Editor の MediaEncoder で 一本の MP4（H.264）に まとめる。
/// ffmpeg などの そとの どうぐ は つかわない。
///
///   Unity.exe -batchmode -quit -projectPath . \
///             -executeMethod GgdMovie.Encode -ggdframes &lt;フレームの ばしょ&gt; -ggdout &lt;out.mp4&gt;
/// </summary>
public static class GgdMovie
{
    [MenuItem("がらがらどん/デモ動画を まとめる")]
    public static void EncodeFromMenu()
    {
        string dir = EditorUtility.OpenFolderPanel("フレームの ばしょ", "", "");
        if (string.IsNullOrEmpty(dir)) return;
        Build(dir, Path.Combine(dir, "demo.mp4"));
    }

    public static void Encode()
    {
        string frames = Arg("-ggdframes"), outPath = Arg("-ggdout");
        if (frames == null || outPath == null)
        {
            Debug.LogError("MOVIE: -ggdframes と -ggdout が いる");
            EditorApplication.Exit(2);
            return;
        }
        try
        {
            Build(frames, outPath);
        }
        catch (Exception e)
        {
            Debug.LogError("MOVIE: しっぱい " + e);
            EditorApplication.Exit(3);
        }
    }

    static string Arg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
        return null;
    }

    static void Build(string dir, string outPath)
    {
        var info = ReadInfo(Path.Combine(dir, "info.txt"));
        int fps = Get(info, "fps", 30);
        int sampleRate = Get(info, "sampleRate", 48000);
        int channels = Get(info, "channels", 2);

        var files = Directory.GetFiles(dir, "f*.png");
        Array.Sort(files, StringComparer.Ordinal);
        if (files.Length == 0) throw new Exception("フレームが ない: " + dir);

        // 1まいめ から おおきさ を とる。
        var probe = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        probe.LoadImage(File.ReadAllBytes(files[0]));
        int w = probe.width, h = probe.height;
        UnityEngine.Object.DestroyImmediate(probe);

        var video = new VideoTrackAttributes
        {
            frameRate = new MediaRational(fps),
            width = (uint)w,
            height = (uint)h,
            includeAlpha = false,
            bitRateMode = VideoBitrateMode.High,
        };

        string pcmPath = Path.Combine(dir, "audio.f32");
        bool hasAudio = File.Exists(pcmPath) && new FileInfo(pcmPath).Length > 1024;

        Debug.Log(string.Format("MOVIE: {0} コマ / {1}x{2} / {3}fps / おと={4} -> {5}",
                                files.Length, w, h, fps, hasAudio ? "あり" : "なし", outPath));

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
        if (File.Exists(outPath)) File.Delete(outPath);

        // LoadImage は PNG に あわせて フォーマットを つくりなおす。アルファの ない PNG は
        // RGB24 に なり、MediaEncoder は それを うけとらない（format 5 expected 4）。
        // よみこみ よう と わたす よう を わけ、わたす ほうを RGBA32 に かためる。
        var scratch = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);

        if (hasAudio)
        {
            var audio = new AudioTrackAttributes
            {
                sampleRate = new MediaRational(sampleRate),
                channelCount = (ushort)channels,
                language = "ja",
            };
            using (var enc = new MediaEncoder(outPath, video, audio))
            using (var pcm = new BinaryReader(File.OpenRead(pcmPath)))
            {
                long totalFloats = pcm.BaseStream.Length / 4;
                // コマ 1まい あたりの サンプルすう（あまりは さいごの コマに つける）。
                long perFrame = totalFloats / files.Length;
                perFrame -= perFrame % channels;

                for (int i = 0; i < files.Length; i++)
                {
                    AddFrame(enc, scratch, tex, files[i]);

                    long want = (i == files.Length - 1)
                        ? (pcm.BaseStream.Length - pcm.BaseStream.Position) / 4
                        : perFrame;
                    if (want > 0)
                    {
                        var buf = new NativeArray<float>((int)want, Allocator.Temp);
                        for (int s = 0; s < want; s++) buf[s] = pcm.ReadSingle();
                        enc.AddSamples(buf);
                        buf.Dispose();
                    }
                }
            }
        }
        else
        {
            using (var enc = new MediaEncoder(outPath, video))
                for (int i = 0; i < files.Length; i++) AddFrame(enc, scratch, tex, files[i]);
        }

        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(scratch);

        var fi = new FileInfo(outPath);
        Debug.Log(string.Format("MOVIE: できあがり {0} ({1:F1} MB, {2:F1} びょう)",
                                outPath, fi.Length / 1048576.0, files.Length / (double)fps));
    }

    static void AddFrame(MediaEncoder enc, Texture2D scratch, Texture2D rgba, string png)
    {
        scratch.LoadImage(File.ReadAllBytes(png));
        rgba.SetPixels32(scratch.GetPixels32());
        rgba.Apply(false);
        enc.AddFrame(rgba);
    }

    static Dictionary<string, string> ReadInfo(string path)
    {
        var d = new Dictionary<string, string>();
        if (!File.Exists(path)) return d;
        foreach (var line in File.ReadAllLines(path))
        {
            int eq = line.IndexOf('=');
            if (eq > 0) d[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
        }
        return d;
    }

    static int Get(Dictionary<string, string> d, string key, int fallback)
    {
        string v;
        int n;
        return d.TryGetValue(key, out v) && int.TryParse(v, out n) ? n : fallback;
    }
}
#endif
