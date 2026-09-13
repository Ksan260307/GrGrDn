using System.Collections;
using UnityEngine;

/// <summary>
/// 三つの たたかい。
/// 一しょう は かてない、二しょう は きずを つけられる、三しょう は むそう。
/// </summary>
public class BattleSystem
{
    readonly GameBootstrap g;
    public string Result;   // "pass" | "eaten" | "kill" | "spare"

    GameUI Ui => g.Ui;
    CameraRig Rig => g.Rig;
    Actor Hero => g.Hero;
    Actor Troll => g.Troll;
    Flags F => g.F;

    // ---- そのときの たたかいの じょうたい ----
    string _heroName;
    int _heroHp, _heroMax, _foeHp, _foeMax;
    int _talk, _talkMax, _dealt, _combo, _turn;
    bool _guard, _usedBig, _open, _begged, _rage, _spare;

    const string LineBeg = "「ぼくを たべないで ください」";
    const string LineBig = "「まって。すぐ あとから、もっと 大きい やぎが きます」";
    const string LineKind = "「あなたと なかよく なりたいんです」";

    static readonly string[] Futile =
    {
        "トロルの こんぼう！　がらがらどんは まばたきも しない。",
        "トロルは かみついた！　つのに はが あたって かけた。",
        "トロルは ぜんりょくで たいあたりした！　いわに ぶつかったような おとが した。",
        "トロルは いしを なげつけた！　つのに あたって くだけた。",
        "トロルは にげようと した！　がらがらどんが たちふさがる。",
        "トロルは たすけを よんだ！　たにがわの おとに かききえた。",
    };

    static readonly string[] MusouCry =
    {
        "「かかってこい！ こっちには 二ほんの つのが あるんだ！」",
        "「おれの ひづめは いわを わる！」",
        "「ガタガタ うるさいのは、どっちだ！」",
    };

    public BattleSystem(GameBootstrap game) { g = game; }

    // ================= きょうつう =================
    void Setup(string heroName, int heroHp, int foeHp, int talkMax)
    {
        _heroName = heroName;
        _heroHp = _heroMax = heroHp;
        _foeHp = _foeMax = foeHp;
        _talk = 0; _talkMax = talkMax;
        _dealt = 0; _combo = 0; _turn = 0;
        _guard = _usedBig = _open = _begged = _rage = _spare = false;
        Sync();
        Ui.ShowHud(true);
    }

    void Sync()
    {
        Ui.SetHero(_heroName, _heroHp, _heroMax);
        Ui.SetFoe("トロル", _foeHp, _foeMax);
        Ui.SetTalk(_talk, _talkMax);
    }

    Vector3 FoeHit => Troll.Head != null ? Troll.Head.position + Vector3.up * 0.7f : Troll.transform.position + Vector3.up * 3f;
    Vector3 HeroHit => Hero.Head != null ? Hero.Head.position + Vector3.up * 0.4f : Hero.transform.position + Vector3.up * 1.2f;

    IEnumerator HurtFoe(int dmg, PopKind kind, float knock = 0f)
    {
        _foeHp -= dmg; _dealt += dmg; F.Dealt += dmg;
        Sync();
        Ui.Popup(FoeHit, dmg.ToString(), kind);

        if (kind == PopKind.Crit) { Chiptune.I.Crit(); Rig.Shake(0.34f, 0.42f); }
        else if (kind == PopKind.Weak) { Chiptune.I.Weak(); }
        else { Chiptune.I.Hit(); Rig.Shake(0.14f, 0.24f); }

        if (knock > 0f) yield return Troll.Knockback(knock, knock * 0.35f);
        else yield return Troll.HitReact(kind == PopKind.Crit ? 1.4f : 0.8f);
    }

    IEnumerator HurtHero(int dmg, PopKind kind)
    {
        _heroHp -= dmg;
        Sync();
        Ui.Popup(HeroHit, dmg.ToString(), kind);
        if (kind == PopKind.Weak) Chiptune.I.Weak();
        else { Chiptune.I.Hurt(); Rig.Shake(0.16f, 0.26f); }
        yield return Hero.HitReact(kind == PopKind.Crit ? 1.3f : 0.9f);
    }

    void AddCombo()
    {
        _combo++;
        if (_combo > F.MaxCombo) F.MaxCombo = _combo;
        Ui.SetCombo(_combo);
    }

