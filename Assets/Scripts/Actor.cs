using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// やぎ と トロル に きょうつうの うごき。
/// かたちは Blender、うごきは ここ。アニメーションクリップは つかわない。
/// </summary>
public class Actor : MonoBehaviour
{
    public Transform Body;
    public Transform Head;
    public List<Transform> Legs = new List<Transform>();
    public MeshRenderer[] Renderers;
    public float Facing = 1f;     // ワールド X の どちらを むいているか
    public float BobAmount = 0.035f;
    public float BobSpeed = 5.5f;

    bool _bound;
    float _phase, _walk, _homeScale = 1f;
    Vector3 _bodyHome, _bodyUp = Vector3.up;
    Quaternion _headHome = Quaternion.identity;
    Vector3 _headAxis = Vector3.forward;
    readonly List<Quaternion> _legHome = new List<Quaternion>();
    readonly List<Vector3> _legAxis = new List<Vector3>();
    MaterialPropertyBlock _mpb;
    Coroutine _flash;

    /// <summary>
    /// こどもを つなぎおえてから、ルートが むかいてい（かいてん なし）の うちに よぶ。
    /// Awake だのみに すると、まだ からっぽの うちに ホームいちを ひかえて しまう。
    ///
    /// FBX の なかみ は Blender の じくの まま（ルートに 90ど の かいてん）な ので、
    /// 「うえ」「よこ」が どの ほうこうか を ここで ひかえて おく。
    /// </summary>
    public void Bind()
    {
        _phase = Random.value * 6f;
        _mpb = new MaterialPropertyBlock();
        Renderers = GetComponentsInChildren<MeshRenderer>(true);

        if (Body != null)
        {
            _bodyHome = Body.localPosition;
            // モデルの なかは たんい 100ばい。ながさを もつ ずれ は、
            // かならず おやの ものさし に なおしてから たす。
            _bodyUp = Body.parent.InverseTransformVector(Vector3.up);
        }
        if (Head != null)
        {
            _headHome = Head.localRotation;
            _headAxis = Head.parent.InverseTransformDirection(Vector3.forward).normalized;
        }
        _legHome.Clear();
        _legAxis.Clear();
        foreach (var leg in Legs)
        {
            _legHome.Add(leg != null ? leg.localRotation : Quaternion.identity);
            _legAxis.Add(leg != null
                ? leg.parent.InverseTransformDirection(Vector3.right).normalized
                : Vector3.right);
        }

        _homeScale = transform.localScale.x;
        _bound = true;
    }

    void Update()
    {
        if (!_bound) return;

        _phase += Time.deltaTime * BobSpeed * (1f + _walk * 1.4f);
        if (Body != null)
        {
            float b = Mathf.Sin(_phase) * BobAmount * (1f + _walk * 2.2f);
            Body.localPosition = _bodyHome + _bodyUp * b;
        }
        for (int i = 0; i < Legs.Count; i++)
        {
            if (Legs[i] == null) continue;
            float sign = (i % 2 == 0) ? 1f : -1f;
            if (i >= 2) sign = -sign;
            float a = Mathf.Sin(_phase * 1.6f + (i < 2 ? 0f : Mathf.PI)) * 34f * _walk * sign;
            Legs[i].localRotation = _legHome[i] * Quaternion.AngleAxis(a, _legAxis[i]);
        }
        _walk = Mathf.MoveTowards(_walk, 0f, Time.deltaTime * 3.2f);
    }

    public void FaceTo(float sign)
    {
        Facing = Mathf.Sign(sign);
        transform.localRotation = Quaternion.Euler(0f, Facing > 0f ? 0f : 180f, 0f);
    }

    public void SetSize(float s)
    {
        transform.localScale = Vector3.one * s;
        _homeScale = s;
    }

