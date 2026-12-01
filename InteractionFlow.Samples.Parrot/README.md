<!--- ヘッダ・フッタのリンク表示文字列は、例外的な省略記法を維持する --->
[README](./../README.md) |
[Philosophy](./../docs/PHILOSOPHY.md) |
[計算モデルとして](./../docs/COMPUTATIONAL_MODEL.md) |
[ライブラリ実装](./../docs/LIBRARY_IMPLEMENTATION.md) |
[ライブラリ実装の詳細](./../docs/LIBRARY_IMPLEMENTATION_DETAIL.md) |

---

# Parrot

[設計ガイド](../docs/guides/INTERACTIONFLOW_DESIGN_GUIDE.md)に沿って、データ・Port契約・Interaction・SystemFlowを先に設計し、Consoleの具体実装を接続したサンプルです。
会話の設定を変えながら、共通のフローを実行します。

## 実行と操作

```bash
dotnet run --project InteractionFlow.Samples.Parrot
```

- メニューでは`0`〜`4`またはプリセット名を入力します。名前は大文字・小文字を区別しません。
- `5`または`RepeatLast`で前回のプリセットを実行します。
- 手動会話では一行ずつ入力します。空白だけの行またはEOFで会話を終えます。
- メニューの空白だけの行・EOF・Ctrl+Cはアプリ終了、会話中のCtrl+Cはメニューへの復帰です。端末によっては、入力待ちのキャンセル後にEnterが必要です。
- 自動会話は0.5秒ごとに発話します。`ParrotAutoAndKill`は10秒で会話を終えます。
- 色付きモードはParrotのメッセージをCyanで表示します。色の適用と復元はStandardのConsole実装が担当します。

## 体験とフロー

選択 → 挨拶 → 入力と応答の反復 → 会話終了 → 選択、と進みます。
メニューで終了を選ぶとアプリを終えます。未知の選択や、履歴がない状態での再実行は案内して選び直します。
会話は通常、入力を3回繰り返し、`Parrot`を含む場合は6回繰り返して応答します。

| SystemFlow | 責務 |
| --- | --- |
| `ParrotApplication` | メニューと会話の実行を組み合わせ、継続・終了を判断する |
| `ConversationFlow` | 開始の応答と、一往復のInteractionを反復し、設定に応じた時間制限を管理する |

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
Consoleの色や、番号・名前・空入力などの入力表記は、具体的なFunctionで扱います。
この実装では文字送りを行わず、一行単位で表示します。

`ParrotMenu.RepeatLast`はプリセットではなく、メニュー内部の`ParrotMenu.Choice`の一種です。
各選択は自身の`Apply`でメニューのprivateな状態を更新し、案内を生成します。
`RepeatLast`自身が前回のプリセットへ解決するため、会話フローは再実行かどうかを意識しません。
選択ごとの処理を追加しても、共通の型分岐を変更する必要はありません。
再実行でも新しい`Conversation`を作り、以前の終了状態を持ち越しません。

前回の選択はアプリの実行中だけ保持する一つの値です。
Keyによる生成・取得・削除の管理は必要ないため、今回はStorageを設けません。
Programが`ParrotMenu`を用意してContextへ登録し、各会話はSystemFlowが生成します。

## Port契約

- `IMenuOperation.ReadMenuChoiceAsync`：プリセットの一覧を受け取り、選択・再実行・終了・未知の入力を返す。
- `IMenuReaction.ShowMenuAsync`：選択肢を提示する。
- `IMenuReaction.ApplyMenuChoiceAndShowResultAsync`：選択の`Apply`による状態変更と、その結果の案内を提示する。
- `IConversationOperation.ReadConversationInputAsync`：指定された入力方法で、発話または会話終了を受け取る。
- `IConversationReaction.ShowConversationGreetingAsync`：会話の挨拶を提示する。
- `IConversationReaction.ApplyConversationInputAndShowResponseAsync`：`Conversation.Respond`で入力を状態へ反映し、応答を提示する。

各Reactionの完了は、要求された提示処理が完了したことを表します。
失敗したReactionの終了結果はそのまま返し、後続の入力・応答へ進みません。
入力・出力の実装はCancellationTokenに協調し、返却後に処理や状態更新を残さない契約です。

通常の終了はデータとフローで表します。時間制限の予約は`ConversationFlow`が設定に応じて所有します。
期限到達時は進行中のInteractionがキャンセル処理で会話を終了状態にし、
CoreのSchedulerが実行の終了を待ってからメニューへ戻ります。
通常会話はSchedulerを作りません。キャンセル通知自体が失敗した場合は、Schedulerの失敗を例外として伝播します。

## Consoleへの接続

`ConsoleParrotOperation`が選択・手動入力・自動入力を、`ConsoleParrotReaction`が状態変更と提示を担当します。
Programで`ConsoleProfile.Default`と各Port実装を登録し、アプリ全体のContextにCtrl+Cを接続します。
StandardのConsole Portが要求する`IFlowContext`は具体実装内で用意し、
入力では渡されたCancellationTokenを接続します。アプリ側のPortには必要な値とCancellationTokenだけを渡します。

## 外部環境から独立した検証

```bash
dotnet test InteractionFlow.Samples.Parrot.Tests
```

プリセットごとの設定の受け渡し、応答の規則、前回選択、会話状態の寿命、
失敗時の進行停止、時間制限時の入力終了と次の会話への復帰を検証しています。
Console接続は、入力表記の解釈、キャンセルの受け渡し、出力完了までのContext保持、色指定も検証します。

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