    IEnumerator Talked(int gain, string line)
    {
        _talk += gain;
        Sync();
        Ui.Popup(FoeHit, "+" + gain, PopKind.Talk);
        Chiptune.I.Talk();
        yield return Ui.Tell(line, 0.85f);
    }

    /// <summary>やぎが たべられた とき。やりなおすか、うんめいを うけいれるか。</summary>
    IEnumerator GameOver(string who)
    {
        Chiptune.I.Bgm(null);
        Ui.ShowHud(false);
        Chiptune.I.Ko();
        Rig.Shake(0.5f, 0.7f);
        Ui.Flash(0.25f);
        yield return Hero.Knockback(1.6f, 1.4f);
        Hero.gameObject.SetActive(false);
        yield return new WaitForSeconds(0.5f);
        yield return Ui.Say("ゲームオーバー", who + "は、トロルに ひとのみに された。");
        yield return Ui.Choose(
            new Choice("はしの てまえから やりなおす", "RETRY"),
            new Choice("うんめいを うけいれる", "つづける"));
    }

    // ================= だい一しょう =================
    public IEnumerator Battle1()
    {
        Chiptune.I.Bgm("tense");
        Setup("ちいさな やぎ", 24, 180, 3);

        yield return Ui.Say("トロル", "「だれだ！ おれの はしを ガタガタ させるのは！」");
        yield return Ui.Say("ナレーション", "トロルが たにそこから はいあがってきた。\nあたまは でっかい さらのよう、めは ぎょろぎょろ。");

        while (true)
        {
            _guard = false; _turn++;
            bool acted = false;

            while (!acted)
            {
                yield return Ui.Choose(
                    new Choice("つのを ぶつける"),
                    new Choice("あしを ふんばる"),
                    new Choice("はなしかける"),
                    new Choice("にげる"));

                switch (Ui.Picked)
                {
                    case 0:
                        acted = true;
                        yield return Hero.Lunge(0.5f);
                        yield return HurtFoe(Random.Range(2, 5), PopKind.Weak);
                        yield return Ui.Tell("つのが トロルの すねに あたった。\nトロルは わらっている。", 0.7f);
                        break;
                    case 1:
                        acted = true; _guard = true;
                        yield return Ui.Tell("ちいさな やぎは、はしの いたに ひづめを たてた。", 0.62f);
                        break;
                    case 3:
                        acted = true;
                        yield return Ui.Tell("にげようと した。しかし あしが すくんで うごかない！", 0.75f);
                        break;
                    default:
                        yield return Ui.Choose(
                            new Choice(LineBeg),
                            new Choice(LineBig),
                            new Choice(LineKind),
                            new Choice("…やめる"));
                        int t = Ui.Picked;
                        if (t == 3) continue;
                        acted = true;
                        if (t == 0)
                        {
                            yield return Ui.Say("ちいさな やぎ", LineBeg);
                            yield return Ui.Tell("「たべないで だと？ はらが へってるんだ！」\nトロルは いっそう いきりたった。", 0.8f);
                            _rage = true;
                        }
                        else if (t == 1)
                        {
                            yield return Ui.Say("ちいさな やぎ", LineBig);
                            int gain = _usedBig ? 1 : 2;
                            _usedBig = true;
                            yield return Talked(gain, gain == 2
                                ? "トロルは ごくりと つばを のんだ。\n「……もっと 大きい やぎ、だと？」"
                                : "トロルは あごを なでた。\n「……たしかに、まちくたびれる ほどでもない」");
                        }
                        else
                        {
                            yield return Ui.Say("ちいさな やぎ", LineKind);
                            F.Kind++;
                            yield return Talked(1, "トロルは だまった。\nそんなことを いわれたのは、はじめてだった。");
                        }
                        break;
                }
            }

            if (_talk >= _talkMax)
            {
                yield return Pass("「よし、いけ。はやく うせろ」", "カタコト　カタコト", 30,
                                  "ちいさな やぎの がらがらどんは、はしを わたりきった。");
                Result = "pass";
                yield break;
            }

            // トロルの ばん
            bool heavy = _rage || Random.Range(0, 3) == 0;
            int d = heavy ? Random.Range(9, 13) : Random.Range(5, 9);
            if (_guard) d = Mathf.CeilToInt(d / 2f);
            yield return Troll.Lunge(0.7f);
            yield return HurtHero(d, heavy ? PopKind.Crit : PopKind.Normal);
            yield return Ui.Tell(heavy ? "トロルは こんぼうを ふりおろした！" : "トロルは ぎょろりと にらみつけた！", 0.56f);
            if (_guard) yield return Ui.Tell("ふんばって、はんぶん こらえた。", 0.56f);
            _rage = false;

            if (_heroHp <= 0)
            {
                yield return GameOver("ちいさな やぎの がらがらどん");
                if (Ui.Picked == 0)
                {
                    Hero.gameObject.SetActive(true);
                    Hero.transform.position = new Vector3(-2.4f, 0f, 0f);
                    Hero.FaceTo(1f);
                    yield return Battle1();
                    yield break;
                }
                F.Deaths++;
                Result = "eaten";
                yield break;
            }
        }
    }

