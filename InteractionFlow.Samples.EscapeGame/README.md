# Turn-based escape

一部屋のターン制脱出ゲームで、関心別の状態、逐次・並行フローの合成、提示完了待機、
プレイ中のポーズ・再開、リトライと終了合流を検証するサンプルです。
初版の設計意図は [仕様書](../docs/specs/TURN_BASED_ESCAPE_GAME.md) を参照してください。

```powershell
dotnet run --project InteractionFlow.Samples.EscapeGame
```

デスクトップの描画環境が必要です。画面はraylibの標準フォントに合わせて英語で表示します。

## 遊び方

鍵を拾い、スイッチを作動させ、扉を解錠して出口へ進みます。
有効な行動の後に敵が一マス巡回し、同じマスへ入ると敗北します。

| 操作 | 入力 |
| --- | --- |
| 移動を仮選択 | 矢印 / WASD |
| 隣接するスイッチ・扉を仮選択 | E / Interact |
| 待機を仮選択 | Space / Wait |
| 行動を確定 | Enter / Confirm |
| 仮選択を取消 | Esc / Cancel |
| ポーズ・再開 | P / Pause・Resume |
| 現在の演出を省略 | F / Skip |
| 結果画面からリトライ | R / Retry |
| 終了 | Exit / ウィンドウの閉じる操作 |

ポーズ中は盤面・選択・ゲーム演出の時間を保ち、再開と終了だけを受け付けます。
演出省略は確定済みのゲーム結果を巻き戻しません。処理中の通常操作を次ターンへ蓄積しません。

## 構成の読み方

| 分類 | 責務 |
| --- | --- |
| View | ウィンドウの生成・描画・閉鎖を扱う。ゲーム状態から表示・演出時間を作り、操作と描画後の完了を入力として送る |
| Gameplay | 入力の意味を解釈し、ゲーム規則を適用して次のゲーム状態を作る |
| Application | 入力とゲーム状態の共有、排他、一括反映、待機・通知、セッションの寿命を管理する |
| Shared | Game・Sessionに分類した共有データ、GameInfo<T>、入力内容、Context・Access契約 |
| Lifetime | 共通Context基底、全体停止、終了結果の集約と例外・キャンセル時の停止方針 |

名前空間は Aspect、レイヤーの順に構成します。共有契約を介し、各 Aspect は自分の実装と共通の Lifetime 基盤に依存します。
機能 Port は担当する Aspect に置き、それぞれの Profile が実装と Interaction を登録します。

- View は `IWindowOperation`、`IWindowReaction`、`IGameInputSubmissionOperation` を持ちます。
  `OpenWindow`、`PresentFrame`、`CloseWindow` を登録し、ウィンドウの閉鎖は `RaylibWindowReaction` が行います。
- Gameplay は入力待機の `IGameInputOperation`、ゲーム規則を適用する `IGameplayReaction`、セッション終了の `IGameSessionReaction` を持ちます。
- Lifetime は `IShutdownReaction` とその実装、`RequestShutdown`、例外・キャンセル Handler を登録します。

`EscapeGameProfile` が各 Profile を適用し、ゲーム進行の SystemFlow を登録します。
`ApplicationProfile` と `SharedProfile` は構成の拡張点であり、現在のサービス登録は上の三つの Aspect が担当します。
[名前空間と配置](../docs/design-notes/ESCAPE_GAME_NAMESPACE_LAYOUT.md)

## 入力・ゲーム状態・表示の流れ

```text
Viewの入力取得 → EscapeAccessに操作を渡す → Gameplayが入力を読む
GameplayのWorldRules → GameInfo<GameChangeInfo> → EscapeAccessが一括反映
EscapeAccessのGameInfo<GameViewInfo> → RaylibWindowReaction（表示の記憶・変換）→ 描画
```

[GameState](./Aspects/Shared/Entities/Game/GameState.cs)は不変のrecordです。
取得した状態はロック外でも安全に読め、後からゲームが進んでも変化しません。
[SessionState](./Aspects/Application/Entities/SessionState.cs)はFeedback、入力待機、提示、実行モード、版を保持します。
[EscapeAccess](./Aspects/Application/Entities/Access/EscapeAccess.cs)は同時点のGameStateと必要な値を
SharedのGameInfo<T>で返し、SessionStateの実装型を外側へ公開しません。
View向けのGameInfo<GameViewInfo>は状態変更時に作成して再利用し、取得時には割り当てません。
表示文字列や演出時間はViewだけが保持します。

