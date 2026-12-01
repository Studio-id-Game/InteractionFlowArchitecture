<!--- ヘッダ・フッタのリンク表示文字列は、例外的な省略記法を維持する --->
[README](./../README.md) |
[Philosophy](./../docs/PHILOSOPHY.md) |
[計算モデルとして](./../docs/COMPUTATIONAL_MODEL.md) |
[ライブラリ実装](./../docs/LIBRARY_IMPLEMENTATION.md) |
[ライブラリ実装の詳細](./../docs/LIBRARY_IMPLEMENTATION_DETAIL.md) |

---

# Parrot

[設計ガイド](../docs/guides/INTERACTIONFLOW_DESIGN_GUIDE.md)に沿って再構築中です。
データ・Port契約・Interaction・SystemFlowを実装し、具体的な入出力を差し替えたテストで検証しています。
Console実装とProgramはこれから接続するため、プロジェクトはライブラリ形式です。

## 体験とフロー

選択 → 挨拶 → 入力と応答の反復 → 会話終了 → 選択、と進みます。
メニューで終了を選ぶとアプリを終えます。未知の選択や、履歴がない状態での再実行は案内して選び直します。
会話は通常、入力を3回繰り返し、`Parrot`を含む場合は6回繰り返して応答します。

| SystemFlow | 責務 |
| --- | --- |
| `ParrotApplication` | メニューと会話の実行を組み合わせ、継続・終了を判断する |
| `ConversationFlow` | 開始の応答と、一往復のInteractionを反復する |
| `TimedConversationFlow` | 共通の会話フローに時間制限を付け、終了を待つ |

Interactionは`SelectConversation`、`BeginConversation`、`ExchangeMessage`に分けています。
Contextから必要な値を取得し、Portへは値とCancellationTokenを明示的に渡します。

## プリセットとデータ

モードの違いを、会話設定・入力方法・終了条件として表します。

| プリセット | 入力 | 表示設定 | 挨拶 | 時間制限 |
| --- | --- | --- | --- | --- |
| Parrot | 手動 | 通常 | 標準 | なし |
| ParrotAuto | 自動 | 通常 | 標準 | なし |
| ParrotAutoAndKill | 自動 | 通常 | 標準 | 10秒 |
| ParrotColorful | 手動 | 色付き | 標準 | なし |
| ParrotCustomGreeting | 手動 | 通常 | 個別設定 | なし |

`ConversationPreset`は不変の設定です。`Conversation`は一回の会話の状態と応答の規則を持ち、
`ParrotMessage`として表示内容と抽象的な表示設定を生成します。
Consoleの色、文字送り、番号・名前・空入力などの入力表記は、具体的なFunctionの実装時に決めます。

`RepeatLast`はプリセットではなく`MenuChoice`の一種です。
`ParrotMenu`が選択時に前回のプリセットへ解決するため、会話フローは再実行かどうかを意識しません。
再実行でも新しい`Conversation`を作り、以前の終了状態を持ち越しません。

前回の選択はアプリの実行中だけ保持する一つの値です。
Keyによる生成・取得・削除の管理は必要ないため、今回はStorageを設けません。
Programが`ParrotMenu`を用意してContextへ登録し、各会話はSystemFlowが生成する想定です。

## Port契約

- `IMenuOperation`：プリセットの一覧を受け取り、選択・再実行・終了・未知の入力を返す。
- `IMenuReaction`：選択肢を提示し、`ParrotMenu.Apply`による状態変更と案内を提示する。
- `IConversationOperation`：指定された入力方法で、発話または会話終了を受け取る。
- `IConversationReaction`：挨拶を提示し、`Conversation.Respond`による状態変更と応答を提示する。

各Reactionの完了は、要求された提示処理が完了したことを表します。
失敗したReactionの終了結果はそのまま返し、後続の入力・応答へ進みません。
入力・出力の実装はCancellationTokenに協調し、返却後に処理や状態更新を残さない契約です。

通常の終了はデータとフローで表します。時間制限の予約は`TimedConversationFlow`だけが所有します。
期限到達時は進行中のInteractionがキャンセル処理で会話を終了状態にし、
CoreのSchedulerが実行の終了を待ってからメニューへ戻ります。
通常会話はSchedulerを作りません。キャンセル通知自体が失敗した場合は、Schedulerの失敗を例外として伝播します。

## 外部環境から独立した検証

```bash
dotnet test InteractionFlow.Samples.Parrot.Tests
```

プリセットごとの設定の受け渡し、応答の規則、前回選択、会話状態の寿命、
失敗時の進行停止、時間制限時の入力終了と次の会話への復帰を検証しています。

## 旧実装の参照

削除前の実装はコミット`9ad005f`に残っています。例えば、次のコマンドで確認できます。

```bash
git show 9ad005f:InteractionFlow.Samples.Parrot/Interactions/TalkToParrot.cs
```

---

<!--- ヘッダ・フッタのリンク表示文字列は、例外的な省略記法を維持する --->
[README](./../README.md) |
[Philosophy](./../docs/PHILOSOPHY.md) |
[計算モデルとして](./../docs/COMPUTATIONAL_MODEL.md) |
[ライブラリの実装](./../docs/LIBRARY_IMPLEMENTATION.md) |
[ライブラリ実装の詳細](./../docs/LIBRARY_IMPLEMENTATION_DETAIL.md) |
