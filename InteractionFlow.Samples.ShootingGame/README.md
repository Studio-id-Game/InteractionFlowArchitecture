# Shooting Game

InteractionFlowで入力、ゲーム更新、Raylib描画、オブジェクトの生成と削除を接続するサンプルです。

```powershell
dotnet run --project InteractionFlow.Samples.ShootingGame
```

WASDで移動、Spaceで発射、Enterで負荷確認用のEnemyを追加します。
Enterを押し続けると、1秒間隔で100体ずつ追加します。
ウィンドウを閉じるか、Escを長押ししてキーリピートが発生するとゲームを終了します。

## 入力とオブジェクト生成

GameLoopは同じGameObjectUpdateInfoを継続利用し、各ゲームフレームの先頭でUpdateControllを呼びます。
GameObjectUpdateInfoは入力元のControllを内部に保持し、取得済みのControll.SnapshotをInputプロパティから値で提供します。
Controll.Snapshotはreadonly record structで、保存した値は次フレームの入力更新に影響されません。
場面のInteractionを実行するContextには、開始済みのGameSystemTimerを持つGameSystemControllが必要です。通常はSystemLoopが準備します。
Init・Update・Exitは同じGameSystemControllをReactionへ明示的に渡し、Reactionはその参照を保持しません。
オブジェクトが入力を参照しても再取得・消費はせず、同じフレーム内では同じ入力を使います。
Exitは更新開始前に判定し、Reactionがその時点のSceneObejctを終了対象として固定します。
終了中は対象の更新だけを進め、衝突判定と生成要求の登録を行いません。
GameSystemControllが遷移先と終了状態を保持し、終了開始後の遷移要求を受け付けず、次のInitで状態を初期化します。
各場面のSystemFlowはGameSystemControll.IsExitCompletedまで終了更新を繰り返して次の場面へ進みます。
完了条件はGame側のRemovedです。Drawの追従後、Storageからの解放は後続の更新で行います。

GameSystemReactionとGridGameSystemReactionは生成要求用のList<GameObjectId>を一つ保持し、全オブジェクトのUpdateへ渡します。
OnCreate、OnUpdate、OnDestroy、OnRemoveは、このListへ生成したいオブジェクトのIDを追記できます。
コールバックはListをクリアせず、フレームを越えて保持しません。

一フレームは、既存オブジェクトの更新・削除、衝突処理、生成要求のStorageへの登録の順に進みます。
追加オブジェクトは同フレームではUpdate・衝突処理へ参加せず、次のゲームフレームから更新されます。
Playerの移動・発射はOnUpdateにあり、発射位置は要求時に固定します。
更新や衝突処理が失敗した場合、そのフレームの未登録の要求は破棄します。
登録中の失敗では、それ以前に登録済みのオブジェクトを巻き戻しません。
Listは成功・失敗にかかわらずフレーム末尾でクリアし、次フレームで再利用します。

関連する検証はInteractionFlow.Samples.ShootingGame.Testsで行います。

## 失敗と終了の責任

設計の一般方針は[設計ガイド](../docs/guides/INTERACTIONFLOW_DESIGN_GUIDE.md)を参照してください。
このサンプルでは、Entityの更新・削除・衝突処理の失敗をReactionの終了結果として返します。
ObjectUpdateはStorageが返した削除失敗を引き継ぎ、削除中の例外も更新全体の失敗として扱います。
この変換範囲に含まれない送出例外は伝播します。
失敗した更新でも、生成要求の破棄とPostUpdateを試みます。
先行する失敗Resultはそのまま返し、先行例外は後始末の例外で置き換えずに伝播します。
先行する失敗がない場合だけ、後始末の失敗を報告します。この契約では、後発の失敗原因を報告しない場合があります。

