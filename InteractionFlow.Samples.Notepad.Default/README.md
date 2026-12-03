# Notepad Default

[リファイン運用レポート](../InteractionFlow.Samples.Notepad.Core/REFINEMENT_REPORT.md)に、共通設計・通常版・Secure版の改善経過と設計上の所感をまとめています。

通常版のNotepadです。プロジェクト名を`InteractionFlow.Samples.Notepad`から`InteractionFlow.Samples.Notepad.Default`へ変更しました。

[Notepad.Core](../InteractionFlow.Samples.Notepad.Core/README.md)のデータ・Port契約・Interaction・SystemFlowを使い、
Consoleの入力と応答、ユーザー別のファイル保存を実装します。

## 実行と操作

```powershell
dotnet run --project InteractionFlow.Samples.Notepad.Default
```

入力・出力はUTF-8です。既定の`--auto`では、対話端末はカーソル版、入力または出力のリダイレクト時は行入力版を選びます。

```powershell
# 行入力版へ差し替える
dotnet run --project InteractionFlow.Samples.Notepad.Default -- --line

# カーソル版へ差し替える
dotnet run --project InteractionFlow.Samples.Notepad.Default -- --cursor
```

明示した`--cursor`は、リダイレクト時には案内して終了コード2を返します。
どちらの版も同じCoreのデータ・Port契約・Interaction・SystemFlowと、同じ保存処理を使います。

### 行入力版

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

### カーソル版

ログインと新規ノートIDは行入力です。メニュー・既存ノート・削除確認は矢印キーで選択し、Enterで確定します。
Home / End、PageUp / PageDownも使用できます。削除確認の初期値はNoです。
一覧は矢印キーでスクロールして、EnterまたはEscでメニューへ戻ります。

編集画面の`T |`はタイトル、それ以降の`  |`は本文です。文字を直接入力して編集します。

| キー | 操作 |
| --- | --- |
| 左右・上下 | 文字要素単位・行単位の移動 |
| Home / End | 行頭・行末へ移動 |
| Ctrl+Home / Ctrl+End | タイトル先頭・本文末尾へ移動 |
| PageUp / PageDown | 表示行数分を移動 |
| Enter | 本文を改行。タイトルでは本文の先頭へ移動 |
| Backspace / Delete | 文字要素を削除。本文の行境界では行を結合 |
| Tab | 空白4文字を挿入 |
| F2 / Ctrl+S | 保存。失敗時は下書きとカーソル位置を維持して編集へ戻る |
| Esc | 下書きを破棄してメニューへ戻る。メニューではアプリ終了 |
| Ctrl+Q | 下書きを破棄してアプリ終了。ノート選択・削除確認・一覧でも使用可能 |

タイトルと本文は、Backspace / Deleteで結合しません。画面外の行・長い行は縦横にスクロールします。
カーソル版では`/save`などの行入力用コマンドも通常の文字列として入力できます。
Ctrl+Cは編集中では取消、メニューでは終了です。
端末は24列・8行以上で使用してください。Ctrl+Sを端末が捕捉する場合はF2を使用します。
日本語・絵文字・結合文字の幅を文字要素単位で概算します。一部の文字の実際の幅は端末設定によって異なります。

## 実装と保存契約

| 実装 | 担当 |
| --- | --- |
| `ConsoleNotepadOperation` | Standardの行入力から、ユーザー・操作・対象・編集コマンドを取得 |
| `ConsoleNotepadReaction` | Coreの規則による状態反映と、StandardによるConsole出力 |
| `CursorNotepadOperation` / `CursorNotepadReaction` | 行入力版を継承し、選択・編集・描画をキー入力とカーソル制御へ差し替える |
| `CursorConsoleState` / `CursorEditCommand` | 内容を変更する前のキー変換と、反映成功後のカーソル・表示範囲の管理 |
| `CursorConsoleFrame` | Standardの画面・出力・環境Portによる描画。失敗時は後続の描画・キー入力を停止 |
| `FileNoteStorage` | 保存済みノートの一覧、存在確認、読み込み、作成・更新・削除 |
| `FileNoteStorageBase` | 通常版とSecure版が共有するPersistentEntryのキャッシュ・保存処理の基底。セッションに対応するPersistenceを派生型が提供 |
| `NoteFiles` | Keyとパスの変換、Standard FilePersistenceへの接続 |
| `NoteTextSerializer` | 先頭行をタイトル、残りを本文とするテキスト変換。借りたStreamを閉じない |
| `Program` | Functionと共通InteractionのDI登録、最初の状態とFlowContext、Ctrl+C、起動と終了コード |

