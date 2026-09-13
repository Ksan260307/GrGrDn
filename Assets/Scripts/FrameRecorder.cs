using System.Collections;
using System.IO;
using Unity.Collections;
using UnityEngine;

/// <summary>
/// PR用の みじかい えいぞうを とる ための しかけ。
///
/// Time.captureFramerate を たてると、じっさいの えがく はやさに かかわらず
/// 1コマ ぴったり 1/fps びょう すすむ。だから コマおとし の ない えいぞうが とれる。
/// おとは AudioRenderer で コマと そろえて ひろう（じかんの ながれが かわる ので、
/// ふつうの ろくおんでは ずれて しまう）。
///
/// できあがるのは れんばんの PNG と なまの PCM。MP4 への まとめは
/// Editor がわ（GgdMovie）が うけもつ。
/// </summary>
public class FrameRecorder : MonoBehaviour
{
    public bool Finished { get; private set; }

    string _dir;
    int _fps, _maxFrames, _frame;
    bool _stop, _audio;
    BinaryWriter _pcm;
    int _channels, _sampleRate;

    public static FrameRecorder Begin(Transform parent, string dir, int fps, int maxFrames)
    {
        Directory.CreateDirectory(dir);
        var go = Ggd.Node(parent, "FrameRecorder");
        var r = go.AddComponent<FrameRecorder>();
        r._dir = dir;
        r._fps = fps;
        r._maxFrames = maxFrames;
        r.StartCoroutine(r.Capture());
        return r;
    }

    public void Stop() { _stop = true; }

    IEnumerator Capture()
    {
        Time.captureFramerate = _fps;

        _channels = ChannelCount(AudioSettings.speakerMode);
        _sampleRate = AudioSettings.outputSampleRate;
        try
        {
            _pcm = new BinaryWriter(File.Create(Path.Combine(_dir, "audio.f32")));
            AudioRenderer.Start();
            _audio = true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("おとの ろくおんは 見おくり: " + e.Message);
            _audio = false;
        }

        while (!_stop && _frame < _maxFrames)
        {
            yield return new WaitForEndOfFrame();

            if (_audio)
            {
                int n = AudioRenderer.GetSampleCountForCaptureFrame();
                var buf = new NativeArray<float>(n * _channels, Allocator.Temp);
                AudioRenderer.Render(buf);
                for (int i = 0; i < buf.Length; i++) _pcm.Write(buf[i]);
                buf.Dispose();
            }

            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(_dir, "f" + _frame.ToString("D5") + ".png"), tex.EncodeToPNG());
            Destroy(tex);
            _frame++;
        }

        if (_audio)
        {
            AudioRenderer.Stop();
            _pcm.Flush();
            _pcm.Dispose();
            _pcm = null;
        }

        // まとめる がわが しる ひつようの ある こと を そえて おく。
        File.WriteAllText(Path.Combine(_dir, "info.txt"),
            "frames=" + _frame + "\nfps=" + _fps +
            "\nsampleRate=" + _sampleRate + "\nchannels=" + _channels +
            "\nwidth=" + Screen.width + "\nheight=" + Screen.height + "\n");

        Time.captureFramerate = 0;
        Finished = true;
        Debug.Log("ろくが おわり: " + _frame + " コマ -> " + _dir);
    }

    static int ChannelCount(AudioSpeakerMode mode)
    {
        switch (mode)
        {
            case AudioSpeakerMode.Mono: return 1;
            case AudioSpeakerMode.Quad: return 4;
            case AudioSpeakerMode.Surround: return 5;
            case AudioSpeakerMode.Mode5point1: return 6;
            case AudioSpeakerMode.Mode7point1: return 8;
            default: return 2;
        }
    }
}
