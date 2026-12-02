# Notepad Default

通常版のNotepadです。プロジェクト名を`InteractionFlow.Samples.Notepad`から`InteractionFlow.Samples.Notepad.Default`へ変更しました。

[Notepad.Core](../InteractionFlow.Samples.Notepad.Core/README.md)のデータ・Port契約・Interaction・SystemFlowを使い、
Consoleの入力と応答、ユーザー別のファイル保存を実装します。

## 実行と操作

```powershell
dotnet run --project InteractionFlow.Samples.Notepad.Default
```

入力・出力はUTF-8です。対話端末・リダイレクト入力ともに行入力で操作します。

1. ユーザーIDを入力します。空行はPublic、`/exit`またはEOFは終了です。
2. メニューは番号または名前を入力します。`1`/`list`、`2`/`create`、`3`/`edit`、`4`/`delete`、`5`/`switch`、`0`/`exit`です。
3. 作成では新規ノートIDを入力します。編集・削除では一覧の番号（1から）またはIDを入力します。数値IDを明示するときは`id:123`のように入力します。
4. 編集画面では次のコマンドを使います。保存成功または取消でメニューへ戻ります。
5. 削除は`yes`で確定します。空行・`no`は削除しません。一覧はEnterで閉じます。

| 編集入力 | 動作 |
| --- | --- |
| `/title TEXT` | タイトルを置き換える。`/title`だけなら空タイトル |
| `/text TEXT` | 本文を一行の文字列で置き換える |
| `/text` | 複数行の本文を入力する。`.`だけの行で確定、`..`は`.`の行になる |
| `/save` | 作成・更新を保存する。失敗した場合は同じ下書きで再試行・取消が可能 |
| `/cancel` | 下書きを保存せずメニューへ戻る。複数行入力中も下書き全体を破棄 |
| `/exit`またはEOF | 下書きを保存せずアプリを終了する |

新規ID・既存対象の選択は空行または`/cancel`で取り消せます。メニューの空行・`/cancel`は終了です。
Ctrl+Cは、ログイン・メニューでは終了、編集中では保存せずメニューへの復帰になります。
Standardの行入力は読み取り完了を待つため、端末によってはCtrl+C後にEnterが必要です。

IDは前後の空白を除き、小文字へ統一します。英字・数字・`_`・`-`の1〜64文字です。
タイトルは改行なしの200文字以内、本文は1,048,576文字以内です（UTF-16コード単位）。
本文の改行はLFへ統一します。保存済みノートは、下書きの編集・取消だけでは変わりません。

## 実装と保存契約

| 実装 | 担当 |
| --- | --- |
| `ConsoleNotepadOperation` | Standardの行入力から、ユーザー・操作・対象・編集コマンドを取得 |
| `ConsoleNotepadReaction` | Coreの規則による状態反映と、StandardによるConsole出力 |
| `FileNoteStorage` | KeyからのEntry生成・所有、一覧、存在確認、読み込み、作成・更新・削除 |
| `NoteFiles` | Keyとパスの変換、Standard FilePersistenceへの接続 |
| `NoteTextSerializer` | 先頭行をタイトル、残りを本文とするテキスト変換。借りたStreamを閉じない |
| `Program` | Functionと共通InteractionのDI登録、最初の状態とFlowContext、Ctrl+C、起動と終了コード |

既定の保存先は作業ディレクトリ配下の`NotepadData-v3/default`です。
環境変数`INTERACTIONFLOW_NOTEPAD_ROOT`を設定すると、そのディレクトリ配下の`default`を使います。
保存先は起動時に絶対パスへ確定します。

- 名前付きユーザー: `default/user-alice/note-shopping.note`
- Public: `default/public/note-shopping.note`（名前付きの`public`とは別）

作成では既存IDを上書きせず、更新・削除では既存対象を要求します。
保存はStandard FilePersistenceで一時ファイルへの出力を完了してから正式ファイルを配置します。
保存に失敗した場合は既存ファイルとEntryの確定内容を保持します。
保存・削除のI/Oは途中キャンセルせず完了を待ち、成立後は成功として返します。
結果表示に失敗しても、成立済みの保存・削除を巻き戻しません。
ユーザー切り替え・終了時はメモリ上のEntryを解放し、保存済みファイルは保持します。

通常版のユーザー分けは整理のためのもので、認証・暗号化は行いません。
同じ保存先を複数プロセスで変更する用途や、旧形式からの自動移行は扱いません。
読み込み不能なノートは一覧で`[Unreadable]`と表示し、編集へ進まず、確認付き削除は可能です。

## 検証

```powershell
dotnet test InteractionFlow.Samples.Notepad.Tests/InteractionFlow.Samples.Notepad.Tests.csproj
```

共通フローのテストに加え、実ファイルで作成・更新の存在条件、ユーザー分離、読み込み不能、
途中の変換失敗による既存ファイル・Entryの保持、キャンセルと保存完了の関係を検証します。
実プロセスではCRUD・再起動・ユーザー切り替え・日本語と絵文字・本文のEOF破棄を確認します。
実端末のIMEとCtrl+Cのイベント配送は、このリダイレクト入力のテストとは別の確認対象です。
