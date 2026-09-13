using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public struct Choice
{
    public string Label, Sub;
    public bool Locked;
    public Choice(string label, string sub = null, bool locked = false)
    { Label = label; Sub = sub; Locked = locked; }
}

public enum PopKind { Normal, Crit, Weak, Talk }

/// <summary>
/// メッセージまど・コマンドまど・HUD・まく。すべて コードから くみたてる。
/// もじは OS の フォントを その場で とりこむ ので、フォントアセットを もたない。
/// </summary>
public class GameUI : MonoBehaviour
{
    // ---- しょたい ----
    static Font _gothic, _mincho;
    public static Font Gothic => _gothic != null ? _gothic : (_gothic = Font.CreateDynamicFontFromOSFont(
        new[] { "Yu Gothic UI", "Yu Gothic", "Meiryo", "MS Gothic", "Noto Sans CJK JP", "Arial" }, 42));
    public static Font Mincho => _mincho != null ? _mincho : (_mincho = Font.CreateDynamicFontFromOSFont(
        new[] { "Yu Mincho", "YuMincho", "MS Mincho", "Hiragino Mincho ProN", "Noto Serif CJK JP", "Georgia" }, 48));

    // ---- ぶひん ----
    Canvas _canvas;
    RectTransform _canvasRect;
    Text _who, _body, _next;
    Image _msgPanel;
    RectTransform _cmdRoot;
    CanvasGroup _veil;
    Image _veilImage;
    RectTransform _veilCol;
    Text _foeName, _foeVal, _heroName, _heroVal, _combo, _comboLabel;
    Image _foeFill, _heroFill, _talkFill;
    GameObject _foeHud, _heroHud, _talkRow, _comboRoot;
    Text _soundLabel;
    GameObject _topBar;

    readonly List<RowRef> _rows = new List<RowRef>();
    class RowRef { public Image Bg; public Text Cursor, Label, Sub; public bool Locked; }

    enum Mode { Idle, Message, Choice }
    Mode _mode = Mode.Idle;
    bool _typing, _skip, _waitAdvance;
    int _index;
    int _picked = -1;

    public int Picked => _picked;
    public CameraRig Rig;

    // ================= くみたて =================
    public static GameUI Create(Transform parent)
    {
        var go = Ggd.Node(parent, "UI");
        var ui = go.AddComponent<GameUI>();
        ui.BuildCanvas(go.transform);
        return ui;
    }

