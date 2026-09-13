using System.Collections;
using UnityEngine;

/// <summary>
/// X に はる ための 20びょうの ダイジェスト。
///
/// ほんぺんの ながれ を そのまま はやおくり しても みじかく ならない ので、
/// 見せどころ だけを つなぎなおした べつの だんどり に して ある。
/// 一しょう は「ちいさい／おおきい」の たいひ、二しょう は 一げき、
/// 三しょう は むそう —— そして むすび。
/// </summary>
public class DemoReel
{
    readonly GameBootstrap g;

    GameUI Ui => g.Ui;
    CameraRig Rig => g.Rig;
    Actor Troll => g.Troll;

    const int Fps = 30;
    const int Frames = 620;          // ≒ 20.7 びょう

    public DemoReel(GameBootstrap game) { g = game; }

    public IEnumerator Run(string dir)
    {
        var rec = FrameRecorder.Begin(g.transform, dir, Fps, Frames);
        yield return null;
        yield return Sequence();
        while (!rec.Finished) yield return null;   // さいごの カードを うつしたまま まつ
    }

    Vector3 TrollHit => Troll.Head != null ? Troll.Head.position + Vector3.up * 0.7f
                                           : Troll.transform.position + Vector3.up * 3f;

    static Vector3 HeadOf(Actor a) => a.Head != null ? a.Head.position + Vector3.up * 0.4f
                                                     : a.transform.position + Vector3.up * 1.2f;

    IEnumerator Cut(float dur)
    {
        Ui.SetVeilTint(1f);
        Ui.ClearVeilContent();
        yield return Ui.VeilOn(dur);
    }