    // ================= だい二しょう =================
    public IEnumerator Battle2()
    {
        Chiptune.I.Bgm("tense");
        Setup("二ばんめの やぎ", 54, 200, 4);

        yield return Ui.Say("トロル", "「だれだ！ おれの はしを ガタガタ させるのは！」");

        while (true)
        {
            _guard = false; _turn++;
            bool acted = false;

            while (!acted)
            {
                yield return Ui.Choose(
                    new Choice("つのを ぶつける"),
                    new Choice("ずつき", "すきが できる"),
                    new Choice("あしを ふんばる"),
                    new Choice("はなしかける"));

                switch (Ui.Picked)
                {
                    case 0:
                        acted = true;
                        yield return Hero.Lunge(0.7f);
                        yield return HurtFoe(Random.Range(9, 15), PopKind.Normal);
                        yield return Ui.Tell("つのが トロルの うでを えぐった。", 0.64f);
                        break;
                    case 1:
                        acted = true;
                        yield return Hero.Lunge(1.1f, 1.3f);
                        yield return HurtFoe(Random.Range(19, 28), PopKind.Crit, 0.5f);
                        yield return Ui.Tell("ずつき！ トロルが よろめいた！\nだが、こちらも たいせいを くずした。", 0.76f);
                        _open = true;
                        break;
                    case 2:
                        acted = true; _guard = true;
                        yield return Ui.Tell("二ばんめの やぎは、はしの いたを ふみしめた。", 0.6f);
                        break;
                    default:
                        bool canBoast = _dealt >= 40;
                        yield return Ui.Choose(
                            new Choice(LineBeg),
                            new Choice(LineBig),
                            new Choice(LineKind),
                            new Choice("「たたかっても むだだ」と つげる", canBoast ? null : "ダメージ 40 で", !canBoast),
                            new Choice("…やめる"));
                        int t = Ui.Picked;
                        if (t == 4) continue;
                        acted = true;
                        if (t == 3)
                        {
                            yield return Ui.Say("二ばんめの やぎ", "「おれの つので これだけ きれるんだ。\nつぎに くる やつの つのを、そうぞうして みろ」");
                            yield return Talked(2, "トロルは じぶんの うでの きずを 見た。\nそして、はしの むこうを 見た。");
                        }
                        else if (t == 0)
                        {
                            yield return Ui.Say("二ばんめの やぎ", LineBeg);
                            yield return Ui.Tell("「ちいさいのを にがして、はらぺこなんだ！」\nトロルは ほえた。", 0.8f);
                            _rage = true;
                        }
                        else if (t == 1)
                        {
                            yield return Ui.Say("二ばんめの やぎ", LineBig);
                            int gain = _usedBig ? 1 : 2;
                            _usedBig = true;
                            yield return Talked(gain, gain == 2
                                ? "「また それか。……だが、二ども いうか?」"
                                : "トロルの めが、はしの むこうへ およいだ。");
                        }
                        else
                        {
                            yield return Ui.Say("二ばんめの やぎ", LineKind);
                            F.Kind++;
                            yield return Talked(1, "「……ちいさいのも、おなじことを いった」\nトロルの こえが、すこし ちいさくなった。");
                        }
                        break;
                }
            }

            if (!F.Wounded && _dealt >= 55)
            {
                F.Wounded = true;
                Chiptune.I.Roar();
                Rig.Shake(0.4f, 0.6f);
                Troll.Flash(Ggd.Blood, 0.4f);
                yield return Ui.Say("トロル", "「やぎ ふぜいが、おれに きずを つけたな！」");
                yield return Ui.Tell("トロルは いかりで まっかに なった。\nしかし、その きずは ふかい。", 0.9f);
            }

            if (_talk >= _talkMax)
            {
                yield return Pass("「……いけ。おれは 大きいのを まつ」", "ガタゴト　ガタゴト", 44,
                                  "二ばんめの やぎの がらがらどんは、はしを わたりきった。");
                Result = "pass";
                yield break;
            }

            int d = (_rage ? Random.Range(17, 24) : Random.Range(12, 19)) + (_open ? 8 : 0) + (F.Wounded ? 3 : 0);
            if (_guard) d = Mathf.CeilToInt(d / 2f);
            yield return Troll.Lunge(0.8f);
            yield return HurtHero(d, _open ? PopKind.Crit : PopKind.Normal);
            yield return Ui.Tell(_open ? "すきを つかれた！ トロルの こんぼうが うなる！" : "トロルの こんぼうが ふりおろされた！", 0.62f);
            if (_guard) yield return Ui.Tell("ふんばって、はんぶん こらえた。", 0.56f);
            _rage = false; _open = false;

            if (_heroHp <= 0)
            {
                yield return GameOver("二ばんめの やぎの がらがらどん");
                if (Ui.Picked == 0)
                {
                    Hero.gameObject.SetActive(true);
                    Hero.transform.position = new Vector3(-2.4f, 0f, 0f);
                    Hero.FaceTo(1f);
                    yield return Battle2();
                    yield break;
                }
                F.Deaths++;
                Result = "eaten";
                yield break;
            }
        }
    }

