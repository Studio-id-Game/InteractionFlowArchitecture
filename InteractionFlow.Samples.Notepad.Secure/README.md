# Notepad Secure

[リファイン運用レポート](../InteractionFlow.Samples.Notepad.Core/REFINEMENT_REPORT.md)に、共通設計・通常版・Secure版の改善経過と設計上の所感をまとめています。

[Notepad.Core](../InteractionFlow.Samples.Notepad.Core/README.md)のデータ・Port契約・Interaction・SystemFlowへ、
パスワード認証と暗号化保存を接続したサンプルです。
[Default版](../InteractionFlow.Samples.Notepad.Default/README.md)のメニュー・編集UIと、ノートのファイル保存の基本処理を再利用します。

## 実行と操作

```powershell
dotnet run --project InteractionFlow.Samples.Notepad.Secure
dotnet run --project InteractionFlow.Samples.Notepad.Secure -- --line
dotnet run --project InteractionFlow.Samples.Notepad.Secure -- --cursor
```

引数なし・`--auto`では、対話端末はカーソル版、入力または出力のリダイレクト時は行入力版です。
`--cursor`の明示指定はリダイレクト時に終了コード2を返します。
ノートの操作・編集キー・保存と取消はDefault版と共通です。

1. ユーザーIDを入力します。空行はPublic、`/exit`またはEOFはアプリ終了、`/cancel`は選び直しです。
2. 未登録なら新しいパスワードと確認入力、登録済みならパスワードを入力します。
3. 認証に成功すると、一覧・作成・編集・削除・ユーザー切り替えを実行できます。

対話端末のパスワードはキー入力を使い、`*`でマスクします。Backspaceで削除、Escでログイン取消、Ctrl+Qで終了です。
入力リダイレクト時は一行をパスワードとして受け取ります。この場合、コマンド文字列をパスワード内では解釈せず、EOFで終了します。
パスワードは空を受け付けず、UTF-16コード単位で1〜1024文字です。大小文字・前後の空白をそのまま区別します。
新規登録の確認不一致・認証失敗ではユーザー選択へ戻ります。
Ctrl+Cの接続、入力中のキャンセル、行入力でEnterが必要になる場合の扱いもDefault版と共通です。

## データとFunctionの分担

| 型 | 責務 |
| --- | --- |
| `SecretPassword` | パスワードのchar配列を所有し、Disposeでゼロクリア |
| `SecureSessionRequest` | SessionRequestを継承し、パスワードと新規登録時の確認入力を所有 |
| `SecureSession` | NotepadSessionを継承し、認証成功後のマスター鍵を所有・解放 |
| `SecureSessionOperation` | ユーザー入力を継承し、マスク付きパスワード・確認入力を追加 |
| `SecureSessionReaction` | 認証結果をNotepadStateへ反映し、成功・失敗を提示 |
| `SecureAccounts` | 認証情報の新規作成と既存の検証。鍵を内部キャッシュへ保持しない |
| `CredentialFiles` / `CredentialSerializer` | 認証情報を独立したファイルへ保存・変換 |
| `SecureNoteStorage` | 認証済みセッションを要求し、セッションごとの暗号化処理を共通のFileNoteStorageBaseへ接続 |
| `EncryptedNoteSerializer` | ファイルごとの鍵導出、AES-GCMの暗号化・復号・認証、平文バッファの消去 |

Coreのデータ・Port契約・フローは変更していません。Secure版はDefault版を参照して具体実装を再利用します。
起動オプションとメニュー・編集UIの登録には、Defaultと共通のNotepadConsoleStartup・NotepadConsoleProfileを使います。
SecureのProgramは認証・暗号化保存を登録し、実行スコープの生成・破棄を担当します。
FileNoteStorageBase基底を通じて、通常版とSecure版で保存・失敗の契約を共有します。ノートの確定内容はPersistentEntryにセッション中だけキャッシュし、切り替え・終了時に参照を解除します。
Secure版では通常のNotepadSessionを拒否し、有効なSecureSessionだけを使います。
暗号化処理はその呼び出しのセッションを明示的に受け取ります。現在の鍵を共有の可変フィールドへ切り替える構成にはしていません。

## 認証と保存形式

