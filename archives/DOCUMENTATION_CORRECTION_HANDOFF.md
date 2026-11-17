# 入門コードとライブラリ契約の文書修正の引き継ぎ

> 文書修正前の引き継ぎ記録です。記載の作業は `e463772` で完了しました。

2026年11月18日。確認時の HEAD は `5a8dda9` です。元の調査は [文書修正プラン](../docs/design-notes/DOCUMENTATION_CORRECTION_PLAN.md)
にあります。先にプランの進捗を現行ツリーに合わせ、掲載コードをコピーして使う利用者への影響が大きい例と、
ライブラリの契約説明を修正してください。

## 作業範囲と優先順

1. **既存プランの進捗を更新する。** A1〜C5 の項目番号を維持し、前回の調査基準 `02a70f8` と今回の確認時点を記録する。
   冒頭の「以下の修正は未着手」を更新し、項目ごとに対応済み、一部対応、未対応、今回の対象外を確認する。
2. **入門コードと実装詳細の例を修正する。** ルート README の HelloDoor、実装概要のソースリンク、
   実装詳細の Builder・Interaction・永続化の例を優先する（A1〜A3）。
3. **利用者の実装に影響する契約説明を修正する。** Context の継承と所有、Interaction のキャンセル・後始末、
   永続化・Storage の失敗時の扱い、FileSystem の派生用 API を実装と照合する（A4、B1、B3、B4）。
   README の Context 用語、Analyzer の保証範囲、利用条件の説明（B2、B5、C1）も、同じ箇所を直す際に確認する。

ライブラリの開発を主目的とし、サンプルは API の利用例と検証に使う。
今回の差分は Markdown、掲載コード、必要な XML ドキュメントコメントを中心とする。
サンプルの UX 改修、新機能、ロードマップの再策定は別件とする。
サンプル紹介や過去の検証記録に関する C2・C4・C5 の残件は、プラン上で状況を更新し、優先項目の後に扱う。

## 確認済みの指摘

