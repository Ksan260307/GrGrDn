using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 三びきのやぎの がらがらどん — きょうつうの いろ・かたち・そざい。
/// かたちは Blender（tools/blender/build_assets.py）、色は ここ。
/// </summary>
public static class Ggd
{
    // ---- ワールドの ものさし（たにがわに かかる はし）----
    public const float BridgeHalf = 6.5f;   // 橋は X = -6.5 .. +6.5
    public const float BridgeHalfZ = 1.35f; // 橋の はば（かたがわ）
    public const float DeckY = 0f;          // 橋の いた の うえ
    public const float GorgeY = -16f;       // たにそこ の みずめん
    public const float CliffTopY = -0.15f;  // りょうぎしの じめん

    // ---- 薄暮のフィヨルド（Web版と おなじ パレット）----
    public static readonly Color Night = H("0d1022");
    public static readonly Color Stone = H("1b2142");
    public static readonly Color Bone = H("efe7d2");
    public static readonly Color BoneDim = H("aca48f");
    public static readonly Color Ember = H("e8a33d");
    public static readonly Color Moss = H("79b36a");
    public static readonly Color Blood = H("c7444f");
    public static readonly Color Fjord = H("4d7fa8");

    public static readonly Color Wood = H("6b4a2c");
    public static readonly Color WoodDark = H("3a2614");
    public static readonly Color Rock = H("141a30");
    public static readonly Color RockLit = H("222a4a");
    public static readonly Color GrassTop = H("3f6b44");
    public static readonly Color Water = H("24455f");
    public static readonly Color TrollSkin = H("47553a");
    public static readonly Color TrollSkinDark = H("2d3726");
    public static readonly Color Hoof = H("2a2118");
    public static readonly Color Fleece = H("e6ddc6");
    public static readonly Color FleeceDim = H("bdb49c");

    public static Color H(string hex)
    {
        int r = System.Convert.ToInt32(hex.Substring(0, 2), 16);
        int g = System.Convert.ToInt32(hex.Substring(2, 2), 16);
        int b = System.Convert.ToInt32(hex.Substring(4, 2), 16);
        return new Color(r / 255f, g / 255f, b / 255f, 1f);
    }

    // ---------------- そざい ----------------
    // Standard だけを つかう。ビルドに かならず ふくまれる ため。
    // Unlit/Color の たぐいは だれも つかっていないと はぎとられ、Shader.Find が null を かえす。
    static readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();
    static Shader _std;

    static Shader Std => _std != null ? _std : (_std = Shader.Find("Standard"));

    public static Material Mat(Color c, float smooth = 0.06f, float metal = 0f)
    {
        string key = "s" + ColorUtility.ToHtmlStringRGB(c) + smooth.ToString("F2") + metal.ToString("F2");
        if (_mats.TryGetValue(key, out var m)) return m;
        m = new Material(Std) { name = key };
        m.SetColor("_Color", c);
        m.SetFloat("_Glossiness", smooth);
        m.SetFloat("_Metallic", metal);
        _mats[key] = m;
        return m;
    }

    public static Material Emissive(Color c, float power = 2.2f)
    {
        string key = "e" + ColorUtility.ToHtmlStringRGB(c) + power.ToString("F1");
        if (_mats.TryGetValue(key, out var m)) return m;
        m = new Material(Std) { name = key };
        m.SetColor("_Color", c);
        m.SetFloat("_Glossiness", 0.2f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c * power);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        _mats[key] = m;
        return m;
    }

    /// <summary>ひかりを うけずに その色で 見える もの（ゆうひ・ほし）。</summary>
    public static Material Glow(Color c, float power = 1.4f)
    {
        string key = "g" + ColorUtility.ToHtmlStringRGB(c) + power.ToString("F1");
        if (_mats.TryGetValue(key, out var m)) return m;
        m = new Material(Std) { name = key };
        m.SetColor("_Color", Color.black);
        m.SetFloat("_Glossiness", 0f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c * power);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        _mats[key] = m;
        return m;
    }