    /// <summary>トロルが みちを あけ、やぎが はしを わたりきる。</summary>
    IEnumerator Pass(string trollLine, string onomato, int size, string closing)
    {
        Chiptune.I.Bgm("field");
        yield return Ui.Say("トロル", trollLine);
        yield return Troll.WalkTo(Troll.transform.position.x + 1.6f, 2f);
        Ui.Onomato(new Vector3(0f, 3.4f, 0f), onomato, size);
        yield return Hero.WalkTo(12.5f, 3.2f, "clack");
        Ui.ShowHud(false);
        yield return Ui.Say("ナレーション", closing);
    }

    // ================= だい三しょう（むそう）=================
    public IEnumerator Battle3()
    {
        Chiptune.I.Bgm("boss");
        Setup("おおきな やぎ がらがらどん", 400, F.Wounded ? 1150 : 1500, 0);
        Ui.SetCombo(0);

        yield return Ui.Say("トロル", "「だれだ！ おれの はしを ガタガタ させるのは！」");
        yield return Ui.Say("がらがらどん", "「おれだ！ おおきい やぎの がらがらどんだ！」");
        Chiptune.I.Roar();
        Rig.Shake(0.55f, 0.8f);
        yield return Ui.Say("ナレーション", "こえが たにに ひびいて、はしの いたが ふるえた。");

        while (true)
        {
            _turn++;
            bool canSpare = _foeHp <= _foeMax * 0.22f;
            bool canRush = _combo >= 4;

            yield return Ui.Choose(
                new Choice("つのの ずつき", "3れんげき"),
                new Choice("ひづめの ふみつけ", "いちげき"),
                new Choice("がらがらどん・とっしん", canRush ? "4れんげき" : "COMBO 4", !canRush),
                new Choice("みのがす", canSpare ? "とどめを ささない" : "——", !canSpare));

            int cmd = Ui.Picked;

            if (cmd == 0)
            {
                yield return Ui.Tell(MusouCry[_turn % MusouCry.Length], 0.3f, "がらがらどん");
                for (int i = 0; i < 3 && _foeHp > 0; i++)
                {
                    yield return Hero.Lunge(1.1f, 1.5f);
                    float mul = 1f + Mathf.Min(_combo, 15) * 0.04f;
                    yield return HurtFoe(Mathf.RoundToInt(Random.Range(95, 151) * mul),
                                         i == 2 ? PopKind.Crit : PopKind.Normal, i == 2 ? 0.9f : 0f);
                    AddCombo();
                    yield return new WaitForSeconds(0.07f);
                }
                yield return Ui.Tell("つのが トロルを つきあげた！", 0.48f);
            }
            else if (cmd == 1)
            {
                yield return Hero.Lunge(1.4f, 1.7f);
                Ui.Flash(0.28f);
                float mul = 1f + Mathf.Min(_combo, 15) * 0.04f;
                yield return HurtFoe(Mathf.RoundToInt(Random.Range(230, 301) * mul), PopKind.Crit, 1.3f);
                AddCombo();
                g.World.BreakPlank();
                yield return Ui.Tell("ひづめが トロルを ふみくだいた！\nはしの いたが 一まい われた。", 0.62f);
            }
            else if (cmd == 2)
            {
                yield return Ui.Say("がらがらどん", "「がらがらどん――とっしん！」");
                Ui.Flash(0.35f);
                Chiptune.I.Roar();
                yield return Rig.ZoomFov(40f, 0.25f);
                for (int i = 0; i < 4 && _foeHp > 0; i++)
                {
                    yield return Hero.Lunge(1.5f, 2f);
                    float mul = 1f + Mathf.Min(_combo, 15) * 0.04f;
                    yield return HurtFoe(Mathf.RoundToInt(Random.Range(190, 246) * mul), PopKind.Crit, 1.1f);
                    AddCombo();
                    yield return new WaitForSeconds(0.06f);
                }
                g.World.BreakPlank();
                yield return Rig.ZoomFov(48f, 0.4f);
                yield return Ui.Tell("たにがわが、一しゅん ながれを とめた。", 0.64f);
            }
            else
            {
                _spare = true;
            }

            if (_spare) break;
            if (_foeHp <= 0) break;

            if (!_begged && _foeHp <= _foeMax * 0.22f)
            {
                _begged = true;
                Chiptune.I.Denied();
                yield return Ui.Say("トロル", "「ま、まってくれ……　はしは くれてやる……」");
                yield return Ui.Tell("トロルは ちいさく なったように 見えた。\n「みのがす」が えらべる ように なった。", 1.1f);
            }

            // トロルの ばん（きかない）
            yield return Troll.Lunge(0.6f);
            yield return HurtHero(Random.Range(1, 4), PopKind.Weak);
            yield return Ui.Tell(Futile[(_turn - 1) % Futile.Length], 0.62f);
        }

        Ui.ShowHud(false);
        Ui.SetCombo(-1);

        if (_spare)
        {
            Chiptune.I.Bgm("calm");
            F.Spared = true;
            yield return Rig.MoveTo(CameraRig.BridgePos, CameraRig.BridgeLook, 1.2f);
            yield return Ui.Say("ナレーション", "がらがらどんは、つのを おろした。");
            yield return Ui.Say("がらがらどん", "「おまえを たにへ おとすのは かんたんだ。\nだが、それで くさが あまく なるわけじゃない」");
            yield return new WaitForSeconds(0.3f);
            Result = "spare";
            yield break;
        }

        // とどめ
        F.Killed = true;
        Chiptune.I.Bgm(null);
        yield return Ui.Say("がらがらどん", "「たにへ おちろ！」");
        Ui.Flash(0.3f);
        Chiptune.I.Crit();
        Rig.Shake(0.6f, 0.5f);
        yield return Hero.Lunge(1.8f, 2.2f);
        Ui.Flash(0.45f);
        Chiptune.I.Ko();
        Rig.Shake(0.7f, 0.8f);
        Ui.Onomato(new Vector3(0.5f, 4.2f, 0f), "チョキン、パチン、ストン", 46);
        g.World.BreakPlank(); g.World.BreakPlank();

        Rig.StartCoroutine(Rig.MoveTo(CameraRig.GorgePos, CameraRig.GorgeLook, 1.6f));
        yield return Troll.FallIntoGorge(7f, 4f);
        yield return new WaitForSeconds(0.7f);

        Chiptune.I.Bgm("calm");
        Chiptune.I.Fanfare();
        yield return Rig.MoveTo(CameraRig.BridgePos, CameraRig.BridgeLook, 1.4f);
        yield return Ui.Say("ナレーション", "トロルは たにがわの そこへ おちていった。\nもう、はしの したから こえは しない。");
        Result = "kill";
    }
}