    void BuildCanvas(Transform parent)
    {
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var es = Ggd.Node(parent, "EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        var canvasGo = Ggd.Node(parent, "Canvas");
        _canvas = canvasGo.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600f, 900f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        _canvasRect = canvasGo.GetComponent<RectTransform>();

        BuildTopBar(_canvasRect);
        BuildHud(_canvasRect);
        BuildMessage(_canvasRect);
        BuildVeil(_canvasRect);
    }

    // ---- ちいさな ヘルパ ----
    static RectTransform Rect(Transform parent, string name,
                              Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
        return rt;
    }

    static Image Panel(Transform parent, string name, Color c,
                       Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        var rt = Rect(parent, name, anchorMin, anchorMax, offsetMin, offsetMax);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = Ggd.SolidSprite(Color.white);
        img.color = c;
        return img;
    }

    static Text Label(Transform parent, string name, string text, int size, Color c,
                      TextAnchor anchor, Font font = null, bool stretch = true)
    {
        var rt = stretch
            ? Rect(parent, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero)
            : Rect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font != null ? font : Gothic;
        t.fontSize = size;
        t.color = c;
        t.alignment = anchor;
        t.text = text;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.supportRichText = false;
        t.raycastTarget = false;
        return t;
    }

    // ---- うえの バー ----
    void BuildTopBar(Transform parent)
    {
        var bar = Rect(parent, "TopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -50f), new Vector2(-24f, -12f));
        _topBar = bar.gameObject;
        var title = Label(bar, "Title", "三びきのやぎの がらがらどん", 20, Ggd.BoneDim, TextAnchor.MiddleLeft);
        title.raycastTarget = false;

        _soundLabel = MakeSmallButton(bar, "SoundBtn", "おと ON", -240f, () =>
        {
            bool m = !Chiptune.I.Muted;
            Chiptune.I.SetMuted(m);
            _soundLabel.text = m ? "おと OFF" : "おと ON";
        });
        MakeSmallButton(bar, "ResetBtn", "さいしょから", -110f, () =>
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        });
    }

    Text MakeSmallButton(Transform parent, string name, string text, float right, UnityEngine.Events.UnityAction act)
    {
        var rt = Rect(parent, name, new Vector2(1f, 0f), new Vector2(1f, 1f),
                      new Vector2(right, 4f), new Vector2(right + 120f, -4f));
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = Ggd.FrameSprite(new Color(0f, 0f, 0f, 0f), Ggd.BoneDim, 2);
        img.type = Image.Type.Sliced;
        img.color = Ggd.BoneDim;
        var btn = rt.gameObject.AddComponent<Button>();
        btn.onClick.AddListener(act);
        return Label(rt, "Label", text, 17, Ggd.BoneDim, TextAnchor.MiddleCenter);
    }

    // ---- HUD ----
    void BuildHud(Transform parent)
    {
        // てき（トロル）
        var foe = Panel(parent, "FoeHud", new Color(0.05f, 0.06f, 0.13f, 0.86f),
                        new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-360f, -160f), new Vector2(-24f, -70f));
        foe.sprite = Ggd.FrameSprite(new Color(0.05f, 0.06f, 0.13f, 0.88f), Ggd.Bone, 3);
        foe.type = Image.Type.Sliced;
        foe.color = Color.white;
        _foeHud = foe.gameObject;
        _foeName = Label(foe.transform, "Name", "トロル", 22, Ggd.Bone, TextAnchor.UpperLeft);
        _foeName.rectTransform.offsetMin = new Vector2(14f, 0f);
        _foeName.rectTransform.offsetMax = new Vector2(-14f, -10f);
        _foeVal = Label(foe.transform, "Val", "0 / 0", 18, Ggd.BoneDim, TextAnchor.UpperRight);
        _foeVal.rectTransform.offsetMin = new Vector2(14f, 0f);
        _foeVal.rectTransform.offsetMax = new Vector2(-14f, -12f);
        _foeFill = MakeBar(foe.transform, "Bar", Ggd.Blood, -58f);
        _foeHud.SetActive(false);

        // やぎ。がめんの したはんぶん は しばい に あけて おきたい ので、
        // トロルと 左右 ついに なる ように ひだり うえ へ。
        var hero = Panel(parent, "HeroHud", Color.white,
                         new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -190f), new Vector2(384f, -70f));
        hero.sprite = Ggd.FrameSprite(new Color(0.05f, 0.06f, 0.13f, 0.88f), Ggd.Bone, 3);
        hero.type = Image.Type.Sliced;
        _heroHud = hero.gameObject;
        _heroName = Label(hero.transform, "Name", "やぎ", 22, Ggd.Bone, TextAnchor.UpperLeft);
        _heroName.rectTransform.offsetMin = new Vector2(14f, 0f);
        _heroName.rectTransform.offsetMax = new Vector2(-14f, -10f);
        _heroVal = Label(hero.transform, "Val", "0 / 0", 18, Ggd.BoneDim, TextAnchor.UpperRight);
        _heroVal.rectTransform.offsetMin = new Vector2(14f, 0f);
        _heroVal.rectTransform.offsetMax = new Vector2(-14f, -12f);
        _heroFill = MakeBar(hero.transform, "Bar", Ggd.Moss, -50f);

        var talk = Rect(hero.transform, "TalkRow", new Vector2(0f, 1f), new Vector2(1f, 1f),
                        new Vector2(14f, -118f), new Vector2(-14f, -70f));
        _talkRow = talk.gameObject;
        Label(talk, "Lbl", "せっとく", 15, Ggd.BoneDim, TextAnchor.UpperLeft);
        _talkFill = MakeBar(talk, "Bar", Ggd.Fjord, -26f, 0f);
        _talkRow.SetActive(false);
        _heroHud.SetActive(false);

