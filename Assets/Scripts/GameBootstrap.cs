using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ものがたりの すすめやく。
/// シーンには なにも おかない —— カメラも、ひかりも、はしも、やぎも、ここから くみあげる。
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    public GameUI Ui;
    public CameraRig Rig;
    public World World;
    public Actor Hero;
    public Actor Troll;
    public Flags F = new Flags();

    Actor _goat1, _goat2, _goat3;
    readonly List<Actor> _onMeadow = new List<Actor>();
    BattleSystem _battle;
    Coroutine _titlePan;

    const float StartX = -11.5f;    // にしぎしの スタート
    const float BattleX = -2.4f;    // はしの うえ、トロルと むきあう ところ
    const float TrollX = 1.9f;
    const float MeadowX = 12.5f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch()
    {
        if (FindAnyObjectByType<GameBootstrap>() != null) return;

        // シーンに なにが おいてあっても、まっさらな じょうたいから はじめる。
        foreach (var c in FindObjectsByType<Camera>(FindObjectsInactive.Include)) Destroy(c.gameObject);
        foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include)) Destroy(l.gameObject);

        var go = new GameObject("GaraGaraDon");
        go.AddComponent<GameBootstrap>();
    }

    void Awake()
    {
        Application.targetFrameRate = 60;
        QualitySettings.shadowDistance = 60f;

        Chiptune.Create(transform);
        Rig = CameraRig.Create(transform);
        World = WorldBuilder.Build(transform);
        Ui = GameUI.Create(transform);
        Ui.Rig = Rig;

        var cast = Ggd.Node(transform, "Cast");
        // 三びき とも おなじ けなみ。ちがうのは 大きさ だけ —— それが この はなしの かなめ。
        _goat1 = ActorBuilder.Goat(cast.transform, "Goat1", 0.50f);
        _goat2 = ActorBuilder.Goat(cast.transform, "Goat2", 0.85f);
        _goat3 = ActorBuilder.Goat(cast.transform, "Goat3", 2.00f);
        Troll = ActorBuilder.Troll(cast.transform, "Troll");

        _goat1.gameObject.SetActive(false);
        _goat2.gameObject.SetActive(false);
        _goat3.gameObject.SetActive(false);
        Troll.gameObject.SetActive(false);

        _battle = new BattleSystem(this);
    }

    /// <summary>ダイジェスト（DemoReel）から やぎを つかむ ための くち。</summary>
    public Actor GoatOf(int index) => index == 0 ? _goat1 : index == 1 ? _goat2 : _goat3;

    /// <summary>-ggddemo &lt;ゆきさき&gt; が ついていたら、20びょうの ダイジェストを ろくがする。</summary>
    static string DemoDir()
    {
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "-ggddemo") return args[i + 1];
        return null;
    }

    IEnumerator Start()
    {
        string demo = DemoDir();
        if (demo != null)
        {
            Rig.CutTo(CameraRig.EstablishPos, CameraRig.EstablishLook);
            yield return new DemoReel(this).Run(demo);
            Application.Quit();
            yield break;
        }

        Rig.CutTo(CameraRig.EstablishPos, CameraRig.EstablishLook);
        yield return Ui.VeilOn(0.01f);

        while (true)
        {
            yield return TitleScreen();
            int pick = Ui.Picked;

            if (pick == 1) { yield return Gallery(); continue; }

            ResetStage();
            F.Reset();

            if (pick == 2)
            {
                F.Refused = true;
                yield return RefusedPath();
            }
            else
            {
                yield return Story();
            }
        }
    }

    // ================= したごしらえ =================
    void ResetStage()
    {
        _onMeadow.Clear();
        foreach (var g in new[] { _goat1, _goat2, _goat3 })
        {
            g.gameObject.SetActive(false);
            g.transform.position = new Vector3(StartX, 0f, 0f);
            g.transform.localRotation = Quaternion.identity;
            g.FaceTo(1f);
        }
        Troll.gameObject.SetActive(false);
        Troll.transform.position = new Vector3(TrollX, 0f, 0f);
        Troll.transform.localRotation = Quaternion.identity;
        Troll.transform.localScale = Vector3.one;
        Troll.FaceTo(-1f);
        Ui.ShowHud(false);
        Ui.SetCombo(-1);
        Rig.SetFov(48f);
    }

    void PlaceOnMeadow(Actor goat)
    {
        int i = _onMeadow.Count;
        goat.transform.position = new Vector3(9.4f + i * 1.9f, 0f, 2.4f + i * 1.2f);
        goat.FaceTo(-1f);
        _onMeadow.Add(goat);
    }

    // ================= タイトル =================
    IEnumerator TitleScreen()
    {
        Chiptune.I.Bgm("field");
        Ui.ShowHud(false);
        Ui.SetCombo(-1);
        Ui.SetText("", "ノルウェーの むかしばなし「三びきのやぎの がらがらどん」より。");
        Ui.SetVeilTint(0.62f);
        Ui.BuildTitleScreen(Endings.Seen().Count, Endings.Order.Length);
        yield return Ui.VeilOn(0.5f);

        // タイトルの あいだ、カメラは ゆっくり はしを ながめている。
        Rig.CutTo(CameraRig.EstablishPos, CameraRig.EstablishLook);
        _titlePan = StartCoroutine(Rig.MoveTo(new Vector3(3.5f, 6.2f, -17f), new Vector3(2f, 1.4f, 2f), 26f));

        yield return Ui.Choose(
            new Choice("はしを わたる", "はじめから"),
            new Choice("エンディングを ながめる", "きろく"),
            new Choice("…やっぱり わたらない", "?"));

        if (_titlePan != null) { StopCoroutine(_titlePan); _titlePan = null; }
    }

    IEnumerator Gallery()
    {
        Ui.SetVeilTint(0.92f);
        Ui.BuildGalleryScreen(Endings.GalleryLines());
        yield return Ui.VeilOn(0.35f);
        yield return Ui.Choose(new Choice("もどる"));
    }

    // ================= わたらない みち =================
    IEnumerator RefusedPath()
    {
        yield return Ui.VeilOff();
        Chiptune.I.Bgm("field");
        Rig.CutTo(CameraRig.BridgePos, CameraRig.BridgeLook);

        _goat1.gameObject.SetActive(true); _goat1.transform.position = new Vector3(-9.5f, 0f, -0.6f);
        _goat2.gameObject.SetActive(true); _goat2.transform.position = new Vector3(-11f, 0f, 0.7f);
        _goat3.gameObject.SetActive(true); _goat3.transform.position = new Vector3(-12.8f, 0f, -0.3f);

        yield return Rig.MoveTo(new Vector3(-9f, 2.6f, -8f), new Vector3(-6f, 1f, 0f), 1.6f);
        yield return Ui.Say("ナレーション", "三びきの やぎは、はしの てまえで あしを とめた。");
        yield return Ui.Say("ナレーション", "たにそこから、なにか おおきな ものが いきを する おとが きこえる。");
        yield return ShowEnding("quiet");
    }

    // ================= ほんぺん =================
    IEnumerator Story()
    {
        yield return Ui.VeilOff();
        Chiptune.I.Bgm("field");
        Rig.CutTo(CameraRig.EstablishPos, CameraRig.EstablishLook);

        yield return Ui.Say("ナレーション", "むかし、三びきの やぎが いた。\n名まえは 三びきとも「がらがらどん」と いった。");
        yield return Ui.Say("ナレーション", "やまの おくの おかには、あまくて みずみずしい くさが しげっている。\nそこで ふとろうと、やぎたちは たびに でた。");
        yield return Ui.Say("ナレーション", "だが、おかへ いくには たにがわに かかる はしを わたらねば ならない。\nはしの したには、トロルが すんでいる。");

        // ---------------- だい一しょう ----------------
        Ui.SetVeilTint(1f);
        yield return Ui.Card("だい 一 しょう", "いちばん ちいさな やぎ", "はしを わたる じゅんばんが きた");
        Hero = _goat1;
        Hero.gameObject.SetActive(true);
        Hero.transform.position = new Vector3(StartX, 0f, 0f);
        Rig.CutTo(CameraRig.BridgePos, CameraRig.BridgeLook);
        yield return Ui.VeilOff();

        yield return Ui.Choose(
            new Choice("そっと しのびあしで わたる"),
            new Choice("いきおいよく かけぬける"));
        bool sneak = Ui.Picked == 0;

        if (sneak)
        {
            Ui.Onomato(new Vector3(-3f, 2.4f, 0f), "カタコト……　カタコト……", 28);
            yield return Ui.Say("ナレーション", "ちいさな やぎは、いたの はしを えらんで あるいた。");
            yield return Hero.WalkTo(BattleX, 1.7f, "clack");
        }
        else
        {
            Ui.Onomato(new Vector3(-3f, 2.4f, 0f), "カタコトカタコトカタコト！", 34);
            yield return Ui.Say("ナレーション", "ちいさな やぎは、はしを いっきに かけた。\nいたが はねて、おおきな おとを たてた。");
            yield return Hero.WalkTo(BattleX, 4.2f, "clack");
        }

        yield return TrollEntrance();
        yield return Rig.MoveTo(CameraRig.BattlePos, CameraRig.BattleLook, 0.8f);
        yield return _battle.Battle1();

        if (_battle.Result == "pass")
        {
            PlaceOnMeadow(Hero);
            if (sneak) yield return Ui.Say("ちいさな やぎ", "（しのびあしが きいたのか、トロルは まだ ねぼけていた）");
        }

        // ---------------- だい二しょう ----------------
        Ui.SetVeilTint(1f);
        yield return Ui.Card("だい 二 しょう", "二ばんめの やぎ", "はしは まだ そこに ある");
        Hero = _goat2;
        Hero.gameObject.SetActive(true);
        Hero.transform.position = new Vector3(StartX, 0f, 0f);
        Hero.FaceTo(1f);
        Troll.gameObject.SetActive(true);
        Troll.transform.position = new Vector3(TrollX, 0f, 0f);
        Troll.FaceTo(-1f);
        Rig.CutTo(CameraRig.BridgePos, CameraRig.BridgeLook);
        yield return Ui.VeilOff();

        Chiptune.I.Bgm("field");
        Ui.Onomato(new Vector3(-3f, 2.8f, 0f), "ガタゴト　ガタゴト", 40);
        yield return Ui.Say("ナレーション", "二ばんめの やぎの がらがらどんが、はしに あしを かけた。\nいたの きしむ おとが、さっきより 大きい。");
        yield return Hero.WalkTo(BattleX, 2.4f, "clack");
        Chiptune.I.Roar();
        Rig.Shake(0.3f, 0.5f);
        yield return Rig.MoveTo(CameraRig.BattlePos, CameraRig.BattleLook, 0.8f);
        yield return _battle.Battle2();

        if (_battle.Result == "pass") PlaceOnMeadow(Hero);

        // ---------------- だい三しょう ----------------
        Ui.SetVeilTint(1f);
        yield return Ui.Card("だい 三 しょう", "おおきな やぎの がらがらどん", "ガッタン　ゴットン");
        Hero = _goat3;
        Hero.gameObject.SetActive(true);
        Hero.transform.position = new Vector3(StartX - 1.5f, 0f, 0f);
        Hero.FaceTo(1f);
        Troll.gameObject.SetActive(true);
        Troll.transform.position = new Vector3(TrollX, 0f, 0f);
        Troll.FaceTo(-1f);
        Rig.CutTo(new Vector3(-8f, 1.2f, -7.5f), new Vector3(-4f, 2f, 0f));
        yield return Ui.VeilOff();

        Chiptune.I.Bgm("field");
        Ui.Onomato(new Vector3(-5f, 3.6f, 0f), "ガッタン　ゴットン　ガッタン　ゴットン", 48);
        Rig.Shake(0.4f, 0.7f);
        yield return Ui.Say("ナレーション", "はしが うなった。いたが たわみ、なわが きしんだ。\nおもさで、たにがわの みずが はねた。");

        // おもい あしおとに あわせて、がめんが ゆれる。
        StartCoroutine(HeavySteps(2.6f));
        yield return Hero.WalkTo(BattleX - 0.6f, 1.9f, "clack");

        Chiptune.I.Roar();
        Rig.Shake(0.5f, 0.8f);
        yield return Rig.MoveTo(CameraRig.MusouPos, CameraRig.MusouLook, 1.2f);
        yield return _battle.Battle3();

        // ---------------- むすび ----------------
        yield return Epilogue();
        yield return ShowEnding(Endings.Decide(F));
    }

    IEnumerator TrollEntrance()
    {
        Troll.gameObject.SetActive(true);
        Troll.transform.position = new Vector3(TrollX, 0f, 0f);
        Troll.FaceTo(-1f);
        Chiptune.I.Roar();
        Rig.Shake(0.35f, 0.6f);
        yield return Troll.ClimbUp(3.6f, 1.15f);
    }

    IEnumerator HeavySteps(float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            Rig.Shake(0.1f, 0.16f);
            Chiptune.I.Tone(70f, 0.12f, Chiptune.Wave.Saw, 0.22f);
            yield return new WaitForSeconds(0.34f);
            t += 0.34f;
        }
    }

    /// <summary>おかへ のぼる ところまで 見せてから、むすびの ことばへ。</summary>
    IEnumerator Epilogue()
    {
        if (F.Refused) yield break;

        Chiptune.I.Bgm(F.Deaths > 0 ? "tense" : "calm");
        yield return Rig.MoveTo(CameraRig.BridgePos, CameraRig.BridgeLook, 1.2f);

        if (Hero != null && Hero.gameObject.activeSelf)
        {
            Ui.Onomato(new Vector3(2f, 3.4f, 0f), "ガッタン　ゴットン", 44);
            yield return Hero.WalkTo(MeadowX, 2.6f, "clack");
            PlaceOnMeadow(Hero);
        }

        yield return Rig.MoveTo(CameraRig.MeadowPos, CameraRig.MeadowLook, 1.8f);
        yield return new WaitForSeconds(0.6f);
    }

    // ================= エンディング =================
    IEnumerator ShowEnding(string id)
    {
        var e = Endings.All[id];
        Endings.Mark(id);

        Ui.ShowHud(false);
        Ui.SetCombo(-1);
        Chiptune.I.Bgm(e.Bgm);

        var stats = new[]
        {
            "やさしさ " + F.Kind,
            "さいだい コンボ " + F.MaxCombo,
            "あたえた ダメージ " + F.Dealt,
            "うしなった やぎ " + F.Deaths,
        };
        string footer = "みつけた エンディング " + Endings.Seen().Count + " / " + Endings.Order.Length;

        Ui.SetVeilTint(0.93f);
        Ui.BuildEndingScreen(e.No, e.Name, e.Body, stats, footer);
        yield return Ui.VeilOn(0.9f);
        Chiptune.I.Fanfare();
        yield return new WaitForSeconds(0.8f);
        yield return Ui.Choose(new Choice("タイトルへ もどる"));
    }
}