UIの選択はProgramでOperationとReactionの登録を組として差し替えます。
NotepadConsoleStartupが文字コード・起動引数・リダイレクト時のUI選択を共通化し、
NotepadConsoleProfileがConsoleの標準接続・メニューと編集UI・共通Interactionを登録します。
セッション開始とノート保存の実装、実行スコープの生成・破棄は各Programが担当します。
カーソル版の両Functionは、同じスコープのCursorConsoleStateで編集中のカーソル・表示範囲を共有します。
一覧データは各Portの引数で受け取り、CursorConsoleStateには保持しません。
一覧の初期提示と入力中の再描画はCursorConsoleSelectionを使い、選択マーク・ラベル・操作案内を揃えます。
初回入力時にも描画するため、Operationは直前のReactionによる描画状態を前提にしません。
CursorEditCommandはCoreのEditCommandを継承し、内容変更は既存のSetTitle / SetTextへ委譲します。
カーソル移動やスクロールをCoreへ追加せず、内容の検証に成功した場合だけ端末側のカーソルも進めます。

既定の保存先は作業ディレクトリ配下の`NotepadData-v3/default`です。
環境変数`INTERACTIONFLOW_NOTEPAD_ROOT`を設定すると、そのディレクトリ配下の`default`を使います。
保存先は起動時に絶対パスへ確定します。

- 名前付きユーザー: `default/user-alice/note-shopping.note`
- Public: `default/public/note-shopping.note`（名前付きの`public`とは別）

作成では既存IDを上書きせず、更新・削除では既存対象を要求します。
保存はStandard FilePersistenceで一時ファイルへの出力を完了してから正式ファイルを配置します。
保存に失敗した場合は既存ファイルとキャッシュの確定内容を保持します。
StorageはPersistentEntryを所有し、取得・保存に成功した確定内容をセッション中に再利用します。
保存にはSaveAndUpdateを使い、成功時だけ確定内容を差し替えます。
保存・削除のI/Oは途中キャンセルせず完了を待ち、成立後は成功として返します。
結果表示に失敗しても、成立済みの保存・削除を巻き戻しません。
ユーザー切り替え・終了時はキャッシュとセッションを解放し、保存済みファイルは保持します。
取得済み内容への外部変更はキャッシュ解放後に反映します。一覧のIDと存在確認は毎回ファイルを参照します。

通常版のユーザー分けは整理のためのもので、認証・暗号化は行いません。
同じ保存先を複数プロセスで変更する用途や、旧形式からの自動移行は扱いません。
読み込み不能なノートは一覧で`[Unreadable]`と表示し、編集へ進まず、確認付き削除は可能です。

## 検証

```powershell
dotnet test InteractionFlow.Samples.Notepad.Tests/InteractionFlow.Samples.Notepad.Tests.csproj
```

共通フローのテストに加え、実ファイルで作成・更新の存在条件、ユーザー分離、読み込み不能、
途中の変換失敗による既存ファイルの保持、キャンセルと保存完了の関係を検証します。
実プロセスではCRUD・再起動・ユーザー切り替え・日本語と絵文字・本文のEOF破棄を確認します。
カーソル版はPortを差し替え、共通フローでの作成・編集、文字要素の移動・削除、上下・左右のスクロールとサイズ変更、
保存失敗時の再試行、描画失敗後の入力停止、キャンセル完了までの待機を検証します。
疑似端末では矢印選択、日本語入力、移動・削除、Escによる破棄とメニュー復帰・終了を確認しています。
実端末のIMEとCtrl+Cのイベント配送は、これらのテストとは別の確認対象です。