    // ---------------- Blender の マテリアル名 → パレット ----------------
    /// <summary>
    /// Blender は マテリアルの「名まえ」だけを はこぶ。じっさいの 色は ここで つける。
    /// 色の でどころを この ファイル 一つに たもつ ため。
    /// </summary>
    public static Material Palette(string name)
    {
        if (string.IsNullOrEmpty(name)) return Mat(Bone);
        int cut = name.IndexOf(" (");                 // Unity が つける じょうよ を おとす
        if (cut > 0) name = name.Substring(0, cut);

        switch (name)
        {
            case "M_Fleece": return Mat(Fleece, 0.05f);
            case "M_FleeceDim": return Mat(FleeceDim, 0.05f);
            case "M_Hoof": return Mat(Hoof, 0.22f);
            case "M_Horn": return Mat(H("cfc3a4"), 0.3f);
            case "M_Eye": return Mat(H("15120c"), 0.6f);
            case "M_TrollSkin": return Mat(TrollSkin, 0.05f);
            case "M_TrollSkinDark": return Mat(TrollSkinDark, 0.05f);
            case "M_Moss": return Mat(H("5f7a43"), 0.02f);
            case "M_Saucer": return Mat(Bone, 0.5f);
            case "M_Pupil": return Mat(H("1a1408"), 0.7f);
            case "M_Iron": return Mat(H("4a4a52"), 0.5f, 0.7f);
            case "M_Nail": return Mat(H("c9bda0"), 0.4f);
            case "M_Wood": return Mat(Wood, 0.04f);
            case "M_WoodDark": return Mat(WoodDark, 0.05f);
            case "M_Rock": return Mat(Rock, 0.02f);
            case "M_RockLit": return Mat(RockLit, 0.03f);
            case "M_Grass": return Mat(GrassTop, 0.03f);
            case "M_GrassLit": return Mat(H("57894f"), 0.03f);
            case "M_Pier": return Mat(H("1d2440"), 0.03f);
            default: return Mat(Bone);
        }
    }

    /// <summary>よみこんだ モデル の いろを、まとめて パレットに そろえる。</summary>
    public static void ApplyPalette(GameObject root)
    {
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            var src = r.sharedMaterials;
            var dst = new Material[src.Length];
            for (int i = 0; i < src.Length; i++)
                dst[i] = Palette(src[i] != null ? src[i].name : null);
            r.sharedMaterials = dst;
        }
    }

    /// <summary>なまえで こを さがす（ふかさ ゆうせん）。</summary>
    public static Transform Find(Transform root, string name)
    {
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var hit = Find(root.GetChild(i), name);
            if (hit != null) return hit;
        }
        return null;
    }

    // ---------------- かたち ----------------
    /// <summary>あたりはんていを もたない プリミティブを ひとつ おく。</summary>
    public static GameObject Prim(PrimitiveType type, Transform parent, string name,
                                  Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        var col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    public static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
        => Prim(PrimitiveType.Cube, parent, name, pos, scale, mat, euler);

    public static GameObject Ball(Transform parent, string name, Vector3 pos, float d, Material mat)
        => Prim(PrimitiveType.Sphere, parent, name, pos, Vector3.one * d, mat);

    public static GameObject Node(Transform parent, string name, Vector3 pos = default)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        return go;
    }

    /// <summary>すきな メッシュを もつ オブジェクトを おく。</summary>
    public static GameObject WithMesh(Transform parent, string name, Mesh mesh, Material mat,
                                      Vector3 pos = default, Vector3 euler = default, Vector3 scale = default)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = scale == default ? Vector3.one : scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    // ---------------- テクスチャ ----------------
    /// <summary>たにがわの ながれ。よこじまを ずらして ながす ための もよう。</summary>
    public static Texture2D RiverPattern()
    {
        const int w = 64, h = 64;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        var rs = new System.Random(7);
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float wave = Mathf.Sin((x / (float)w) * Mathf.PI * 4f + Mathf.Sin(y * 0.35f) * 1.6f);
                float f = Mathf.Clamp01(0.5f + wave * 0.5f);
                f = f > 0.82f ? 1f : 0.12f + f * 0.25f;
                f += (float)rs.NextDouble() * 0.05f;
                Color c = Color.Lerp(Water, Bone, Mathf.Clamp01(f) * 0.26f);
                px[y * w + x] = c;
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }

    /// <summary>UI の わくに つかう、1px の たてよこ しろわく。</summary>
    public static Sprite FrameSprite(Color fill, Color border, int thickness = 3)
    {
        const int s = 32;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var px = new Color32[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
                px[y * s + x] = (x < thickness || y < thickness || x >= s - thickness || y >= s - thickness) ? border : fill;
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0,
                             SpriteMeshType.FullRect, new Vector4(thickness + 1, thickness + 1, thickness + 1, thickness + 1));
    }

    public static Sprite SolidSprite(Color c)
    {
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var px = new Color32[16];
        for (int i = 0; i < 16; i++) px[i] = c;
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
    }

    // ---------------- こまごま ----------------
    public static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
    public static float EaseInOut(float t) => t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;

    public static void SetLayerAll(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform t in go.transform) SetLayerAll(t.gameObject, layer);
    }
}