[GameplayReaction](./Aspects/Gameplay/Externals/GameplayReaction.cs)は、例えば次のように更新します。

```csharp
var change = context.Gameplay.UpdateGameState(context.SessionId,
    (state, _, _, _) => WorldRules.ApplyPlayer(state));
```

更新関数はロック内でGameState、実行モード、提示キー、提示完了を個別の引数で受け取ります。
WorldRulesへは必要な引数だけを渡し、GameInfo<GameChangeInfo>で次状態とセッションへの反映指示を返します。
Feedbackと提示は保持・設定・解除を区別し、SessionRuntimeが版の更新と提示キー発行を担います。
Gameplayの状態取得はGameInfo<ExecutionMode>を返します。
[WorldRules](./Aspects/Gameplay/Entities/WorldRules.cs)はゲーム規則だけを扱い、外部I/Oや待機を行いません。
更新関数が例外を送出した場合は、返却前の状態を公開しません。同期処理は短く保ちます。
IGameplayRules、受付条件のビット集合、入力待機ID、ルールのDI登録はありません。

入力は、待機中の通常入力一件と、最新の制御要求を扱います。
通常入力の待機がない間に送られた操作は配送せず、次ターンへ溜めません。
入力のゲーム上の有効性はGameplayで判断します。Viewのボタン表示は受理を保証しません。
セッションIDが異なる古い入力・制御要求は次セッションへ適用しません。

## Viewでの変換

[RaylibWindowReaction](./Aspects/View/Externals/RaylibWindowReaction.cs)がGameInfo<GameViewInfo>を読み、
GameEvent・選択・確定状態などから通常の表示文言・位置・ボタン状態を導きます。
Feedbackは取消・拒否など、現在の状態だけでは復元できない4種類の操作結果に限定しています。
操作結果はポーズや入力待機・提示完了通知を通じて保持し、次の有効操作や提示開始で解除します。
表示用DTOを毎フレーム生成せず、同時点のGameStateとGameViewInfoをまとめた取得結果を再利用します。
文言は取得結果の参照が変わったときに組み立て、同じ文言の折り返し結果も再利用します。

[PresentationClock](./Aspects/View/Entities/PresentationClock.cs)はReaction内部で演出時間を保持するヘルパーです。
更新ごとにSnapshotを返さず、自身の経過時間・所要時間・完了状態を更新します。
移動は0.15秒、スイッチ・解錠は0.2秒といった指定はView側にあります。
共有GameEventは何が起きたかと位置・識別子だけを持ち、秒数や表示文言を含みません。
ポーズ中は時計を進めず、ポーズ・再開の版を跨いだdeltaは破棄します。

[RaylibWindowReaction](./Aspects/View/Externals/RaylibWindowReaction.cs)は描画を提出してから提示完了を通知します。
EscapeAccessは現行イベントの完了通知を待機へ配送し、時間や描画内容の妥当性は判断しません。
実際に画面へ提出したことはViewの責務です。通知だけでユーザーの認識まで保証するものではありません。

## SystemFlowとポーズ

WindowSystemFlowはメインスレッドのフレーム反復と、背景のGamePlaySystemFlowの寿命を所有します。
GamePlaySystemFlowはセッションの生成・BeginSession・EndSession・リトライを管理します。
GameSessionSystemFlowはPlayTurnのターン反復とHandleResultの結果確認を合成します。
PlayTurnは選択開始・入力反復・プレイヤー行動・敵行動の提示完了までを一つのInteractionとして扱い、
HandleResultは結果提示・受付開始・リトライ入力までを扱います。
段階間とフロー間の停止・再開確認はGameplay内のGameplayCheckpointで共有します。

GamePlaySystemFlowはBeginSessionの終了結果をThenAsyncで継続確認へ渡します。
セッション実行の `Result<SessionProgress, SessionFailure>` は、完走と正常停止を成功値で区別し、
子が終了結果を返した失敗では、そのInteractionEndを原因例外とともに保持します。
ResolveAsyncで成功・失敗の両方をEndSessionへ接続します。後始末が先行失敗を引き継いだ場合は
子のInteractionEndをそのまま返し、後始末にも失敗した場合は両方の原因を保持します。
セッションを完走してリトライ要求があり、EndSession が成功し、全体停止要求がない場合に次のセッションへ進みます。
PlayTurn / HandleResult は各 Reaction 後に継続を判定し、失敗・正常停止ではその `ReactionEnd` を直接返します。

