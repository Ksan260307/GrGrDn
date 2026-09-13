using System.Collections.Generic;
using UnityEngine;

/// <summary>たにがわの ながれ。もようを ずらして ながす。</summary>
public class RiverScroll : MonoBehaviour
{
    public float Speed = 0.09f;
    Material _mat;
    float _t;

    void Start() { _mat = GetComponent<MeshRenderer>().material; }
    void Update()
    {
        if (_mat == null) return;
        _t += Time.deltaTime * Speed;
        _mat.mainTextureOffset = new Vector2(_t, Mathf.Sin(_t * 1.7f) * 0.02f);
    }
}

/// <summary>はしの したで ゆれる ランタン。</summary>
public class Swing : MonoBehaviour
{
    public float Amplitude = 9f;
    public float Period = 3.4f;
    float _seed;

    void Start() { _seed = Random.value * 10f; }
    void Update()
    {
        float a = Mathf.Sin((Time.time + _seed) * (Mathf.PI * 2f / Period)) * Amplitude;
        transform.localRotation = Quaternion.Euler(0f, 0f, a);
    }
}

/// <summary>くみあがった せかい への とっかかり。</summary>
public class World : MonoBehaviour
{
    public Transform BridgeRoot;
    public List<Transform> Planks = new List<Transform>();
    public Transform Lantern;
    public Transform KeyLight;
    public Transform RiverSurface;

    /// <summary>はしの いたを 一まい おとす。三しょう の おもみ。</summary>
    public void BreakPlank()
    {
        if (Planks.Count < 6) return;
        for (int n = 0; n < 8; n++)
        {
            var p = Planks[Random.Range(Planks.Count / 3, Planks.Count * 2 / 3)];
            if (p == null || !p.gameObject.activeSelf || p.GetComponent<Rigidbody>() != null) continue;
            var rb = p.gameObject.AddComponent<Rigidbody>();
            rb.mass = 4f;
            rb.AddForce(new Vector3(Random.Range(-2f, 2f), Random.Range(1f, 3f), Random.Range(-3f, 3f)),
                        ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * 6f, ForceMode.Impulse);
            Destroy(p.gameObject, 6f);
            return;
        }
    }
}

/// <summary>
/// たにがわと はしを たてる。
/// かたち（がけ・やまなみ・はし・おか）は Blender から、
/// うごく もの・ひかる もの（そら・ひかり・ながれ・ランタン）は ここで。
/// </summary>
public static class WorldBuilder
{
    public static World Build(Transform parent)
    {
        var root = Ggd.Node(parent, "World");
        var world = root.AddComponent<World>();

        BuildAtmosphere(root.transform, world);
        LoadTerrain(root.transform);
        LoadBridge(root.transform, world);
        BuildRiver(root.transform, world);

        return world;
    }

    // ---------------- そら と ひかり ----------------
    static void BuildAtmosphere(Transform root, World world)
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Ggd.H("4a5a96");
        RenderSettings.ambientEquatorColor = Ggd.H("2d3763");
        RenderSettings.ambientGroundColor = Ggd.H("151b33");

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Ggd.H("36406b");
        RenderSettings.fogDensity = 0.0086f;

        // ゆうひ。かくどが ひくすぎると、うわむきの めん（はしの いた）に
        // ほとんど あたらず、ばめん ぜんたいが よる に なって しまう。
        // むきにも きを つける。うしろから あてると、カメラに むいた めんが
        // ぜんぶ かげに なって、やぎが あおく しずんで 見える。
        var keyGo = Ggd.Node(root, "KeyLight");
        keyGo.transform.rotation = Quaternion.Euler(34f, -58f, 0f);
        var key = keyGo.AddComponent<Light>();
        key.type = LightType.Directional;
        key.color = Ggd.H("ffc070");
        key.intensity = 1.9f;
        key.shadows = LightShadows.Soft;
        key.shadowStrength = 0.6f;
        world.KeyLight = keyGo.transform;

