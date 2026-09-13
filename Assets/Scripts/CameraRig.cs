using System.Collections;
using UnityEngine;

/// <summary>
/// カメラわり。しょうごとに よりひきを かえ、うちどころで ゆらす。
/// </summary>
public class CameraRig : MonoBehaviour
{
    public Camera Cam { get; private set; }

    Vector3 _pos, _look;
    float _shakeAmp, _shakeLeft, _shakeDur;
    float _drift;

    public static CameraRig Create(Transform parent)
    {
        var go = Ggd.Node(parent, "CameraRig");
        var rig = go.AddComponent<CameraRig>();

        var camGo = Ggd.Node(go.transform, "MainCamera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Ggd.H("2a3157");
        cam.fieldOfView = 48f;
        cam.nearClipPlane = 0.12f;
        cam.farClipPlane = 400f;
        cam.allowHDR = false;
        camGo.AddComponent<AudioListener>();

        rig.Cam = cam;
        rig._pos = new Vector3(0f, 6f, -18f);
        rig._look = new Vector3(0f, 1f, 0f);
        rig.Apply(0f);
        return rig;
    }

    void LateUpdate()
    {
        _drift += Time.deltaTime;
        if (_shakeLeft > 0f) _shakeLeft -= Time.deltaTime;
        Apply(Mathf.Max(0f, _shakeLeft));
    }

    void Apply(float shakeLeft)
    {
        Vector3 p = _pos;
        // てもちの ような わずかな ゆれ。とまっていても がめんが しぬのを ふせぐ。
        p += new Vector3(Mathf.Sin(_drift * 0.47f) * 0.045f, Mathf.Sin(_drift * 0.63f) * 0.035f, 0f);

        if (shakeLeft > 0f && _shakeDur > 0f)
        {
            float k = shakeLeft / _shakeDur;
            float a = _shakeAmp * k * k;
            p += new Vector3(Random.Range(-a, a), Random.Range(-a, a), Random.Range(-a, a) * 0.4f);
        }

        Cam.transform.position = p;
        Cam.transform.rotation = Quaternion.LookRotation((_look - p).normalized, Vector3.up);
    }

    public void CutTo(Vector3 pos, Vector3 look)
    {
        _pos = pos; _look = look;
        Apply(0f);
    }

    public IEnumerator MoveTo(Vector3 pos, Vector3 look, float dur = 1.1f)
    {
        Vector3 p0 = _pos, l0 = _look;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / dur;
            float e = Ggd.EaseInOut(Mathf.Clamp01(t));
            _pos = Vector3.Lerp(p0, pos, e);
            _look = Vector3.Lerp(l0, look, e);
            yield return null;
        }
        _pos = pos; _look = look;
    }

    public void Shake(float amp = 0.18f, float dur = 0.3f)
    {
        _shakeAmp = Mathf.Max(_shakeAmp * (_shakeLeft > 0f ? 1f : 0f), amp);
        _shakeDur = dur;
        _shakeLeft = dur;
    }

    public void SetFov(float fov) { Cam.fieldOfView = fov; }

    public IEnumerator ZoomFov(float fov, float dur)
    {
        float f0 = Cam.fieldOfView, t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / dur;
            Cam.fieldOfView = Mathf.Lerp(f0, fov, Ggd.EaseInOut(Mathf.Clamp01(t)));
            yield return null;
        }
        Cam.fieldOfView = fov;
    }

    // ---------------- しょうめん の カメラわり ----------------
    public static readonly Vector3 EstablishPos = new Vector3(-2f, 5.5f, -15f);
    public static readonly Vector3 EstablishLook = new Vector3(1f, 0.4f, 2f);

    public static readonly Vector3 BridgePos = new Vector3(-3.4f, 2.4f, -7f);
    public static readonly Vector3 BridgeLook = new Vector3(-0.2f, 0.9f, 0f);

    // やぎ（x=-2.4）と トロル（x=1.9）の あいだ を、ちかく から。
    public static readonly Vector3 BattlePos = new Vector3(-1.0f, 1.8f, -6.4f);
    public static readonly Vector3 BattleLook = new Vector3(-0.2f, 1.1f, 0f);

    // 三しょう。ひくく あおいで、おおきな やぎを 見あげる。
    public static readonly Vector3 MusouPos = new Vector3(-4.2f, 1.3f, -6.4f);
    public static readonly Vector3 MusouLook = new Vector3(0.4f, 1.9f, 0f);

    public static readonly Vector3 GorgePos = new Vector3(-2f, -3f, -12f);
    public static readonly Vector3 GorgeLook = new Vector3(1f, -9f, 1f);

    public static readonly Vector3 MeadowPos = new Vector3(9f, 4.6f, -11f);
    public static readonly Vector3 MeadowLook = new Vector3(16f, 1.2f, 3f);
}