ViewLoopは終了要求を入力へ書き込み、Closeを試みます。本処理とCloseの失敗が重なった場合は、本処理の失敗を優先します。
StepUpdateは更新に成功した場合だけ個体数を記録し、フレーム待機を開始します。失敗時は待機処理を残さず終了します。
待機は累積した期限と経過時間の差を使うため、更新時間に丸ごと待機時間を加算しません。タイマーのキャンセルは元のcatchで扱います。
SystemLoopは正常・失敗のどちらでもタイマーを停止し、Viewへ終了要求を伝えます。
ProgramはViewの成否にかかわらず、開始したGameのTaskを完了済みでもawaitします。
両ループが終了結果を返せばそれぞれを報告し、送出例外があればViewの実行、Gameの待機の順で先行する失敗を優先します。
DIスコープとContextの寿命は、Programの通常のusingで管理します。

## パフォーマンス計測

汎用の時間・回数計測は`Aspects/Profiling`にまとめています。
`ProfilingProfile`が`IPerformanceProfilerBag`のSilent実装を登録し、
`new ProfilingProfile(useNullProfiler: true)`で空実装を選択できます。
計測版では、各項目を`SetEnabled<T>(true)`で有効化します。
識別子に`PerformanceProfilerCustom`の派生型を使うことで、独自の集計機能も追加できます。

通常のBagは、有効状態にかかわらず同じ計測器を返します。空実装は`null`を返すため、Portの戻り値はnullableです。
標準計測器とCustomの基底クラスは、初期状態が無効の読み取り専用`IsEnabled`を提供し、
Bagの`SetEnabled<T>()`が双方の`internal SetEnabled()`を呼び出します。
有効状態の変更は単一スレッドから行い、双方を同時に切り替える保証は持ちません。

通常Scope・BatchScopeは各Measureメソッドから取得します。Measureは有効状態を一度確認し、無効なら`default`を返します。
取得したScopeはその時点の状態を保持し、途中の切り替えは次のMeasure呼び出しから反映します。
無効なScopeは計測・記録を行いません。Customの派生実装も、計測開始時に`IsEnabled`を確認します。
無効化では蓄積済みデータを消去せず、Snapshotで回収できます。
`Clear()`は有効状態を変えずに蓄積値を消し、Bagの`ForceResetMemoryState()`は双方を無効化してから消去します。
いずれの消去も、未完了の計測がないタイミングで利用側が呼び出します。実行中のScopeの失効・世代管理は行いません。

計測項目は`Aspects/Gameplay/Profiling/Entities/GameMetrics`と
`Aspects/View/Profiling/Entities/RenderMetrics`に配置しています。
計測するInteraction・ExternalはPortへの依存を宣言し、取得した計測器を使います。
区間の計測には通常Scopeを使い、描画の辺・塗り・線の反復計測と要求回数にはBatchScopeを使います。
描画モードとサンプリングはRayLibWindowが管理し、描画補助には取得済みの計測器を渡します。

```csharp
var collision = profilers.GetProfiler<GameMetrics.Collision>();
using var measurement = collision?.TimeMeasure() ?? default;
```

Snapshotの取得は値を消費するため、RayLibWindow内のPerformanceCheckerだけが行います。
表示と負荷テストは、取得済みで不変の`RayLibWindow.LastPerformance`を参照します。
ゲーム単体の検証では`CollectPerformance()`で同じ取得経路を利用できます。
時間・回数のSnapshotはサンプル数・合計・最小・最大を持ち、期間の統計として加算します。
ゲーム更新と描画の回数が異なっても、表示の平均はそれぞれの実サンプル数から計算します。

`GameMetrics.Frame`はGameUpdate全体（処理と並行して進む待機タイマーを含む）、
`RenderMetrics.Frame`はRayLibWindowの描画開始から終了までの時間です。
入力取得やSystemFlowの制御処理はこの区間に含めません。
表示更新の周期はWorldのDeltaSecondsを描画ごとに積算します。

## 衝突処理の切り替え