    IEnumerator Sequence()
    {
        Ui.ShowChrome(false);
        Ui.ShowHud(false);
        Ui.SetCombo(-1);

        var goat1 = g.GoatOf(0);
        var goat2 = g.GoatOf(1);
        var goat3 = g.GoatOf(2);

        // ================= 0.0  タイトル =================
        Chiptune.I.Bgm("field");
        Ui.SetText("", "ノルウェーの むかしばなし「三びきのやぎの がらがらどん」より。");
        Ui.SetVeilTint(0.6f);
        Ui.BuildPromoTitle("たにがわの はしを わたる ものがたり");
        Rig.CutTo(CameraRig.EstablishPos, CameraRig.EstablishLook);
        Rig.StartCoroutine(Rig.MoveTo(new Vector3(2.2f, 5f, -13.5f), new Vector3(1.2f, 0.8f, 2f), 8f));
        yield return Ui.VeilOn(0.4f);
        yield return new WaitForSeconds(1.45f);
        yield return Ui.VeilOff(0.4f);

        // ================= 2.4  だい一しょう =================
        goat1.gameObject.SetActive(true);
        goat1.transform.position = new Vector3(-4.6f, 0f, 0f);
        goat1.FaceTo(1f);
        Troll.gameObject.SetActive(false);
        Troll.transform.position = new Vector3(1.9f, 0f, 0f);
        Troll.FaceTo(-1f);
        Rig.CutTo(CameraRig.BattlePos, CameraRig.BattleLook);

        Ui.ShowHud(true);
        Ui.SetHero("ちいさな やぎ", 24, 24);
        Ui.SetFoe("トロル", 180, 180);
        Ui.SetTalk(0, 3);
        Ui.SetText("トロル", "「だれだ！ おれの はしを ガタガタ させるのは！」");

        Chiptune.I.Bgm("tense");
        Chiptune.I.Roar();
        Rig.Shake(0.4f, 0.6f);
        yield return Troll.ClimbUp(3.6f, 0.8f);
        yield return goat1.WalkTo(-2.4f, 2.8f, "clack");
        yield return new WaitForSeconds(0.2f);

        Ui.SetText("ちいさな やぎ", "「まって。すぐ あとから、もっと 大きい やぎが きます」");
        Ui.SetTalk(2, 3);
        Ui.Popup(TrollHit, "+2", PopKind.Talk);
        Chiptune.I.Talk();
        yield return new WaitForSeconds(1.0f);

        yield return goat1.Lunge(0.5f);
        Ui.Popup(TrollHit, "3", PopKind.Weak);
        Chiptune.I.Weak();
        Ui.SetFoe("トロル", 177, 180);
        Ui.SetText("", "つのが トロルの すねに あたった。トロルは わらっている。");
        yield return Troll.HitReact(0.6f);
        yield return new WaitForSeconds(0.35f);

        // ================= 6.2  だい二しょう =================
        yield return Cut(0.2f);
        goat1.gameObject.SetActive(false);
        goat2.gameObject.SetActive(true);
        goat2.transform.position = new Vector3(-2.4f, 0f, 0f);
        goat2.FaceTo(1f);
        Ui.SetHero("二ばんめの やぎ", 54, 54);
        Ui.SetFoe("トロル", 200, 200);
        Ui.SetTalk(1, 4);
        Ui.SetText("二ばんめの やぎ", "「おれの つので これだけ きれるんだ」");
        yield return Ui.VeilOff(0.2f);
        yield return new WaitForSeconds(0.35f);

        yield return goat2.Lunge(1.1f, 1.4f);
        Ui.Popup(TrollHit, "26", PopKind.Crit);
        Chiptune.I.Crit();
        Rig.Shake(0.34f, 0.4f);
        Ui.SetFoe("トロル", 174, 200);
        Ui.SetText("", "ずつき！ トロルが よろめいた！");
        yield return Troll.Knockback(0.5f, 0.2f);
        yield return new WaitForSeconds(0.3f);

        // ================= 8.6  だい三しょう =================
        Ui.SetVeilTint(1f);
        yield return Ui.Card("だい 三 しょう", "おおきな やぎの がらがらどん", "ガッタン　ゴットン", 0.5f);

        goat2.gameObject.SetActive(false);
        goat3.gameObject.SetActive(true);
        goat3.transform.position = new Vector3(-3.6f, 0f, 0f);
        goat3.FaceTo(1f);
        Troll.transform.position = new Vector3(1.9f, 0f, 0f);
        Troll.FaceTo(-1f);
        Rig.CutTo(CameraRig.MusouPos, CameraRig.MusouLook);

        int hp = 1500, combo = 0;
        Ui.SetHero("おおきな やぎ がらがらどん", 400, 400);
        Ui.SetFoe("トロル", hp, 1500);
        Ui.SetTalk(0, 0);
        Ui.SetCombo(0);
        Ui.SetText("がらがらどん", "「おれだ！ おおきい やぎの がらがらどんだ！」");
        Chiptune.I.Bgm("boss");
        yield return Ui.VeilOff(0.28f);

        // ================= 9.6  むそう =================
        Ui.Onomato(new Vector3(-3f, 4.4f, 0f), "ガッタン　ゴットン", 50);
        Chiptune.I.Roar();
        Rig.Shake(0.5f, 0.7f);
        yield return goat3.WalkTo(-2.6f, 2.4f, "clack");
        yield return new WaitForSeconds(0.25f);

        // つのの ずつき（3れんげき）
        for (int i = 0; i < 3; i++)
        {
            yield return goat3.Lunge(1.1f, 1.7f);
            int d = Random.Range(110, 156);
            hp -= d;
            Ui.SetFoe("トロル", hp, 1500);
            Ui.Popup(TrollHit, d.ToString(), i == 2 ? PopKind.Crit : PopKind.Normal);
            combo++;
            Ui.SetCombo(combo);
            if (i == 2)
            {
                Chiptune.I.Crit();
                Rig.Shake(0.36f, 0.4f);
                yield return Troll.Knockback(0.9f, 0.3f);
            }
            else
            {
                Chiptune.I.Hit();
                Rig.Shake(0.16f, 0.22f);
                yield return Troll.HitReact(0.8f);
            }
        }
        Ui.SetText("がらがらどん", "「かかってこい！ こっちには 二ほんの つのが あるんだ！」");

        // ひづめの ふみつけ
        yield return goat3.Lunge(1.4f, 1.9f);
        Ui.Flash(0.25f);
        hp -= 288;
        Ui.SetFoe("トロル", hp, 1500);
        Ui.Popup(TrollHit, "288", PopKind.Crit);
        Chiptune.I.Crit();
        Rig.Shake(0.45f, 0.45f);
        combo++;
        Ui.SetCombo(combo);
        g.World.BreakPlank();
        Ui.SetText("", "ひづめが トロルを ふみくだいた！　はしの いたが 一まい われた。");
        yield return Troll.Knockback(1.3f, 0.5f);

        // トロルの はんげき —— きかない
        yield return Troll.Lunge(0.6f);
        Ui.Popup(HeadOf(goat3), "2", PopKind.Weak);
        Chiptune.I.Weak();
        Ui.SetText("", "トロルの こんぼう！　がらがらどんは まばたきも しない。");
        yield return new WaitForSeconds(0.5f);

        // がらがらどん・とっしん
        Ui.SetText("がらがらどん", "「がらがらどん――とっしん！」");
        Ui.Flash(0.35f);
        Chiptune.I.Roar();
        Rig.StartCoroutine(Rig.ZoomFov(40f, 0.25f));
        for (int i = 0; i < 4; i++)
        {
            yield return goat3.Lunge(1.5f, 2.3f);
            int d = Random.Range(205, 251);
            hp -= d;
            Ui.SetFoe("トロル", Mathf.Max(hp, 0), 1500);
            Ui.Popup(TrollHit, d.ToString(), PopKind.Crit);
            Chiptune.I.Crit();
            Rig.Shake(0.4f, 0.32f);
            combo++;
            Ui.SetCombo(combo);
            if (i == 3) yield return Troll.Knockback(1.2f, 0.45f);
            else yield return Troll.HitReact(1.2f);
        }
        g.World.BreakPlank();
        Rig.StartCoroutine(Rig.ZoomFov(48f, 0.35f));

        // とどめ
        Ui.SetText("がらがらどん", "「たにへ おちろ！」");
        Ui.Flash(0.3f);
        Chiptune.I.Crit();
        Rig.Shake(0.6f, 0.5f);
        yield return goat3.Lunge(1.8f, 2.6f);

        Ui.Flash(0.45f);
        Chiptune.I.Ko();
        Rig.Shake(0.7f, 0.8f);
        Ui.SetFoe("トロル", 0, 1500);
        Ui.Onomato(new Vector3(0.5f, 4.4f, 0f), "チョキン、パチン、ストン", 46);
        g.World.BreakPlank();
        g.World.BreakPlank();
        Ui.ShowHud(false);
        Ui.SetCombo(-1);
        Rig.StartCoroutine(Rig.MoveTo(CameraRig.GorgePos, CameraRig.GorgeLook, 1.5f));
        yield return Troll.FallIntoGorge(7f, 4f);

        // ================= むすび =================
        Chiptune.I.Bgm("calm");
        Chiptune.I.Fanfare();
        Ui.SetText("", "");          // まえの せりふの まどを のこさない
        Ui.SetVeilTint(1f);
        yield return Ui.Card("エンディング 其ノ五", "チョキン、パチン、ストン", "むすびは 六つ", 0.85f);

        Ui.BuildPromoTitle("マルチエンディング ６　／　Unity ＋ Blender");
        yield return new WaitForSeconds(1.3f);
    }
}