| 項目 | 現状と参照先 |
| --- | --- |
| A1 入門コード | README の HelloDoor は旧 `ReadCommandAsync` / `ReactAsync`、`ConsoleBuilder.Profile`、`Task<ReactionEnd>` の本体 override を使用。現行の Port、External、Interaction、Program と照合する。実装概要には旧フォルダーを指す HelloDoor のリンクが 4 件ある。[README の HelloDoor](../README.md#hello-door-) · [現行の Program](../InteractionFlow.Samples.HelloDoor/Program.cs) · [実装概要のリンク](../docs/LIBRARY_IMPLEMENTATION.md#hello-door-flow) |
| A2 Builder と Interaction | 実装詳細の Builder 例にも `ConsoleBuilder.Profile`、Interaction 例にも旧本体署名が残る。`ConsoleProfile.Default` と本体の `ValueTask<ReactionEnd>` を採用する。公開 `ExecuteAsync` と SystemFlow の本体は `Task<InteractionEnd>`、`OnCancellation` は `Task`。[Builder 例](../docs/LIBRARY_IMPLEMENTATION_DETAIL.md#system-flow-builder) · [Interaction 基底](../InteractionFlow.Core/Interactions/Interaction.Generic.cs) |
| A3・B4 永続化と Storage | バッチ例は `GetOrCreate` と `LoadAll` の送出例外を包括 catch で `Result` 化している。返却された失敗と送出例外を区別し、キャッシュ登録と Entry の更新条件を保つ。XML では `LoadAll` の配列と nullable な要素、一括削除の事前検査と破棄失敗時の状態を実装に照らす。[永続化例](../docs/LIBRARY_IMPLEMENTATION_DETAIL.md#storage-persistence) · [Result の例外境界](../docs/api/RESULT.md#result-と例外の境界) · [Storage Port](../InteractionFlow.Core/ExternalPorts/IStoragePort.cs) |
| A4 FileSystem | `DirectoryPersistence` の節と移行表で、`GetDirectoryPath` は `DirectoryPersistence`、`GetFilePath` は `FilePersistence` の protected API と明示する。[FileSystem](../docs/api/FILESYSTEM.md#directorypersistence) |
| B1 Context | 親あり構築を一律にキャンセル共有として説明する箇所が残る。既定の `FlowContext(parent)` は `All`。明示指定では値探索とキャンセル共有を独立に選べる。Entry の反復解決、追加値の探索順、Context と追加値の所有権も確認する。[Context の契約](../docs/api/CONTEXT_VALUES.md) · [FlowContext](../InteractionFlow.Core/Entities/Contexts/FlowContext.cs) |
| B2 Context の用語 | README の HelloDoor Tips には「すべての Context 更新がユーザーから観察可能な反応と対応」とある。サンプルが行う状態更新と応答の対応を記述し、概念上の Context、Context Loop、System 側の `IFlowContext`、ユーザーによる実際の観測を区別する。[README の Tips](../README.md#hello-door-) · [設計上の更新原則](../docs/LIBRARY_IMPLEMENTATION.md#context-update-principle) |
| B3 キャンセル | 「本体が返した Task」を現行の `ValueTask` 契約に揃える。開始前、同期送出、返された `ValueTask` の消費中のキャンセル例外、失敗 `ReactionEnd` の返却を区別する。標準 `CancellationHandling` の待機・リセットと基底による後始末失敗の保持も確認する。[キャンセルの契約](../docs/api/CANCELLATION.md#interaction-との連携) · [Interaction 基底](../InteractionFlow.Core/Interactions/Interaction.Generic.cs) |
| B5・C1 利用条件 | 保証表から Analyzer の有効化条件と診断範囲をたどれるようにする。依存ツリーは表示 API を呼んだ場合の例。CLI での開発要件は `global.json`、IDE の条件は別に記載する。NuGet README の Notepad Secure は通常版と Interaction を共有し、ログイン Operation と保存関連の実装を差し替える。[Analyzer の契約](../InteractionFlow.Analyzers/README.md) · [開発要件](../README.md#samples) · [NuGet README](../NUGET_README.md) |
| C3 AGENTS | `5a8dda9` で「トラブルシュート」節が追加済み。元の「節が存在しない」という指摘を対応済みにする。[AGENTS](../AGENTS.md#トラブルシュート) |
| C4・C5 サンプル関連 | EscapeGame README の SystemFlow 本文には新 Result チェーンが反映済み。詳しい検討・実装は新しい記録にある。旧調査への案内、Shared の配置表、日付や対象コミットを伴わない過去のテスト件数は別途確認する。[検討と実装の記録](../docs/design-notes/RESULT_TYPED_ERRORS_SAMPLES_REVIEW.md) · [EscapeGame README](../InteractionFlow.Samples.EscapeGame/README.md) |

## 検証

- HelloDoor は README の掲載コードから一時プロジェクトを組み立て、掲載手順・using・参照でビルドできることを確認する。
  ソリューションのビルドだけでは掲載コードは検証されない。一般記事のコード断片には必要な前提を明記する。
- 契約は現行実装と既存の `FlowContextTests`、`EntryDepthTests`、`InteractionCancellationTests`、
  `TypedInteractionTests`、`ResultBoundaryTests` などと照合する。XML コメントを変更した場合は生成 XML も確認する。
- 作業前の走査ではアーカイブ外の Markdown 58 ファイルに含まれる相対ファイルリンク 554 件を確認し、
  リンク切れは HelloDoor の 4 件だった。変更後はファイルリンクと変更箇所のアンカーを再確認する。
  前回の走査はアンカー、外部リンク、公開パッケージの実体を検証していない。
- リポジトリの手順に従い、影響範囲のビルド・テストを実行する。掲載例の確認とコードの回帰検証を区別して記録する。
  根拠となる [作業指針](../AGENTS.md) と [元プランの完了条件](../docs/design-notes/DOCUMENTATION_CORRECTION_PLAN.md#実施順と完了条件) を参照する。