パスワードから16バイトのランダムsaltとPBKDF2-HMAC-SHA256（600,000反復）で32バイトのマスター鍵を導出します。
反復回数は[OWASPのPBKDF2-HMAC-SHA256の記述](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html#pbkdf2)を参照しています。
HKDF-SHA256でユーザー識別子と用途を区別した検証値を作り、一定時間比較で認証します。
パスワードとマスター鍵は保存しません。

認証情報は次の4行です。反復回数・長さ・形式を検証し、対応しない形式や破損を新規ユーザーとは扱いません。

```text
IFACCOUNT3
600000
Base64のsalt（16バイト）
Base64の検証値（32バイト）
```

ノートは保存ごとに16バイトのsaltと12バイトのnonceを再生成し、HKDF-SHA256でファイル鍵を導出してAES-256-GCMで暗号化します。
ユーザー識別子と形式を追加認証データへ含めます。鍵の用途は認証情報の検証と分離しています。
同じ鍵とnonceの再利用を避ける必要があることは[AesGcm.Encryptの契約](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.aesgcm.encrypt?view=net-10.0)を参照してください。

```text
[IFN3:4][salt:16][nonce:12][tag:16][ciphertext]
```

暗号化する平文はDefault版と同じタイトル・本文の意味を持ちますが、ファイル自体はテキストではありません。
認証タグの不一致、形式不正、サイズ上限超過は読み込み失敗として返します。
ファイルごとの鍵と平文byte配列は利用後に消去します。

## 保存先、寿命と失敗の契約

既定の保存先は作業ディレクトリ配下の`NotepadData-v3`です。
環境変数`INTERACTIONFLOW_NOTEPAD_ROOT`で基準ディレクトリを変更できます。

- 暗号化ノート: `secure/user-alice/note-shopping.note`
- 認証情報: `secure-accounts/user-alice.account`
- Public: `secure/public/`と`secure-accounts/public.account`

Publicにもパスワードを設定します。名前付きの`public`とは別のアカウントです。
通常版の`default`配下や旧形式のファイルとは保存先を分離し、自動移行しません。

- 誤パスワード、確認不一致ではセッションを開始せず、既存の認証情報・ノートを変更しません。
- 認証情報が破損・アクセス不能の場合に新規登録を試みません。認証情報が欠落していてノートが残る場合も、再登録せず復元を案内します。
- 新規登録要求とログイン要求を区別し、入力後に認証情報の存在が変わっていた場合は選び直しを求めます。
- 保存失敗では既存ファイルとキャッシュの確定内容を保持します。保存・削除は完了まで待ち、成立済みの結果を後続のキャンセルで取り消しません。
- 読み込み不能なノートは`[Unreadable]`として一覧に残し、編集による上書きへ進みません。確認付きの削除は可能です。
- 一時的な認証入力は開始Interactionが解放し、成功後の鍵はセッションが所有します。切り替え・終了時は共通フローがStorageのキャッシュを破棄してから鍵を消去します。
- キャッシュの利用前にもSecureSessionの有効性と所有ユーザーを検証します。取得済み内容への外部変更はキャッシュ解放後に反映します。

マスク入力用の一時char配列も、取消・例外を含め利用後に消去します。
.NETの不変な文字列（ノート本文やリダイレクトされたパスワード行）の消去は保証しません。
ファイル名・サイズなどのメタデータ秘匿、同一ユーザー内でのファイル名入れ替えや過去版への置換の検出、
OSのアクセス権設定、複数プロセスによる同時変更、パスワード変更・復旧はこのサンプルの範囲外です。

## 検証

```powershell
dotnet test InteractionFlow.Samples.Notepad.Tests/InteractionFlow.Samples.Notepad.Tests.csproj
```

実ファイル・実プロセスで、新規登録・再ログイン、誤パスワード、確認不一致、認証情報の破損・欠落、
暗号化CRUD・再起動・ユーザー切り替え・Publicの分離・改ざん検出・保存失敗時の既存内容保持を検証します。
秘密入力・セッション鍵の消去、通常セッションの拒否、マスク入力のBackspaceと非表示も確認します。
疑似端末では、マスク付き新規登録、カーソル編集、Ctrl+S保存、セッション切り替え、再認証後の復号表示と終了を確認しています。
実端末のIME、Ctrl+Cのイベント配送、端末固有のマスク表示はリダイレクト入力のテストとは別の確認対象です。