    // ---------------- いどう ----------------
    public IEnumerator WalkTo(float x, float speed = 2.4f, string clack = null)
    {
        Vector3 from = transform.position;
        var to = new Vector3(x, from.y, from.z);
        float dist = Mathf.Abs(to.x - from.x);
        if (dist < 0.01f) yield break;
        FaceTo(to.x - from.x);
        float dur = dist / speed, t = 0f, step = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / dur;
            _walk = 1f;
            transform.position = Vector3.Lerp(from, to, Ggd.EaseInOut(Mathf.Clamp01(t)));
            step += Time.deltaTime;
            if (clack != null && step > 0.26f)
            {
                step = 0f;
                Chiptune.I.Tone(Random.Range(110f, 150f), 0.07f, Chiptune.Wave.Square, 0.12f);
            }
            yield return null;
        }
        transform.position = to;
    }

    /// <summary>まえへ とびこんで、つのを つきだす。</summary>
    public IEnumerator Lunge(float distance = 0.8f, float speed = 1f)
    {
        Vector3 home = transform.position;
        Vector3 far = home + new Vector3(Facing * distance, 0f, 0f);
        yield return Tween(0.11f / speed, t =>
        {
            transform.position = Vector3.Lerp(home, far, Ggd.EaseOut(t));
            if (Head != null) Head.localRotation = _headHome * Quaternion.AngleAxis(-22f * t, _headAxis);
        });
        yield return Tween(0.17f / speed, t =>
        {
            transform.position = Vector3.Lerp(far, home, Ggd.EaseInOut(t));
            if (Head != null) Head.localRotation = _headHome * Quaternion.AngleAxis(-22f * (1f - t), _headAxis);
        });
        transform.position = home;
        if (Head != null) Head.localRotation = _headHome;
    }

    /// <summary>うたれて のけぞる。</summary>
    public IEnumerator HitReact(float power = 1f)
    {
        Flash(Ggd.Blood, 0.18f);
        Vector3 home = transform.position;
        Vector3 back = home - new Vector3(Facing * 0.42f * power, 0f, 0f);
        yield return Tween(0.08f, t => transform.position = Vector3.Lerp(home, back, Ggd.EaseOut(t)));
        yield return Tween(0.22f, t => transform.position = Vector3.Lerp(back, home, Ggd.EaseInOut(t)));
        transform.position = home;
    }

    /// <summary>大きく ふきとぶ。三しょう の むそう ようの てごたえ。</summary>
    public IEnumerator Knockback(float distance, float height)
    {
        Flash(Ggd.Blood, 0.2f);
        Vector3 home = transform.position;
        Vector3 back = home - new Vector3(Facing * distance, 0f, 0f);
        float yaw = Facing > 0f ? 0f : 180f;
        yield return Tween(0.19f, t =>
        {
            var p = Vector3.Lerp(home, back, Ggd.EaseOut(t));
            p.y = home.y + Mathf.Sin(t * Mathf.PI) * height;
            transform.position = p;
            transform.localRotation = Quaternion.Euler(0f, yaw, -t * 26f);
        });
        yield return Tween(0.4f, t =>
        {
            transform.position = Vector3.Lerp(back, home, Ggd.EaseInOut(t));
            transform.localRotation = Quaternion.Euler(0f, yaw, -(1f - t) * 26f);
        });
        transform.position = home;
        transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
    }

    /// <summary>たにへ おちていく。まわりながら、みずしぶきまで。</summary>
    public IEnumerator FallIntoGorge(float launchHeight = 7f, float outward = 3.5f)
    {
        Vector3 start = transform.position;
        var apex = start + new Vector3(-Facing * outward * 0.4f, launchHeight, 1.5f);
        yield return Tween(0.42f, t =>
        {
            transform.position = Vector3.Lerp(start, apex, Ggd.EaseOut(t));
            transform.localRotation = Quaternion.Euler(t * 210f, 180f, t * 120f);
        });
        var bottom = new Vector3(apex.x - Facing * outward, Ggd.GorgeY + 0.4f, apex.z + 2f);
        yield return Tween(1.25f, t =>
        {
            transform.position = Vector3.Lerp(apex, bottom, t * t);
            transform.localRotation = Quaternion.Euler(210f + t * 760f, 180f, 120f + t * 520f);
            transform.localScale = Vector3.one * _homeScale * Mathf.Lerp(1f, 0.75f, t);
        });
        Chiptune.I.Splash();
        yield return Tween(0.5f, t =>
        {
            var p = transform.position;
            p.y = Mathf.Lerp(Ggd.GorgeY + 0.4f, Ggd.GorgeY - 2.5f, t);
            transform.position = p;
        });
        gameObject.SetActive(false);
        transform.localScale = Vector3.one * _homeScale;
    }

    /// <summary>はしの したから はいあがってくる。</summary>
    public IEnumerator ClimbUp(float fromDepth = 3.4f, float dur = 1.1f)
    {
        Vector3 home = transform.position;
        transform.position = home - new Vector3(0f, fromDepth, 0f);
        gameObject.SetActive(true);
        Vector3 start = transform.position;
        yield return Tween(dur, t =>
        {
            var p = Vector3.Lerp(start, home, Ggd.EaseOut(t));
            p.x += Mathf.Sin(t * Mathf.PI * 3f) * 0.14f;
            transform.position = p;
        });
        transform.position = home;
    }

    // ---------------- いろ ----------------
    public void Flash(Color c, float dur)
    {
        if (!_bound || !gameObject.activeInHierarchy) return;
        if (_flash != null) StopCoroutine(_flash);
        _flash = StartCoroutine(FlashRoutine(c, dur));
    }

    IEnumerator FlashRoutine(Color c, float dur)
    {
        _mpb.SetColor("_Color", c);
        foreach (var r in Renderers) if (r != null) r.SetPropertyBlock(_mpb);
        yield return new WaitForSeconds(dur);
        foreach (var r in Renderers) if (r != null) r.SetPropertyBlock(null);
        _flash = null;
    }

    public static IEnumerator Tween(float dur, System.Action<float> step)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / dur;
            step(Mathf.Clamp01(t));
            yield return null;
        }
    }
}