`Program`は`GridGameplayProfile`を適用し、グリッド版の`GridGameSystemReaction`を使います。
`.Apply(new GridGameplayProfile())`を`.Apply(new GameplayProfile())`に置き換えると、
同じ`IGameSystemReactionPort`を実装する全探索版の`GameSystemReaction`へ切り替えられます。
2つのGameplay用Profileは同時に適用しません。

グリッド版は64×64セルを一次元の固定配列で保持し、毎ゲーム更新後に再構築します。
セル幅は10以上、最大ヒット半径の2倍以上で、World領域と余白が収まる幅に調整します。
円の中心を1セルへ登録し、近隣9セルから候補を抽出します。
候補は元の一覧のインデックス順に並べ、全探索版と衝突イベントの順序を揃えます。
範囲外の要素を含むペアは別途全探索し、非有限座標や負の半径などを検出したフレームは全探索へ戻します。

グリッドと連結用配列は再利用し、オブジェクト数が保持容量を超えた場合だけ拡張します。
候補は最大10本の昇順リストをマージして巡回し、候補リストの生成・ソートを行いません。
巡回の作業領域は1回の衝突処理につき40Bのstackallocで確保します。
グリッド構築と候補の抽出・マージも`GameMetrics.Collision`の計測に含まれます。
衝突処理中は位置・半径・衝突への参加状態を変更せず、ダメージや破壊要求を記録し、次のUpdateで反映します。
この契約に基づき、参加状態は構築時に確定し、候補ペアごとのStateロックは取得しません。
密集、巨大な半径、多数の範囲外要素では候補が増えるため、全探索版と同じ配置で測定して比較します。

過去の測定結果と再実行方法は[性能計測](./docs/PERFORMANCE.md)を参照してください。

## 図形描画

`IDrawWriter.DrawShape`で円・矩形・線を登録します。
`DrawShape`が図形の種類・位置・サイズ・配置・ブレンドを、`DrawTransform`が描画ごとの位置・拡縮・回転を指定します。
オブジェクトの座標変換とスタイルは`DrawSystem`が管理し、レイヤー順、同じレイヤーでは登録順に描画します。
描画データは毎フレームクリアされるため、表示する命令は毎フレーム登録します。

Raylib側では円・矩形の頂点を三角形ストリップへ変換し、`DrawTriangleStrip`で塗ってから輪郭を描きます。
線は`DrawLineEx`を使います。

## テキスト描画

`DrawText`で`DrawShape`の`ShapeMode`に`DrawMode.Text`を指定し、第4引数へ不変の参照型`DrawTextData`を渡します。
追加データは文字列とフォントサイズだけです。同じ内容を繰り返し描く場合はインスタンスを再利用できます。

```csharp
writer.DrawText(
    DrawStyleId.Default,
    DrawTransform.Default,
    new() { ShapeMode = DrawMode.Text, Position = new(0, 10), PositionMode = DrawMode.LeftTop },
    new DrawTextData("Hello!", 5));
```

フォントサイズはゲーム座標の単位で指定します。Raylibの既定フォントを使い、色はスタイルの`FillColor`です。
位置・回転・拡縮・ブレンドは図形と共通で、配置には計測した文字列のサイズを使います。`DrawShape.Size`は使いません。
輪郭描画や独自フォント、日本語用グリフの読み込みには対応していません。

`DrawLayer.extendData`は既存の各リストと同じ順序・件数を保ち、図形では`null`、Textでは`DrawTextData`を保持します。
追加時にModeと追加データの組み合わせ、文字列の非null、フォントサイズが有限の正数であることを検証します。
描画後の次フレームのクリアで追加データの参照も解放します。

Enemyは`OnUpdateDraw`で状態に応じた描画命令を毎フレーム生成します。
通常時は円と「Enemy」、ダメージ時は円による演出、破壊時は加算合成の円と上昇する「100pt」を表示します。
スタイル定義は全Enemyで共有します。