WindowSystemFlow は `ThenAsync` でフレーム実行、停止要求、未完了のゲームへのキャンセル通知、起動済みのゲームとの合流を順に接続します。
停止要求は入力・提示・再開待機を解除します。各段階で返った失敗は `ThenErrorAsync` で `FailureCollector` に記録し、後始末を続けます。
合流を試みた後、蓄積した失敗を `CleanupInfo` に含めて `CloseWindow` に渡します。ウィンドウ操作は Open から Close まで呼び出し元スレッドで行います。
採用した構成と検証結果は [型付き失敗値のサンプル適用記録](../docs/design-notes/RESULT_TYPED_ERRORS_SAMPLES_REVIEW.md) を参照してください。

ポーズ・省略要求はPresentFrameが入力として送り、GameplayのHandleControlInputが解釈します。
WindowSystemFlowがフレームごとにこの独立した制御経路を実行するため、
通常進行が入力・提示・再開を待っていても制御要求を処理できます。追加の背景Taskは作りません。
制御用GameplayContextは独立Cancellationを使い、通常進行のキャンセルやリセットと干渉させません。

ポーズの可否とModeの変更はWorldRules、変更後の待機通知はEscapeAccessが担当します。
確定済みのゲーム状態は巻き戻さず、再開後に提示や処理の続きを行います。

## Contextと終了処理

EscapeApplicationContextが共有EscapeAccessを生成します。
GameplayContext / ViewContextは同じアクセス管理を使い、公開契約と探索範囲を限定します。
LifetimeContextはLifetimeの保持・取得・参照解放を共通化し、共有値の所有権を取得しません。
ContextInheritanceで親の値探索とCancellation共有を独立に指定します。
固定AccessとEntryによる差し替えはLifetimeContextの共通検証で拒否します。

Context は状態へのアクセスを提供します。状態の反映は Gameplay と Application、表示変換は View、実行の寿命は SystemFlow が担当します。
終了時には、SystemFlow が使用する `CleanupInfo` で先行結果と終了種別を渡し、先行失敗と後始末の失敗を扱います。

## 検証

描画 API を代替した自動テストでは、解法・勝敗・リトライ、ポーズ・キャンセル・終了の競合、古い提示キーへの通知を検証します。
開始・結果提示・入力受付が失敗 Result を返した場合は、後続を打ち切り、元の失敗結果を保持することを確認します。
不変 Snapshot、並行更新、失敗した更新の非公開、View の表示変換と時計も個別に検証します。
テストの範囲と追加したケースは[テスト点検](../docs/design-notes/ESCAPE_GAME_TEST_COVERAGE.md)に記録しています。
チェーン採用時のテスト件数は [Result チェーンの検証記録](../archives/escape-game/ESCAPE_GAME_RESULT_CHAIN_PLAN.md#検証結果) にあります。

2026-11-11 に保存された分離前の実画面確認には、W/Dによる選択、Enter確定、ターン進行、ポーズ・Pでの再開、敗北表示、
Rでのリトライ、Exit終了の記録があります。旧案の受付ポリシー・待機 ID のテストをデータ境界のテストに置き換えた経緯も、
同じ記録にあります。[過去の改修・検証記録](../archives/escape-game/IMPLEMENTATION_HISTORY.md)

### 描画なしの計測

2026-11-11 の状態分離時点（`f353e572`）の描画なし簡易計測です。
条件は .NET 10.0.14 / x64、TieredCompilation=0、20,000回ウォームアップ、200,000回×3です。

| 対象 | 割り当て | 時間の目安 |
| --- | ---: | ---: |
| View向け不変状態の取得 | 0B | 約14〜15ns |
| 直接フレーム（取得2回・ローカル時計） | 0B | 約101〜103ns |
| PresentFrame一回 | 232B | 約204〜212ns |

表示DTOがあった版の直接フレーム128B / PresentFrame360Bから、それぞれ128B減りました。
計測用ReactionはGameInfo<GameViewInfo>の保持と時計更新だけを行い、実描画・文言組み立て・折り返しを含みません。
実描画時の補間文字列や、ゲーム更新・入力通知時の不変状態生成には割り当てがあります。
上の計測はネイティブ描画、ゲーム更新、入力・制御の競合を含むゲーム全体の性能保証ではありません。
再実行は[計測プロジェクト](../benchmarks/InteractionFlow.ExecutionMeasurements/README.md)を参照してください。
設計上の境界と変更理由は[ゲーム状態と入力の共有](../docs/design-notes/ESCAPE_GAME_GAMEPLAY_RULES.md)に記録しています。

過去の改修経緯と検証記録は[アーカイブ](../archives/escape-game/README.md)へ移しました。