/// <summary>
/// Blender で つくった モデルを よみこみ、うごかせる ように つなぐ。
/// モデルが 見つからない ときは、あそびが とまらない ていどの かりの すがたで つづける。
/// </summary>
public static class ActorBuilder
{
    public static Actor Goat(Transform parent, string name, float size)
    {
        var actor = Load(parent, "Models/Goat", name, 4);
        if (actor == null) return Placeholder(parent, name, size, Ggd.Fleece, 1f);
        actor.BobAmount = 0.035f;
        actor.BobSpeed = 5.5f;
        actor.Bind();          // ルートが むかいてい の うちに、じくを ひかえる
        actor.FaceTo(1f);
        actor.SetSize(size);
        return actor;
    }

    public static Actor Troll(Transform parent, string name)
    {
        var actor = Load(parent, "Models/Troll", name, 2);
        if (actor == null) return Placeholder(parent, name, 1f, Ggd.TrollSkin, 3.4f);
        actor.BobAmount = 0.06f;
        actor.BobSpeed = 3.4f;
        actor.Bind();
        actor.FaceTo(-1f);
        return actor;
    }

    /// <summary>
    /// FBX の ルートには、たんいの スケール(100) と じくの かいてん(90ど) が のっている。
    /// それを じかに うごかすと モデルが つぶれる ので、
    /// じぶんの からっぽの ルートで つつみ、そとがわ だけを あつかう。
    /// </summary>
    static Actor Load(Transform parent, string resource, string name, int legs)
    {
        var prefab = Resources.Load<GameObject>(resource);
        if (prefab == null)
        {
            Debug.LogError("モデルが 見つからない: Assets/Resources/" + resource +
                           ".fbx —— tools/blender/build_assets.py を はしらせて ください。");
            return null;
        }

        var root = Ggd.Node(parent, name);
        var model = Object.Instantiate(prefab, root.transform);
        model.name = "Model";
        model.transform.localPosition = Vector3.zero;   // かいてんと スケールは そのまま のこす
        Ggd.ApplyPalette(model);

        var actor = root.AddComponent<Actor>();
        actor.Body = Ggd.Find(root.transform, "Body");
        actor.Head = Ggd.Find(root.transform, "Head");
        for (int i = 0; i < legs; i++)
        {
            var hip = Ggd.Find(root.transform, "Hip" + i);
            if (hip != null) actor.Legs.Add(hip);
        }
        return actor;
    }

    static Actor Placeholder(Transform parent, string name, float size, Color color, float height)
    {
        var root = Ggd.Node(parent, name);
        var actor = root.AddComponent<Actor>();
        var body = Ggd.Node(root.transform, "Body", new Vector3(0f, height * 0.5f, 0f));
        Ggd.Prim(PrimitiveType.Capsule, body.transform, "Placeholder", Vector3.zero,
                 new Vector3(height * 0.4f, height * 0.5f, height * 0.4f), Ggd.Mat(color));
        actor.Body = body.transform;
        actor.FaceTo(1f);
        actor.SetSize(size);
        actor.Bind();
        return actor;
    }
}
