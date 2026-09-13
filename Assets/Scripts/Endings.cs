using System.Collections.Generic;
using UnityEngine;

/// <summary>ものがたりの あいだ、ずっと もちこす しるし。</summary>
public class Flags
{
    public int Kind;        // やさしさ（「なかよく なりませんか」を えらんだ かず）
    public int Deaths;      // たべられた やぎ
    public bool Spared;     // トロルを みのがした
    public bool Killed;     // トロルを たにへ おとした
    public bool Refused;    // はしを わたらなかった
    public bool Wounded;    // 二しょう で トロルに ふかでを おわせた
    public int MaxCombo;
    public int Dealt;

    public void Reset()
    {
        Kind = 0; Deaths = 0; Spared = false; Killed = false;
        Refused = false; Wounded = false; MaxCombo = 0; Dealt = 0;
    }
}

public class EndingData
{
    public string Id, No, Name, Bgm;
    public string[] Body;
}

public static class Endings
{
    public const string SaveKey = "ggd.endings.v1";

    public static readonly string[] Order = { "quiet", "tragedy", "mercy", "friend", "classic", "legend" };

    public static readonly Dictionary<string, EndingData> All = new Dictionary<string, EndingData>
    {
        { "quiet", new EndingData { Id = "quiet", No = "其ノ一", Name = "おかの てまえ", Bgm = "field", Body = new[]
        {
            "やぎたちは、はしの てまえで あしを とめた。",
            "たにがわの したから、なにか おおきな ものが いきを する おとが きこえる。「やめて おこう」と、いちばん ちいさな やぎが いった。だれも いいかえさなかった。",
            "そのばんから、三びきは たにの こちらがわの、かたい くさを たべて くらした。ふとりは しなかったが、はらが へって しぬことも なかった。",
            "はしは いまも そこに かかっている。だれも わたらない はしとして。"
        }}},

        { "tragedy", new EndingData { Id = "tragedy", No = "其ノ二", Name = "かえらぬ やぎ", Bgm = "tense", Body = new[]
        {
            "はしの うえに、ちいさな ひづめの あとが のこった。それだけが のこった。",
            "おおきな やぎの がらがらどんは、トロルを たにそこへ たたきおとした。つのは おれ、ひづめは われた。それでも たりなかった。",
            "おかの くさは あまかった。けれど、それを ならんで たべる かおが ひとつ たりない。",
            "ふとった やぎは、ときどき はしの まんなかで たちどまる。そして、なにも いわずに、また あるきだす。"
        }}},

        { "mercy", new EndingData { Id = "mercy", No = "其ノ三", Name = "はしの つうこうりょう", Bgm = "calm", Body = new[]
        {
            "とどめの つのを、がらがらどんは とめた。「おまえを ころしても、くさは あまく ならん」",
            "トロルは いのちを ひろい、はしの したへ もどっていった。三びきの やぎは おかへ のぼり、たらふく くさを たべた。",
            "それから トロルは、やぎ いがいの たびびとから、いままでどおり つうこうりょうを とりつづけている。やぎには てを ださない。それだけの やくそくだ。",
            "これを へいわと よぶかどうかは、はしを わたる ものの たちばに よる。"
        }}},

        { "friend", new EndingData { Id = "friend", No = "其ノ四", Name = "はしの ともだち", Bgm = "calm", Body = new[]
        {
            "「なかよく なりませんか」――ちいさな やぎの ことばを、トロルは おぼえていた。",
            "とどめの つのは おろされた。かわりに、がらがらどんは トロルに せなかを むけて いった。「のぼるぞ。くさは みんなで くうもんだ」",
            "トロルは くさを たべなかった。かわりに、はしの いたを うちなおし、くさった なわを かけかえた。だれも ガタゴト いわずに わたれる はしに なった。",
            "ふとった 三びきの やぎと、やせた トロルが、ゆうぐれの はしの うえに ならんで すわっている。たにがわは、その したを しずかに ながれていく。"
        }}},

        { "classic", new EndingData { Id = "classic", No = "其ノ五", Name = "チョキン、パチン、ストン", Bgm = "calm", Body = new[]
        {
            "がらがらどんは、トロルを つので つきあげ、ひづめで ふみくだいて、たにがわの そこへ たたきおとした。",
            "それから やぎは おかへ のぼった。三びきは あまい くさを たらふく たべた。あんまり ふとったので、かえりみち、はしを わたるのが やっとだったほどだ。",
            "ガタゴト いうのは、もう はしの いただけだ。",
            "チョキン、パチン、ストン。はなしは これで おしまい。"
        }}},

        { "legend", new EndingData { Id = "legend", No = "其ノ六", Name = "はしの おうさま", Bgm = "boss", Body = new[]
        {
            "あれを たたかいと よぶのは、ただしくない。トロルは 一どだけ こんぼうを ふりあげ、そのあとは もう、おちていく じかんしか のこされていなかった。",
            "つのが かぞえきれず。ひづめが かぞえきれず。はしの いたは 三まい われ、たにがわは 一しゅん だけ ながれを とめた。",
            "ひとびとは のちに、あの はしを「やぎの はし」と よんだ。トロルの こどもたちは、はしの したで ねる まえに この なまえを きかされる。がらがらどん、と。",
            "おかの くさは、その としから いちだんと あまく なったという。"
        }}},
    };

    public static string Decide(Flags f)
    {
        if (f.Refused) return "quiet";
        if (f.Deaths > 0) return "tragedy";
        if (f.Spared) return f.Kind >= 2 ? "friend" : "mercy";
        if (f.MaxCombo >= 10 && f.Dealt >= 1700) return "legend";
        return "classic";
    }

    // ---- きろく ----
    public static HashSet<string> Seen()
    {
        var set = new HashSet<string>();
        string raw = PlayerPrefs.GetString(SaveKey, "");
        if (!string.IsNullOrEmpty(raw))
            foreach (var s in raw.Split(','))
                if (!string.IsNullOrEmpty(s)) set.Add(s);
        return set;
    }

    public static void Mark(string id)
    {
        var set = Seen();
        if (set.Add(id))
        {
            PlayerPrefs.SetString(SaveKey, string.Join(",", new List<string>(set).ToArray()));
            PlayerPrefs.Save();
        }
    }

    public static string[] GalleryLines()
    {
        var seen = Seen();
        var lines = new string[Order.Length];
        for (int i = 0; i < Order.Length; i++)
        {
            var e = All[Order[i]];
            lines[i] = seen.Contains(e.Id) ? e.No + "　" + e.Name : e.No + "　？？？？？";
        }
        return lines;
    }
}