        // たにそこ がわからの ひえた あおい かえりびかり。
        var fillGo = Ggd.Node(root, "FillLight");
        fillGo.transform.rotation = Quaternion.Euler(22f, 42f, 0f);
        var fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = Ggd.H("6d90c8");
        fill.intensity = 0.6f;
        fill.shadows = LightShadows.None;

        // ゆうひの ばんめん（とおくの そら に はりつける）。
        var sun = Ggd.Prim(PrimitiveType.Quad, root, "Sun", new Vector3(-26f, 12f, 150f),
                           Vector3.one * 26f, Ggd.Glow(Ggd.H("d98f45"), 1.5f));
        sun.transform.localEulerAngles = new Vector3(0f, 180f, 0f);

        // ほし。にしの そら には まだ すこし。
        var rs = new System.Random(11);
        var star = Ggd.Glow(Ggd.Bone, 1.1f);
        for (int i = 0; i < 26; i++)
        {
            float x = (float)(rs.NextDouble() * 200.0 - 100.0);
            float y = 26f + (float)rs.NextDouble() * 48f;
            var q = Ggd.Prim(PrimitiveType.Quad, root, "Star", new Vector3(x, y, 165f),
                             Vector3.one * (0.35f + (float)rs.NextDouble() * 0.4f), star);
            q.transform.localEulerAngles = new Vector3(0f, 180f, 0f);
        }
    }

    // ---------------- Blender から ----------------
    static GameObject LoadModel(Transform parent, string resource)
    {
        var prefab = Resources.Load<GameObject>(resource);
        if (prefab == null)
        {
            Debug.LogError("モデルが 見つからない: Assets/Resources/" + resource +
                           ".fbx —— tools/blender/build_assets.py を はしらせて ください。");
            return null;
        }
        var go = Object.Instantiate(prefab, parent);
        go.name = resource.Substring(resource.LastIndexOf('/') + 1);
        go.transform.localPosition = Vector3.zero;
        Ggd.ApplyPalette(go);
        return go;
    }

    static void LoadTerrain(Transform root)
    {
        LoadModel(root, "Models/Terrain");
    }

    static void LoadBridge(Transform root, World world)
    {
        var bridge = LoadModel(root, "Models/Bridge");
        if (bridge == null) return;
        world.BridgeRoot = bridge.transform;

        // いた を 一まいずつ ひかえておく。三しょう で おとす ため。
        foreach (var t in bridge.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("Plank")) world.Planks.Add(t);

        // はしの したの ランタン。トロルの すみかの あかり。
        // はしの モデルの したに ぶらさげない こと —— あちらは スケール 100ばい なので、
        // 0.8 の ずれが 80 ユニット さきに とんで いく。
        var pivot = Ggd.Node(root, "LanternPivot", new Vector3(0.8f, -0.4f, 0f));
        pivot.AddComponent<Swing>();
        Ggd.Box(pivot.transform, "Cord", new Vector3(0f, -0.55f, 0f),
                new Vector3(0.04f, 1.1f, 0.04f), Ggd.Mat(Ggd.WoodDark));
        var lamp = Ggd.Box(pivot.transform, "Lantern", new Vector3(0f, -1.25f, 0f),
                           new Vector3(0.3f, 0.4f, 0.3f), Ggd.Emissive(Ggd.Ember, 2.6f));
        var pl = lamp.AddComponent<Light>();
        pl.type = LightType.Point;
        pl.color = Ggd.Ember;
        pl.intensity = 3.4f;
        pl.range = 12f;
        world.Lantern = lamp.transform;
    }

    // ---------------- たにがわ ----------------
    static void BuildRiver(Transform root, World world)
    {
        var mat = Ggd.Mat(Ggd.Water, 0.55f);
        mat.mainTexture = Ggd.RiverPattern();
        mat.mainTextureScale = new Vector2(4f, 12f);

        var river = Ggd.Prim(PrimitiveType.Plane, root, "River",
                             new Vector3(0f, Ggd.GorgeY, 12f), new Vector3(3.2f, 1f, 14f), mat);
        river.AddComponent<RiverScroll>();
        world.RiverSurface = river.transform;
    }
}