        // コンボ
        var combo = Rect(parent, "Combo", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                         new Vector2(-420f, 40f), new Vector2(-40f, 220f));
        _comboRoot = combo.gameObject;
        _combo = Label(combo, "Num", "0", 96, Ggd.Ember, TextAnchor.LowerRight);
        _comboLabel = Label(combo, "Lbl", "C O M B O", 20, Ggd.Bone, TextAnchor.LowerRight);
        _comboLabel.rectTransform.offsetMin = new Vector2(0f, -34f);
        _comboRoot.SetActive(false);
    }

    Image MakeBar(Transform parent, string name, Color c, float top, float pad = 14f)
    {
        var back = Panel(parent, name, new Color(0.02f, 0.02f, 0.06f, 1f),
                         new Vector2(0f, 1f), new Vector2(1f, 1f),
                         new Vector2(pad, top - 16f), new Vector2(-pad, top));
        var fillRt = Rect(back.transform, "Fill", Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));
        var fill = fillRt.gameObject.AddComponent<Image>();
        fill.sprite = Ggd.SolidSprite(Color.white);
        fill.color = c;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillAmount = 1f;
        fill.raycastTarget = false;
        return fill;
    }

    // ---- メッセージ と コマンド ----
    void BuildMessage(Transform parent)
    {
        _msgPanel = Panel(parent, "MsgPanel", Color.white,
                          new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 24f), new Vector2(-24f, 194f));
        _msgPanel.sprite = Ggd.FrameSprite(Ggd.Stone, Ggd.Bone, 3);
        _msgPanel.type = Image.Type.Sliced;
        var btn = _msgPanel.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() => { if (_mode != Mode.Choice) Confirm(); });

        _who = Label(_msgPanel.transform, "Who", "", 17, Ggd.Ember, TextAnchor.UpperLeft);
        _who.rectTransform.offsetMin = new Vector2(22f, 0f);
        _who.rectTransform.offsetMax = new Vector2(-22f, -12f);

        _body = Label(_msgPanel.transform, "Body", "", 26, Ggd.Bone, TextAnchor.UpperLeft);
        _body.rectTransform.offsetMin = new Vector2(22f, 14f);
        _body.rectTransform.offsetMax = new Vector2(-22f, -42f);
        _body.lineSpacing = 1.25f;

        _next = Label(_msgPanel.transform, "Next", "▼", 22, Ggd.Ember, TextAnchor.LowerRight);
        _next.rectTransform.offsetMin = new Vector2(0f, 8f);
        _next.rectTransform.offsetMax = new Vector2(-18f, 0f);
        _next.enabled = false;

        // コマンドまどは、メッセージまどの まうえに かさねる。
        // よこはばは おさえる —— ぜんぷく に すると、こうもくと わきの ちいさな
        // しるしが はなれすぎて、ひとつの まとまりに 見えなく なる。
        _cmdRoot = Rect(parent, "CmdWindow", new Vector2(0f, 0f), new Vector2(0f, 0f),
                        new Vector2(24f, 200f), new Vector2(784f, 200f));
        var cmdImg = _cmdRoot.gameObject.AddComponent<Image>();
        cmdImg.sprite = Ggd.FrameSprite(Ggd.H("252c58"), Ggd.Bone, 3);
        cmdImg.type = Image.Type.Sliced;
        var vlg = _cmdRoot.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(6, 6, 6, 6);
        vlg.spacing = 2f;
        vlg.childControlWidth = true; vlg.childForceExpandWidth = true;
        vlg.childControlHeight = true; vlg.childForceExpandHeight = false;
        var fit = _cmdRoot.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        _cmdRoot.pivot = new Vector2(0.5f, 0f);
        _cmdRoot.gameObject.SetActive(false);
    }

    // ---- まく ----
    void BuildVeil(Transform parent)
    {
        var img = Panel(parent, "Veil", Ggd.H("05060f"), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        img.raycastTarget = true;
        _veilImage = img;
        _veil = img.gameObject.AddComponent<CanvasGroup>();
        _veil.alpha = 0f;
        _veil.blocksRaycasts = false;

        // したの コマンドまど（たかさ 200〜）を よけて、すこし うえに よせる。
        _veilCol = Rect(img.transform, "Column", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        new Vector2(-460f, -230f), new Vector2(460f, 370f));
        var vlg = _veilCol.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 14f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true; vlg.childForceExpandWidth = true;
        vlg.childControlHeight = true; vlg.childForceExpandHeight = false;
        var fit = _veilCol.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    /// <summary>
    /// まくの こさ。タイトルは うすく はって うしろの はしを 見せ、
    /// しょうの とびらは まっくろに とじる。
    /// </summary>
    public void SetVeilTint(float alpha)
    {
        var c = Ggd.H("05060f");
        _veilImage.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(alpha));
    }

    void ClearVeil()
    {
        for (int i = _veilCol.childCount - 1; i >= 0; i--) Destroy(_veilCol.GetChild(i).gameObject);
    }

    Text VeilLine(string text, int size, Color c, Font font,
                  TextAnchor anchor = TextAnchor.MiddleCenter, float lineSpacing = 1.2f)
    {
        var go = new GameObject("Line", typeof(RectTransform));
        go.transform.SetParent(_veilCol, false);
        var t = go.AddComponent<Text>();
        t.font = font; t.fontSize = size; t.color = c; t.alignment = anchor; t.text = text;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.supportRichText = false;
        t.raycastTarget = false;
        t.lineSpacing = lineSpacing;
        return t;
    }

    // ================= にゅうりょく =================
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.RightArrow)) Move(1);
        else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.LeftArrow)) Move(-1);

        if (Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)) Confirm();

        if (_next.enabled) _next.color = new Color(Ggd.Ember.r, Ggd.Ember.g, Ggd.Ember.b,
                                                   Mathf.Repeat(Time.time, 0.9f) < 0.45f ? 1f : 0.15f);
    }

    void Move(int d)
    {
        if (_mode != Mode.Choice || _rows.Count == 0) return;
        int i = _index;
        for (int n = 0; n < _rows.Count; n++)
        {
            i = (i + d + _rows.Count) % _rows.Count;
            if (!_rows[i].Locked) { _index = i; PaintRows(); Chiptune.I.Cursor(); return; }
        }
    }

    void Confirm()
    {
        if (_mode == Mode.Choice) { Pick(_index); return; }
        if (_typing) { _skip = true; return; }
        if (_waitAdvance) _waitAdvance = false;
    }

    void Pick(int i)
    {
        if (_mode != Mode.Choice || i < 0 || i >= _rows.Count) return;
        if (_rows[i].Locked) { Chiptune.I.Denied(); return; }
        Chiptune.I.Confirm();
        _picked = i;
        _mode = Mode.Idle;
        _cmdRoot.gameObject.SetActive(false);
    }

    void PaintRows()
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            var r = _rows[i];
            bool sel = i == _index && !r.Locked;
            r.Bg.color = sel ? Ggd.Fjord : new Color(1f, 1f, 1f, 0f);
            r.Cursor.color = sel ? Ggd.H("08101c") : new Color(0f, 0f, 0f, 0f);
            r.Label.color = r.Locked ? Ggd.H("66625a") : (sel ? Ggd.H("08101c") : Ggd.Bone);
            if (r.Sub != null) r.Sub.color = sel ? Ggd.H("0b1a2b") : (r.Locked ? Ggd.H("55524b") : Ggd.BoneDim);
        }
    }

    // ================= こうかい API =================
    public IEnumerator Say(string who, string text)
    {
        _mode = Mode.Message;
        _who.text = who ?? "";
        yield return TypeOut(text);
        _next.enabled = true;
        _waitAdvance = true;
        while (_waitAdvance) yield return null;
        _next.enabled = false;
        _mode = Mode.Idle;
    }

    public IEnumerator Tell(string text, float hold = 0.62f, string who = null)
    {
        _mode = Mode.Message;
        _who.text = who ?? "";
        yield return TypeOut(text);
        yield return new WaitForSeconds(hold);
        _mode = Mode.Idle;
    }

    public void SetText(string who, string text)
    {
        _who.text = who ?? "";
        _body.text = text ?? "";
    }

    IEnumerator TypeOut(string text)
    {
        _typing = true; _skip = false;
        _body.text = "";
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < text.Length; i++)
        {
            if (_skip) { _body.text = text; break; }
            sb.Append(text[i]);
            _body.text = sb.ToString();
            if (i % 2 == 0 && text[i] != '\n' && text[i] != '　') Chiptune.I.Typing();
            yield return new WaitForSeconds(0.017f);
        }
        _body.text = text;
        _typing = false;
    }

    public IEnumerator Choose(params Choice[] options)
    {
        BuildRows(options);
        _picked = -1;
        _mode = Mode.Choice;
        while (_picked < 0) yield return null;
    }

    void BuildRows(Choice[] options)
    {
        for (int i = _cmdRoot.childCount - 1; i >= 0; i--) Destroy(_cmdRoot.GetChild(i).gameObject);
        _rows.Clear();

        for (int i = 0; i < options.Length; i++)
        {
            var opt = options[i];
            var rowGo = new GameObject("Row" + i, typeof(RectTransform));
            rowGo.transform.SetParent(_cmdRoot, false);
            var bg = rowGo.AddComponent<Image>();
            bg.sprite = Ggd.SolidSprite(Color.white);
            bg.color = new Color(1f, 1f, 1f, 0f);
            var le = rowGo.AddComponent<LayoutElement>();
            le.preferredHeight = 46f;

            var cursor = Label(rowGo.transform, "Cursor", "▶", 22, Ggd.Ember, TextAnchor.MiddleLeft);
            cursor.rectTransform.offsetMin = new Vector2(16f, 0f);
            cursor.rectTransform.offsetMax = new Vector2(-16f, 0f);

            var label = Label(rowGo.transform, "Label", opt.Label, 24, Ggd.Bone, TextAnchor.MiddleLeft);
            label.rectTransform.offsetMin = new Vector2(52f, 0f);
            label.rectTransform.offsetMax = new Vector2(-260f, 0f);

            Text sub = null;
            if (!string.IsNullOrEmpty(opt.Sub))
            {
                sub = Label(rowGo.transform, "Sub", opt.Sub, 17, Ggd.BoneDim, TextAnchor.MiddleRight);
                sub.rectTransform.offsetMin = new Vector2(0f, 0f);
                sub.rectTransform.offsetMax = new Vector2(-18f, 0f);
            }

            int captured = i;
            var btn = rowGo.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => Pick(captured));
            var trig = rowGo.AddComponent<EventTrigger>();
            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            entry.callback.AddListener(_ =>
            {
                if (_mode == Mode.Choice && !_rows[captured].Locked && _index != captured)
                { _index = captured; PaintRows(); Chiptune.I.Cursor(); }
            });
            trig.triggers.Add(entry);

            _rows.Add(new RowRef { Bg = bg, Cursor = cursor, Label = label, Sub = sub, Locked = opt.Locked });
        }

        _index = 0;
        for (int i = 0; i < _rows.Count; i++) if (!_rows[i].Locked) { _index = i; break; }
        _cmdRoot.gameObject.SetActive(true);
        PaintRows();
    }

    // ---- HUD そうさ ----
    public void ShowHud(bool on)
    {
        _foeHud.SetActive(on);
        _heroHud.SetActive(on);
    }

    public void SetFoe(string name, int hp, int max)
    {
        _foeName.text = name;
        _foeVal.text = Mathf.Max(0, hp) + " / " + max;
        _foeFill.fillAmount = max > 0 ? Mathf.Clamp01(hp / (float)max) : 0f;
    }

    public void SetHero(string name, int hp, int max)
    {
        _heroName.text = name;
        _heroVal.text = Mathf.Max(0, hp) + " / " + max;
        _heroFill.fillAmount = max > 0 ? Mathf.Clamp01(hp / (float)max) : 0f;
    }

    public void SetTalk(int v, int max)
    {
        _talkRow.SetActive(max > 0);
        if (max > 0) _talkFill.fillAmount = Mathf.Clamp01(v / (float)max);
    }

    public void SetCombo(int n)
    {
        if (n < 0) { _comboRoot.SetActive(false); return; }
        _comboRoot.SetActive(true);
        _combo.text = n.ToString();
        StartCoroutine(ComboBump());
    }

    IEnumerator ComboBump()
    {
        var rt = _combo.rectTransform;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.22f;
            float s = Mathf.Lerp(1.45f, 1f, Ggd.EaseOut(Mathf.Clamp01(t)));
            rt.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        rt.localScale = Vector3.one;
    }

    // ---- ダメージの かず ----
    public void Popup(Vector3 worldPos, string text, PopKind kind = PopKind.Normal)
    {
        if (Rig == null) return;
        Vector3 sp = Rig.Cam.WorldToScreenPoint(worldPos);
        if (sp.z < 0f) return;
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, sp, null, out local);

        int size; Color col;
        switch (kind)
        {
            case PopKind.Crit: size = 74; col = Ggd.Ember; break;
            case PopKind.Weak: size = 30; col = Ggd.BoneDim; break;
            case PopKind.Talk: size = 36; col = Ggd.Fjord; break;
            default: size = 48; col = Ggd.Bone; break;
        }

        var rt = Rect(_canvasRect, "Pop", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                      new Vector2(-120f, -40f), new Vector2(120f, 40f));
        rt.anchoredPosition = local;
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Gothic; t.fontSize = size; t.color = col;
        t.alignment = TextAnchor.MiddleCenter; t.text = text;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        StartCoroutine(FloatPop(rt, t));
    }

    /// <summary>
    /// はしの きしむ おと。やぎが 大きく なるほど おおきく なる ——
    /// カタコト → ガタゴト → ガッタン ゴットン。この はなしの しかけ そのもの。
    /// </summary>
    public void Onomato(Vector3 worldPos, string text, int size)
    {
        if (Rig == null) return;
        Vector3 sp = Rig.Cam.WorldToScreenPoint(worldPos);
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, sp, null, out local);

        var rt = Rect(_canvasRect, "Onomato", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                      new Vector2(-560f, -70f), new Vector2(560f, 70f));
        rt.anchoredPosition = local;
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Mincho; t.fontSize = size; t.color = Ggd.Bone;
        t.alignment = TextAnchor.MiddleCenter; t.text = text;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;

        var shadow = rt.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.02f, 0.02f, 0.06f, 0.9f);
        shadow.effectDistance = new Vector2(4f, -4f);

        StartCoroutine(FloatOnomato(rt, t));
    }

    IEnumerator FloatOnomato(RectTransform rt, Text t)
    {
        Vector2 from = rt.anchoredPosition;
        float e = 0f;
        while (e < 1f)
        {
            e += Time.deltaTime / 2f;
            float k = Mathf.Clamp01(e);
            rt.anchoredPosition = from + new Vector2(0f, k * 44f);
            float a = k < 0.18f ? k / 0.18f : (k > 0.72f ? 1f - (k - 0.72f) / 0.28f : 1f);
            float s = k < 0.18f ? Mathf.Lerp(0.85f, 1f, k / 0.18f) : 1f;
            rt.localScale = new Vector3(s, s, 1f);
            t.color = new Color(Ggd.Bone.r, Ggd.Bone.g, Ggd.Bone.b, a);
            yield return null;
        }
        Destroy(rt.gameObject);
    }

    IEnumerator FloatPop(RectTransform rt, Text t)
    {
        Vector2 from = rt.anchoredPosition;
        float dur = 0.85f, e = 0f;
        Color c0 = t.color;
        while (e < 1f)
        {
            e += Time.deltaTime / dur;
            float k = Mathf.Clamp01(e);
            rt.anchoredPosition = from + new Vector2(0f, Ggd.EaseOut(k) * 110f);
            float s = k < 0.2f ? Mathf.Lerp(0.6f, 1.15f, k / 0.2f) : Mathf.Lerp(1.15f, 1f, (k - 0.2f) / 0.8f);
            rt.localScale = new Vector3(s, s, 1f);
            t.color = new Color(c0.r, c0.g, c0.b, k > 0.6f ? 1f - (k - 0.6f) / 0.4f : 1f);
            yield return null;
        }
        Destroy(rt.gameObject);
    }

    // ---- まく ----
    public IEnumerator VeilOn(float dur = 0.55f)
    {
        _veil.blocksRaycasts = true;
        yield return Actor.Tween(dur, t => _veil.alpha = t);
        _veil.alpha = 1f;
    }

    public IEnumerator VeilOff(float dur = 0.6f)
    {
        yield return Actor.Tween(dur, t => _veil.alpha = 1f - t);
        _veil.alpha = 0f;
        _veil.blocksRaycasts = false;
    }

    public IEnumerator Card(string eyebrow, string title, string sub = null, float hold = 2f)
    {
        ClearVeil();
        VeilLine(eyebrow, 20, Ggd.Ember, Gothic);
        VeilLine(title, 56, Ggd.Bone, Mincho);
        VeilLine("──　──　──", 18, Ggd.H("3a4066"), Gothic);
        if (!string.IsNullOrEmpty(sub)) VeilLine(sub, 20, Ggd.BoneDim, Gothic);
        yield return VeilOn();
        yield return new WaitForSeconds(hold);
    }

    /// <summary>ろくが（デモ）よう。きろくの かずでは なく、うたい文句を そえる。</summary>
    public void BuildPromoTitle(string tagline)
    {
        ClearVeil();
        VeilLine("ノルウェーの むかしばなし", 20, Ggd.Ember, Gothic);
        VeilLine("三びきのやぎの\nがらがらどん", 58, Ggd.Bone, Mincho, TextAnchor.MiddleCenter, 1.1f);
        VeilLine("──　──　──", 18, Ggd.H("5b6490"), Gothic);
        VeilLine(tagline, 20, Ggd.BoneDim, Gothic);
    }

    /// <summary>まくの なかみ だけを からに する（まっくろな ばめん てんかん よう）。</summary>
    public void ClearVeilContent() { ClearVeil(); }

    /// <summary>うえの バー（おと ON／さいしょから）の だしいれ。ろくがちゅうは しまう。</summary>
    public void ShowChrome(bool on) { if (_topBar != null) _topBar.SetActive(on); }

    public void BuildTitleScreen(int found, int total)
    {
        ClearVeil();
        VeilLine("ノルウェーの むかしばなし", 20, Ggd.Ember, Gothic);
        VeilLine("三びきのやぎの\nがらがらどん", 58, Ggd.Bone, Mincho, TextAnchor.MiddleCenter, 1.1f);
        VeilLine("──　──　──", 18, Ggd.H("5b6490"), Gothic);
        VeilLine("たにがわの はしを わたる ものがたり", 20, Ggd.BoneDim, Gothic);
        VeilLine("エンディング " + found + " / " + total, 20, Ggd.Ember, Gothic);
    }

    public void BuildEndingScreen(string no, string name, string[] body, string[] stats, string footer)
    {
        ClearVeil();
        VeilLine("エンディング " + no, 20, Ggd.Ember, Gothic);
        VeilLine(name, 48, Ggd.Bone, Mincho, TextAnchor.MiddleCenter, 1.1f);
        VeilLine("──　──　──", 18, Ggd.H("5b6490"), Gothic);
        VeilLine(string.Join("\n\n", body), 21, Ggd.Bone, Mincho, TextAnchor.UpperLeft, 1.7f);
        VeilLine(string.Join("　　", stats), 17, Ggd.BoneDim, Gothic);
        VeilLine(footer, 18, Ggd.Ember, Gothic);
    }

    public void BuildGalleryScreen(string[] lines)
    {
        ClearVeil();
        VeilLine("ENDING LIST", 20, Ggd.Ember, Gothic);
        VeilLine("むすびの ろくつう", 44, Ggd.Bone, Mincho, TextAnchor.MiddleCenter, 1.1f);
        VeilLine("──　──　──", 18, Ggd.H("5b6490"), Gothic);
        VeilLine(string.Join("\n", lines), 24, Ggd.Bone, Gothic, TextAnchor.UpperLeft, 1.6f);
    }

    /// <summary>まっしろな フラッシュ。とどめの しゅんかん に。</summary>
    public void Flash(float dur = 0.4f)
    {
        var img = Panel(_canvasRect, "Flash", Ggd.Bone, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        img.raycastTarget = false;
        StartCoroutine(FlashRoutine(img, dur));
    }

    IEnumerator FlashRoutine(Image img, float dur)
    {
        yield return Actor.Tween(dur, t => img.color = new Color(Ggd.Bone.r, Ggd.Bone.g, Ggd.Bone.b, 0.95f * (1f - t)));
        Destroy(img.gameObject);
    }
}
