# InteractionFlow API リファレンス

Core と Standard の公開 API の契約、使い方、失敗時の動作を機能別にまとめています。

## Core

| 機能 | 参照先 |
| --- | --- |
| 文脈値の取得と継承、所有権、追加値の検証 | [文脈値の取得](./CONTEXT_VALUES.md) |
| 成功値と失敗、連結、例外との境界 | [Result API](./RESULT.md) |
| `ReactionEnd` と `InteractionEnd` の生成・伝播 | [Reaction とフローの結果](./REACTION_RESULTS.md) |
| キャンセルの通知、待機とリセット、Interaction の後始末 | [CancellationObject](./CANCELLATION.md) |
| 期限到達時のキャンセルと処理結果の集約 | [CancellationScheduler](./CANCELLATION_SCHEDULER.md) |

型付き Context を Interaction に渡す契約は [Interaction の Context 型](../design-notes/TYPED_INTERACTION_CONTEXT.md#採用した契約)、
Result API の切り替えの経緯と検証結果は [新 Result API への移行記録](../design-notes/RESULT_API_MIGRATION.md) にあります。

## Standard

| 機能 | 参照先 |
| --- | --- |
| Console 入出力、設定とキャンセルの連携 | [Console](./CONSOLE.md) |
| ファイル・ディレクトリの永続化と派生用 API | [FileSystem](./FILESYSTEM.md) |
| 文字コードと Stream の所有権、テキスト形式の変換 | [SerializationSystem](./SERIALIZATION.md) |
| Profile、依存スコープ、System Flow の組み立て | [ライブラリ実装の詳細 — System Flow Builder](../LIBRARY_IMPLEMENTATION_DETAIL.md#system-flow-builder) |

依存スコープと寿命管理の設計理由は [System Flow Builder の設計](../SYSTEM_FLOW_BUILDER.md) を参照してください。
