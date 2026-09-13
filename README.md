# がらがらどん

ノルウェーの民話「三びきのやぎの がらがらどん」を体験する 3D コマンドRPG。
Unity 6000.5.4f1（ビルトインレンダーパイプライン）＋ Blender 5.2。

## あそびかた

1. Unity Hub の **Add → Add project from disk** でこのフォルダを開く
2. 初回起動時に `Assets/Scenes/Main.unity` が自動生成されて開く
3. **Play** を押す

シーンに手作業で配置するものはありません。置いてあるのは空の GameObject ひとつだけで、
カメラ・ライト・UI・音・演出はすべて実行時に C# が組み上げます。

## モデルをつくりなおす

キャラクターと背景は Blender のスクリプトから生成しています。形を変えたいときは
`tools/blender/build_assets.py` を編集して、これを流し直してください。

```bash
blender --background --factory-startup --python tools/blender/build_assets.py
```

`Assets/Resources/Models/` に `Goat` / `Troll` / `Bridge` / `Terrain` の FBX が出力されます。
座標は `U()` / `US()` ヘルパで Unity の流儀（Y-up・+X が前）のまま書けます。

**色は Blender では決めません。** Blender はマテリアルの *名前*（`M_Fleece`、`M_TrollSkin` …）
だけを運び、実際の色は実行時に `Ggd.Palette()` が差し替えます。パレットの出どころを
`Assets/Scripts/Ggd.cs` 一箇所に保つためです。

なお FBX のルートには Blender 由来のスケール 100 と軸変換の回転が載っています。
`ActorBuilder` は必ず自前の空ルートで包んでから動かすので、`Actor` 側は
ルートの位置・向き・大きさを素直に扱えます。

| 操作 | |
|---|---|
| Z / Enter / Space / クリック | すすむ・けってい |
| ↑ ↓ | えらぶ |

## 三章のたたかい

| | やぎ | 設計 |
|---|---|---|
| 一章 | ちいさな やぎ（HP 24） | 棍棒3発で倒れる。**説得**で切り抜ける戦い |
| 二章 | 二ばんめの やぎ（HP 54） | 殴り合いが成立。累計55ダメージで**深手**フラグ → 三章の敵HPが 1500→1150 |
| 三章 | おおきな やぎ（HP 400） | **無双**。1撃100〜300の3〜4連撃、敵の攻撃は毎回1〜3 |

三章は COMBO 4 で必殺「がらがらどん・とっしん」が解放され、踏みつけで橋の板が実際に折れて
谷へ落ちます。とどめを刺すとトロルは物理で谷底へ転落します。

## 六つのエンディング

分岐条件は `Assets/Scripts/Endings.cs` の `Endings.Decide()` に集約しています。

| | 名前 | 条件 |
|---|---|---|
| 其ノ一 | おかの てまえ | タイトルで「やっぱり わたらない」 |
| 其ノ二 | かえらぬ やぎ | 一・二章で敗北し「うんめいを うけいれる」 |
| 其ノ三 | はしの つうこうりょう | 見逃す／やさしさ 1以下 |
| 其ノ四 | はしの ともだち | 見逃す／やさしさ 2以上 |
| 其ノ五 | チョキン、パチン、ストン | 原典どおり谷底へ |
| 其ノ六 | はしの おうさま | 最大コンボ10以上 かつ 総ダメージ1700以上で撃破 |

収集状況は `PlayerPrefs`（キー `ggd.endings.v1`）に保存され、タイトルの
「エンディングを ながめる」で確認できます。

## つくりのメモ

- **橋のきしむ音がやぎの大きさと共に育つ** — カタコト → ガタゴト → ガッタン ゴットン。
  原典の仕掛けそのものを演出の芯に据えています。三章は登場だけで足音が画面を揺らします。
- **トロルは原典の描写どおり** — 「目玉はお皿のよう、鼻は火かき棒のよう」。
  平たい円盤状の眼球と、火かき棒のように細長い鼻で組んでいます。
- **橋の欄干は向こう側だけ** — 手前に立てるとカメラとやぎの間を横切ってしまうため。
  片側だけの橋は、ジオラマのようによく見えます。
- **書体の対比** — ゲームUIはゴシック、エンディングは明朝。「RPGの枠」と「昔話の枠」を分けています。
  OSフォントを実行時に取り込むため、日本語フォントアセットを同梱していません。
- **音** — 効果音もBGMも `AudioClip.Create` による矩形波・三角波の合成です。音源ファイルはゼロ。

## ファイル

```
tools/blender/
  build_assets.py     キャラと背景のモデル生成（ヘッドレス実行）
Assets/Resources/Models/
  Goat / Troll / Bridge / Terrain .fbx   ← 上のスクリプトの出力
Assets/Scripts/
  Ggd.cs            パレット／マテリアル名の解決／プリミティブ・テクスチャ
  Chiptune.cs       波形合成による効果音とBGM
  WorldBuilder.cs   空・光・霧・谷川・ランタン、そしてモデルの読み込み
  Actor.cs          モデルの配線と、コルーチンによる動き
  CameraRig.cs      カメラ割りと画面揺れ
  GameUI.cs         メッセージ窓・コマンド窓・HUD・幕（すべてコード生成）
  BattleSystem.cs   三つのたたかい
  Endings.cs        しるし／分岐判定／六つのむすび／記録
  GameBootstrap.cs  進行役。起動エントリ
  DemoReel.cs       宣伝用 20秒ダイジェストの段取り
  FrameRecorder.cs  固定タイムステップでのフレーム＋音声の収録
Assets/Editor/
  GgdProjectSetup.cs      シーン自動生成・ビルド設定・Windows ビルド
  GgdModelPostprocessor.cs  FBX 取り込みの下ごしらえ
  GgdMovie.cs             連番PNG＋PCM → MP4（MediaEncoder）
```

メニュー **がらがらどん → Windows ビルド** で `Build/GaraGaraDon.exe` を出力できます。

## 宣伝用のデモ動画をつくる

20秒のダイジェストを収録して MP4 に書き出せます。ffmpeg などの外部ツールは要りません。

```bash
Build/GaraGaraDon.exe -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -ggddemo <出力先>
```

`-ggddemo` を付けて起動すると本編ではなく `DemoReel` が走り、連番PNGと生PCMを吐きます。
`Time.captureFramerate` を立てているので、描画が重くてもコマ落ちしません。音声は
`AudioRenderer` でコマと同期して拾います（通常の録音では時間の流れが変わってズレるため）。

続いて Editor でまとめます。

```bash
Unity.exe -batchmode -quit -projectPath . -executeMethod GgdMovie.Encode \
          -ggdframes <出力先> -ggdout demo.mp4
```

`UnityEditor.Media.MediaEncoder` が H.264 + AAC の MP4 を書きます
（メニュー **がらがらどん → デモ動画を まとめる** でも同じことができます）。

構成は タイトル 2.4s → 一章「小さい／大きい」の対比 3.8s → 二章のずつき 2.4s →
三章の扉 1.0s → 無双 9s → むすび、の順です。本編の流れを早送りしても短くならないので、
見せどころだけを繋ぎ直した別の段取りにしてあります。

`index.html` はこれ以前に作った Web 版（2D）で、参照用に残しています。
