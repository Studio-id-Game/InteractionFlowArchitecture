<!--- ヘッダ・フッタのリンク表示文字列は、例外的な省略記法を維持する --->
[README](./README.md) |
[Philosophy](./docs/PHILOSOPHY.md) |
[計算モデルとして](./docs/COMPUTATIONAL_MODEL.md) |
[ライブラリ実装](./docs/LIBRARY_IMPLEMENTATION.md) |
[ライブラリ実装の詳細](./docs/LIBRARY_IMPLEMENTATION_DETAIL.md) |

---

# Interaction Flow Architecture　<a id="top"></a>

<p align="center">
    <img
        src="./docs/icon/icon_flat.svg"
        alt="Interaction Flow Architecture icon"
        width="128"
    >
</p>

<p align="center">
    <i>
        Interaction shapes Context, <br>
        and Context shapes Interaction.
    </i>
</p>

<br>

<p align="center">
    このアーキテクチャは、<br/>
    開発対象となるシステムを「コードやレイヤーの塊」として見るだけではなく、<br/>
    <b>「ユーザーとシステムの境界で生まれる相互作用」と「循環する文脈」</b> をコード表現に落とし込み、<br/>
    ユーザー体験を直接設計するためのアーキテクチャです。
</p>

## この README の構成

- [パッケージとインストール](#packages)
  - 提供しているパッケージの役割と、標準的な導入方法を確認します。
- [ビジョン](#vision)
  - Interaction Flow Architecture が解決したい課題と、中心となる概念を説明します。
- [Context Loop & System Flow](#context-loop-system-flow)
  - 具体例を通して、ユーザーとシステムの相互作用が連続し、ユーザー体験を形作る仕組みを説明します。
- [はじめに](#getting-started)
  - 最小サンプルの実装と実行を通して、ライブラリの基本的な使い方を確認します。
- [Interaction Flow を支える三つの視点](#three-perspectives)
  - Philosophy、計算モデル、ライブラリ実装という三つの視点から、設計への理解を深めます。

そのほか、[サンプル解説](#examples)、[ロードマップ](#roadmap)、[資料まとめ](#references) も掲載しています。

---

# パッケージとインストール <a id="packages"></a>
> Interaction Flow for C#

このリポジトリは、Interaction Flow Architecture を C# / .NET で実装するための、
ベースライブラリやAnalyzerのパッケージ、サンプルプログラム等を提供しています。

まず使い始めたい場合はこの章や [はじめに](#getting-started) から、設計やコンセプトを理解したい場合は [ビジョン](#vision) から読み進めてください。

`Core`、`Standard`、`Samples` の詳細な責務と更新方針は [.Core/.Standard/.Samples それぞれの役割](./docs/RoleOfMainProjects.md) を参照してください。

## 基本導入

公開版から始める場合は、標準実装を含む [Standard](#standard) をインストールします。
Core だけを使う構成と、Analyzer を追加する手順も各パッケージの節にあります。

このチェックアウトと同じ版のパッケージを使うプロジェクト設定例です。
各パッケージの公開状況は NuGet Gallery で確認できます。
[Standard](https://www.nuget.org/packages/InteractionFlow.Standard) · [Core](https://www.nuget.org/packages/InteractionFlow.Core) · [Analyzer](https://www.nuget.org/packages/InteractionFlow.Analyzers)

```xml
<ItemGroup>
  <PackageReference Include="InteractionFlow.Standard" Version="0.5.0" />
  <PackageReference Include="InteractionFlow.Analyzers" Version="0.5.0" PrivateAssets="all" />
</ItemGroup>
```

Analyzer を有効にするには、対象の C# ファイルに適用される `.editorconfig` に次の設定を追加します。

```ini
[*.cs]
interactionflow_enabled = True
```

## Core
- `InteractionFlow.Core` は、アーキテクチャ概念を定義する最小パッケージです。
- Target Framework: `netstandard2.1` 以上
- Installation:
  ```bash
  dotnet add package InteractionFlow.Core
  ```

Core に含まれる主な概念と契約は以下の通りです。

- Context と、System 側で扱う文脈値
- Interaction と System Flow の実行・組み立て
- Operation、Reaction、Storage、Silent External の Port
- 処理の成功・失敗を表す Result と、反応・フローの終了結果
- キャンセルの通知と実行の寿命管理

各 API の契約と使い方は [API リファレンス](./docs/api/README.md) を参照してください。

## Standard

- `InteractionFlow.Standard` は、Core に現実のユースケースで扱いやすい機能を加えた標準パッケージです。
- Target Framework: `netstandard2.1` 以上
- Installation:
  ```bash
  dotnet add package InteractionFlow.Standard
  ```

ファイル・ディレクトリへの永続化は [FileSystem](./docs/api/FILESYSTEM.md)、形式変換の文字コードと Stream の契約は
[SerializationSystem](./docs/api/SERIALIZATION.md) を参照してください。
Parrot と Notepad は [現行の Console API](./docs/api/CONSOLE.md) の利用例です。

## Analyzer
- `InteractionFlow.Analyzers` は、Interaction Flow Architecture のルールを検査する Roslyn Analyzer です。
- Target Framework: `netstandard2.0` 以上
- Installation:
  ```bash
  dotnet add package InteractionFlow.Analyzers
  ```
- 有効化には [基本導入の `.editorconfig` 設定](#基本導入) を使います。

**より強力なアーキテクチャ支援を受けるために導入を推奨します。**<br>
（参照元のプロジェクトに Analyzer の依存を伝播させないため、`PrivateAssets="all"` の指定を推奨）


## Samples

CLI でのビルド・テスト・サンプル実行には、[`global.json`](./global.json) の条件を満たす .NET 10 SDK を使用します。
Visual Studio でソリューションを開く場合は、Visual Studio 2026 以降のうち、指定 SDK に対応するバージョンを使用します。
[.NET SDK と Visual Studio の対応表](https://learn.microsoft.com/dotnet/core/porting/versioning-sdk-msbuild-vs)

- `InteractionFlow.Samples.*` は、Architecture の使い方を具体例として確認するためのプロジェクト群です。
- 個別サンプルの目的と読み方は [サンプル解説](#examples) にまとめています。
- パッケージとしての公開はありません。ソリューションからビルドして実行してください。
  ```bash
  # Build InteractionFlow
  dotnet build InteractionFlow.slnx

  # Run InteractionFlow.Samples.*
  dotnet run --project InteractionFlow.Samples.HelloDoor
  dotnet run --project InteractionFlow.Samples.HelloDoor.Lock
  dotnet run --project InteractionFlow.Samples.Parrot
  dotnet run --project InteractionFlow.Samples.Notepad
  dotnet run --project InteractionFlow.Samples.Notepad.Secure
  dotnet run --project InteractionFlow.Samples.Raylib
  dotnet run --project InteractionFlow.Samples.EscapeGame
  ```

入力・描画ループと非同期処理の接続例は [Raylib counter](./InteractionFlow.Samples.Raylib/README.md) を参照してください。
ライブラリ利用時の基本方針と、フロー・データの設計手順は、[InteractionFlowの設計ガイド](./docs/guides/INTERACTIONFLOW_DESIGN_GUIDE.md)を参照してください。
状態とターン進行、提示待機、ポーズ・再開の接続例は [Turn-based escape](./InteractionFlow.Samples.EscapeGame/README.md) を参照してください。

## Others

- `InteractionFlow.PackageInstallCheck` は、リポジトリ運用のための補助プロジェクトです。

---

# ビジョン <a id="vision"></a>

## なぜ、新しいアーキテクチャが必要なのか？

> <I>「ユーザー体験」をクリーンに保つための制約を持ったアーキテクチャ。</I>

レイヤードアーキテクチャやクリーンアーキテクチャは、コードの依存方向や責務分離を整理する強力な考え方です。一方で、これらのアーキテクチャモデルは、モデル上の要素と実際のコードとの対応関係を強くは定めません。

そのため、設計上の境界とコード上の境界の一致を継続的に保証することは難しく、両者の間に乖離が生じる可能性があります。また、同じ名称や図を共有していても、開発者ごとに異なる対応関係を想定できるため、解釈の余地が設計の自由度としてだけでなく、認識の曖昧さとしても現れます。

特に、対話的な UI、ゲームループ、エージェントなど、複雑な入力と出力を持つシステムでは、処理が複数のレイヤーを横断しながら、継続的に状態を更新し、次の振る舞いを形成します。そのため、アーキテクチャモデル上の責務分割だけでは、実際のコードがどのような実行フローを形成するのかを十分に表現できず、コードとモデルの対応関係はさらに曖昧になります。

また、このようなインタラクティブなシステムの開発において、開発者が本当に設計したいものは、「どのクラスをどのレイヤーに置くか」だけではありません。ユーザーが何を行い、システムがそれをどう受け取り、その結果として文脈がどう変化し、次の相互作用がどのように形づくられるかという、相互作用の流れによる「ユーザー体験（UX）」そのものです。

Interaction Flow Architecture は、レイヤー構造による責務分離を維持しながら、相互作用をコード上の基本単位として設計します。これにより、モデルとコードの対応関係を明確に保ちつつ、ユーザーとシステムの間に生まれる相互作用の流れ＝「ユーザー体験」を、そのままコードとして記述できます。

このアーキテクチャでは、コードを実行した結果としてユーザー体験が生まれるのではなく、コードそのものがユーザー体験の設計言語になります。

Interaction Flow Architecture は、単なるコードの整理規則ではありません。**「ユーザー体験」をクリーンに保つための制約を持ったアーキテクチャ** です。

## コアコンセプト

> <I>相互作用が文脈を形作り、文脈が相互作用を形作る。</I>

Interaction Flow Architecture では、
ユーザーとシステムの相互作用を `Interaction`、
両者がその時点で共有する状況や、その状況が次のやり取りに持つ意味を `Context` として捉えます。
そして、相互作用が文脈を更新し、新しい文脈が次の相互作用に影響する過程の繰り返し、すなわち `Context Loop` としてシステムを表現します。

```text
Context -> Interaction -> next Context -> next Interaction -> ...
```

このアーキテクチャでは、次の言葉を共通言語として使います。

### 基本概念:

| <div style="width: 110px;">名称</div> | 対象 |
| --- | --- |
| `User` |  System と相互作用する主体。人間だけでなく、ロボット、AI エージェント、動物など、様々な主体を含む。 |
| `Context` | ある時点で `User` と `System` が共有する「現在」。次の相互作用に文脈を与える。 |
| `System` | `User` と相互作用する開発対象。`Context` を介して `User` の行為に反応し、動作する。 |
| `Context Loop` | Interaction によって `Context` が移り変わり続ける過程。`User` と `System` の関係の歴史を表す。 |
| `System Flow` | `Context Loop` の一環として、一つ以上の相互作用を通じて `System` が `User` との関係を構築するための単位。|
| `Interaction` | `Context Loop` の一環として、`System` が内部の目的を達成するための相互作用の単位。|

### 実装概念:

| <div style="width: 110px;">名称</div> | 対象 |
| --- | --- |
| `Domain` | `System` の前提となる、外部に依存しないデータ構造や動作の定義。 |
| `External` | UI、DB、ファイルシステム、OS、外部サービスなど、具体的な実行環境。 |
| `Function` | `Interaction` から呼び出される機能の単位。|
| `Function Port` | `Interaction` が扱う `Function` の抽象。|
| `Function External` | `Interaction` が扱う `Function` の実装。`External` に依存出来る。|
| `Operation` | `Function` の一種。`User` が操作できる入力を受け付ける機能。 |
| `Reaction` | `Function` の一種。`User` が観測できる反応を提供する機能。 |
| `Storage` | `Function` の一種。Keyを種として値を生成・保持し、その存在と寿命を管理する機能。 |
| `Silent External` | `Function` の一種。`User` との相互作用やデータの記録を目的とせず、外部環境と情報をやり取りする機能。 |

#### アーキテクチャの全体図:

![Interaction Flow Architecture overview](./docs/img/InteractionFlowArchitecture_Overview.svg)

代替テキスト: [Interaction Flow Architecture - Overview Context](./docs/img/InteractionFlowArchitecture_Overview.context.md)

---
<br/>

# Context Loop & System Flow <a id="context-loop-system-flow"></a>

## Context Loop の具体例

> <I>さぁ、ドアを開けて。</I>

最小の Context Loop は、ドアの例で考えると直感的です。

🚪 ドアを開閉する (Open / Close the Door)
```text
# ドアの Context Loop

1. Operation : User がドア（System）を操作する（Open / Close）
2. Reaction : その操作と、ドアの開閉状態を参照して…
     case A : ドアが Close で入力が Open なら、ドアを開ける
     case B : ドアが Open で入力が Open なら、ドアはすでに開いている
     case C : ドアが Open で入力が Close なら、ドアを閉める
     case D : ドアが Close で入力が Close なら、ドアはすでに閉まっている
3. ドアの開閉状態を引き継いだまま、(1.)に戻る
```

最初の `Open` でドアが開くと、次の `Open` では「すでに開いている」という反応が返ります。
システムは開閉状態を引き継ぎ、ユーザーは応答を手がかりに、次にどんな操作をするか判断できます。
こうして、ある Interaction で更新された Context が次の Interaction に影響します。

この例では Operation と Reaction を一つずつ組み合わせた Interaction を、System Flow が繰り返します。
実際の組み立て方は [Hello Door](#hello-door) で確認できます。

## User から見た Context Loop & System Flow

> <I>User は、System との関係を構築する。</I>

User は、ドアの Context Loop を次のように体験します。

1. ドア（System）を見つける
2. ドアの操作（Operation）を実行する
3. 操作の結果を表す反応（Reaction）を受け取る
4. (2.)と(3.)を繰り返すことで、ドアの状態（Context）を理解しながら操作できるようになる

特に、(4.) で経験する Context Loop によって、User はドア（System）との関係を構築します。
これこそが、System Flow が「System が User との関係を構築するための単位」である理由と目的です。

また、(2.) Operation と (3.) Reaction は User と System で実行・観測する立場が反転します。
- User は Operation を実行し、System は User の Operation を受け取る
- System は Reaction を実行し、User は System の Reaction を受け取る

## 開発者から見た Context Loop & System Flow

> <I>開発者は、User との関係をデザインする。</I>

開発者は、ドアの Context Loop を次のように設計します。

以下はこの例の説明順です。利用設計では、フロー（Port契約を含む）とデータを具体的なFunction実装に先立って設計し、
双方を往復して調整します。判断基準は[設計ガイド](./docs/guides/INTERACTIONFLOW_DESIGN_GUIDE.md)を参照してください。

1. ドア（System）の状態（Context）を定義する
2. ドアの操作（Operation）を定義する
3. ドアの反応（Reaction）を定義する
4. 操作と反応を組み合わせて、ドアの相互作用（Interaction）を実装する
5. Interaction を組み合わせて、ドアと User との関係（System Flow）をデザインする

特に、(5.) でデザインする System Flow の実装は、Context Loop における System 側の実行を構成します。
その実行が User の行動と組み合わさることで、User が体験する Context Loop が実現されます。

![Interaction Flow Architecture flow diagram](./docs/img/InteractionFlowArchitecture_FlowDiagram.svg)

代替テキスト: [Interaction Flow Architecture - Flow Diagram Context](./docs/img/InteractionFlowArchitecture_FlowDiagram.context.md)

## 共有される Context Loop & System Flow

> <I>Context Loop と System Flow によって、開発者 / System / User が同じ世界を共有する。</I>

開発者がデザインした System Flow は、System 側の実行として Context Loop の一部を構成します。
その実行と User の行動が Context を介して組み合わさることで、Context Loop は、開発者 / System / User が同じ世界を共有するための共通モデルとなります。

- 開発者は、System Flow をデザインし、Context Loop における System 側の実行を構成する
- System は、System Flow を実行し、Context Loop を進める相互作用を提供する
- User は、その相互作用に応じて行動し、Context Loop を体験する

冒頭で、インタラクティブなシステムの開発において、開発者が本当に設計したいものは「ユーザー体験」であると述べました。

ここで述べた Context Loop こそが、実行モデルとしての「ユーザー体験」であり、その System 側の実行を構成する System Flow のデザインが、「ユーザー体験の設計」となります。**System Flow のデザインによって、開発者がユーザー体験を直接設計できるようになる** ことが、Interaction Flow Architecture の最大の利点です。

---

# はじめに <a id="getting-started"></a>

<a id="hello-door-"></a>

## Hello Door 🚪 <a id="hello-door"></a>

Hello Door は、最初の Context Loop を理解するための最小例です。単なる Hello World ではなく、User が System へ入る最小の入口 (Entrance) として扱います。

```text
Context:
  Door is closed

Interaction:
  Operate the Door

Operation:
  User inputs "Open"

Reaction:
  "The door opened."

Updated Context:
  Door is open
```

このサンプルでは、Operation と Reaction を Console 外部依存として実装し、`Program` クラスから SystemFlow を実行します。
以下に [HelloDoor のソース](./InteractionFlow.Samples.HelloDoor) をファイルごとに掲載します。
実行も組み立ても、リポジトリのルートで [開発要件](#samples) を満たす .NET SDK を使って行います。

### 既存サンプルを実行する

```bash
dotnet run --project InteractionFlow.Samples.HelloDoor
```

### 掲載コードから組み立てる

Standard へのプロジェクト参照を追加すると、チェックアウト中の Standard と Core を使えます。

```bash
dotnet new console --framework net10.0 --output HelloDoorTutorial
dotnet add HelloDoorTutorial/HelloDoorTutorial.csproj reference InteractionFlow.Standard/InteractionFlow.Standard.csproj
```

下の 9 ファイルを表示名のパスで `HelloDoorTutorial` 内に保存し、生成済みの `Program.cs` は Step 9 のコードで置き換えます。
Step 9までのファイルを保存したら、`dotnet run --project HelloDoorTutorial`を実行します。

### 実装

[設計ガイドの進め方](./docs/guides/INTERACTIONFLOW_DESIGN_GUIDE.md#設計の進め方)に沿って、
体験とデータを考え、SystemFlow・Interaction・Port契約で流れを実装してから、Consoleへ接続します。
途中で必要な状態や契約が見つかったら、先に考えたデータと照合して調整します。

#### Step 1. ユーザーに提供する体験を決めます。

閉じたドアから始め、ユーザーは開く・閉じる・先へ進む操作を選べるものとします。
操作に対して現在の状態に応じた応答を返し、ドアが開いているときに先へ進むと体験を終了します。

| 操作 | 状態の変化と応答 |
| --- | --- |
| Open / Close | 開閉状態を変え、結果を伝える。すでにその状態なら、そのことを伝える |
| 先へ進む | ドアが開いていれば終了し、閉じていれば開けるよう案内する |
| その他 | 状態を変えず、利用できる操作を案内する |

まだ入力手段や表示先は決めず、何を受け取り、どう応え、いつ終わるかを整理します。

#### Step 2. 操作・状態・対象自身の規則をデータとして実装します。

`DoorCommand`はユーザーの操作を表します。ここでは、開く・閉じる・先へ進むという操作の意味を定義します。
どのキーや文字列で操作するかは、後から具体的なOperationで決めます。

<details>
<summary><code>Entities/DoorCommand.cs</code> のコードを表示</summary>

```csharp
namespace InteractionFlow.Samples.HelloDoor.Entities
{
    public class DoorCommand(DoorCommand.Kind action)
    {
        public enum Kind
        {
            Open,
            Close,
            Exit,
            Unknown,
        }

        public Kind Action { get; } = action;
    }
}
```

</details>

`DoorState`は開閉状態と終了要求を保持します。`ApplyCommand`は操作を適用し、結果のメッセージを返します。
ドアが開いているときだけ`ExitRequested`を立てることで、終了できる条件を対象自身の規則として表します。
ここまではConsole APIなどの外部機能に依存しない実装です。

<details>
<summary><code>Entities/DoorState.cs</code> のコードを表示</summary>

```csharp
namespace InteractionFlow.Samples.HelloDoor.Entities
{
    public class DoorState
    {
        public bool IsOpen { get; set; }

        public bool ExitRequested { get; set; }

        public virtual string ApplyCommand(DoorCommand command)
        {
            if (IsOpen)
            {
                switch (command.Action)
                {
                    case DoorCommand.Kind.Open:
                        return "The door is already open.";

                    case DoorCommand.Kind.Close:
                        IsOpen = false;
                        return "The door closed.";

                    case DoorCommand.Kind.Exit:
                        ExitRequested = true;
                        return "Welcome to the world of Interaction Flow! Enjoy your adventure!";
                }
            }
            else
            {
                switch (command.Action)
                {
                    case DoorCommand.Kind.Open:
                        IsOpen = true;
                        return "The door opened.";

                    case DoorCommand.Kind.Close:
                        return "The door is already closed.";

                    case DoorCommand.Kind.Exit:
                        return "You need to open the door to exit!";
                }
            }

            return "Use Open or Close.";
        }
    }
}
```

</details>

#### Step 3. 状態の所有・寿命とStorage化の要否を考えます。

この例では、一回の実行で一つのドアを扱います。`Program`が`DoorState`を生成し、
実行中は同じ状態をContextから提供し続ける構成にします。
Keyで対象を識別して生成・取得・削除する要件はないため、今回はStorageを設けません。

#### Step 4. SystemFlowで体験の進行を実装します。

一回のやり取りを`OperateDoor`として繰り返し、終了要求が成立したら反復を終えます。
失敗した終了結果が返った場合も継続せず、その結果を呼び出し元へ返します。
`OperateDoor`の内部は次の手順で定義します。

ここで、対象の規則による終了の成立を、フローから確認する必要があると分かります。
Step 2の`DoorState.ExitRequested`と照合すると、対象が終了条件を判定し、SystemFlowが反復を終える分担になります。

<details>
<summary><code>SystemFlows/DoorSystemFlow.cs</code> のコードを表示</summary>

```csharp
using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.SystemFlows;
using InteractionFlow.Samples.HelloDoor.Entities;
using InteractionFlow.Samples.HelloDoor.Interactions;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.HelloDoor.SystemFlows
{
    public sealed class DoorSystemFlow(OperateDoor operateDoor)
        : SystemFlow<IFlowContext>(operateDoor)
    {
        protected override async Task<InteractionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            InteractionEnd end;

            while (true)
            {
                end = await operateDoor.ExecuteAsync(context);

                if (end.HasException)
                {
                    break;
                }

                if (context.GetRequired<DoorState>().ExitRequested)
                {
                    break;
                }
            }

            return end;
        }
    }
}
```

</details>

#### Step 5. Interactionで一回のやり取りを実装します。

`DoorState`をContextから取得し、Operationから受け取った`DoorCommand`とともにReactionへ渡します。
状態の検索はここで行い、Functionには必要な値を引数で渡します。

この流れから、必要な機能は「操作をコマンドとして受け取ること」と
「状態とコマンドから応答を実現すること」だと分かります。次の手順で、それぞれをPortとして定義します。

<details>
<summary><code>Interactions/OperateDoor.cs</code> のコードを表示</summary>

```csharp
using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.HelloDoor.ExternalPorts;
using InteractionFlow.Samples.HelloDoor.Entities;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.HelloDoor.Interactions
{
    public sealed class OperateDoor(
        IDoorOperation operation,
        IDoorReaction reaction,
        IExceptionPort<Exception> exceptionPort,
        ICancellationPort cancellationPort)
        : Interaction(exceptionPort, cancellationPort, operation, reaction)
    {
        protected override async ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var state = context.GetRequired<DoorState>();
            var command = await operation.ReadDoorCommandAsync();
            return await reaction.ReactDoorAsync(state, command);
        }
    }
}
```

</details>

#### Step 6. 必要な機能をPort契約として定義します。

`IDoorOperation`は操作を`DoorCommand`として返します。入力元の選択は具体的な実装へ委ねます。

<details>
<summary><code>ExternalPorts/IDoorOperation.cs</code> のコードを表示</summary>

```csharp
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.HelloDoor.Entities;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.HelloDoor.ExternalPorts
{
    public interface IDoorOperation : IOperationPort
    {
        ValueTask<DoorCommand> ReadDoorCommandAsync();
    }
}
```

</details>

`IDoorReaction`は`DoorState`と`DoorCommand`を受け取り、状態への適用とユーザーへの応答を行います。
`ReactionEnd`は、その反応の終了結果です。

<details>
<summary><code>ExternalPorts/IDoorReaction.cs</code> のコードを表示</summary>

```csharp
using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.HelloDoor.Entities;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.HelloDoor.ExternalPorts
{
    public interface IDoorReaction : IReactionPort
    {
        ValueTask<ReactionEnd> ReactDoorAsync(DoorState state, DoorCommand command);
    }
}
```

</details>

フローとデータを照合すると、操作の受け渡し、状態を更新する規則、応答、反復の終了条件がつながっています。
具体的な入力・表示を実装する前に、ここまでの6ファイルでフローとデータをコードにできました。
この時点で、生成済みの`Program.cs`を残したままビルドして、型と呼び出しの整合を確認できます。

```bash
dotnet build HelloDoorTutorial
```

#### Step 7. OperationをConsoleへ接続します。

ここから具体的なFunctionを実装します。Consoleから入力を読み取り、文字列を`DoorCommand`へ変換します。
Open／Closeという表記や、空入力・EOFを`Exit`として扱う規約は、このOperationが定めます。

<details>
<summary><code>Externals/ConsoleDoorOperation.cs</code> のコードを表示</summary>

```csharp
using InteractionFlow.Core.Externals;
using InteractionFlow.Samples.HelloDoor.Entities;
using InteractionFlow.Samples.HelloDoor.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.HelloDoor.Externals
{
    public sealed class ConsoleDoorOperation : Operation, IDoorOperation
    {
        public override void ForceResetMemoryState()
        {
        }

        public ValueTask<DoorCommand> ReadDoorCommandAsync()
        {
            Console.Write("Door command (Open/Close, Enter to exit): ");
            var text = Console.ReadLine()?.Trim();
            var command = new DoorCommand(text?.ToUpperInvariant() switch
            {
                "OPEN" => DoorCommand.Kind.Open,
                "CLOSE" => DoorCommand.Kind.Close,
                "" or null => DoorCommand.Kind.Exit,
                _ => DoorCommand.Kind.Unknown,
            });
            return ValueTask.FromResult(command);
        }
    }
}
```

</details>

#### Step 8. ReactionをConsoleへ接続します。

引数で受け取った`DoorState`へコマンドを適用し、返されたメッセージをConsoleに出力します。
状態の遷移とメッセージの規則はEntityが、実際の出力はReactionが担当します。

<details>
<summary><code>Externals/ConsoleDoorReaction.cs</code> のコードを表示</summary>

```csharp
using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Samples.HelloDoor.Entities;
using InteractionFlow.Samples.HelloDoor.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.HelloDoor.Externals
{
    public sealed class ConsoleDoorReaction : Reaction, IDoorReaction
    {
        public override void ForceResetMemoryState()
        {
        }

        public ValueTask<ReactionEnd> ReactDoorAsync(DoorState state, DoorCommand command)
        {
            var message = state.ApplyCommand(command);
            Console.WriteLine(message);
            return ValueTask.FromResult(GetEnd());
        }
    }
}
```

</details>

#### Step 9. エントリーポイントで実行環境を組み立て、実行します。

`ScopeBuilder`でPortと具体的なFunction実装、InteractionをDIへ登録します。
Step 3で決めたように初期状態を生成してContextへ登録し、SystemFlowを実行します。

`Interaction`基底クラスが例外やキャンセルをReactionとして扱うための実装は、
`ConsoleProfile.Default`で登録します。実行後は`InteractionEnd`を確認し、失敗が残っていれば表示します。

<details>
<summary><code>Program.cs</code> のコードを表示</summary>

```csharp
using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Samples.HelloDoor.Entities;
using InteractionFlow.Samples.HelloDoor.ExternalPorts;
using InteractionFlow.Samples.HelloDoor.Externals;
using InteractionFlow.Samples.HelloDoor.Interactions;
using InteractionFlow.Samples.HelloDoor.SystemFlows;
using InteractionFlow.Standard.Builders;
using InteractionFlow.Standard.ConsoleSystem.Builders;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.HelloDoor
{
    internal static class Program
    {
        private static async Task Main()
        {
            var builder = new ScopeBuilder();

            // Port と External 実装、Interaction を DI に登録します。
            builder
                // Interaction の基底クラスが利用する例外/キャンセル表示 Port も登録します。
                .Apply(ConsoleProfile.Default)
                .UseFunction<IDoorOperation, ConsoleDoorOperation>()
                .UseFunction<IDoorReaction, ConsoleDoorReaction>()
                .UseInteraction<OperateDoor>();

            using var scope = builder.BuildScope();
            using var flow = scope.BuildSystemFlow<DoorSystemFlow, IFlowContext>();

            using var context = new FlowContext()
                .With(new DoorState { IsOpen = false });

            var end = await flow.ExecuteAsync(context);

            if (end.HasException)
            {
                Console.WriteLine(end.Exception);
            }
        }
    }
}
```

</details>

この例では、`scope` は自身の DI Scope、`flow` は System Flow 専用の Scope、
`context` は `FlowContext` 自身の管理状態をそれぞれ終了します。
`flow` は親の `scope` や外部から渡された `context` を破棄せず、
`context` も `.With(...)` で追加した `DoorState` を破棄しません。
詳細は、[System Flow Builder](./docs/SYSTEM_FLOW_BUILDER.md) と
[ライブラリ実装の詳細 - Context](./docs/LIBRARY_IMPLEMENTATION_DETAIL.md#context) を参照してください。

#### 実行結果

```text
Door command (Open/Close, Enter to exit): Open
The door opened.
Door command (Open/Close, Enter to exit): Open
The door is already open.
Door command (Open/Close, Enter to exit): Close
The door closed.
Door command (Open/Close, Enter to exit):
You need to open the door to exit!
Door command (Open/Close, Enter to exit): Open
The door opened.
Door command (Open/Close, Enter to exit):
Welcome to the world of Interaction Flow! Enjoy your adventure!
```

必要な状態の要求は、Step 5の`GetRequired<DoorState>()`で示しています。
不足した場合の例外はInteraction基底クラスの例外処理へ委譲されます。

#### 責務と関心

この例で、それぞれの要素は以下のように分割された責務と関心を持っています。

| 要素 | 責務 | 関心 |
| --- | --- | --- |
| `DoorState`             | コマンドに応じたドアの状態遷移 | 現在の状態で、その操作がどんな結果になるか？ |
| `IDoorOperation`   | ユーザーによるドアの操作の抽象化 | ユーザーはドアに対して何ができるか？ |
| `IDoorReaction`    | システムによるドアの反応の抽象化 | ドアはユーザーに対して何ができるか？ |
| `ConsoleDoorOperation` | Console入力の取得とCommandへの変換 | どの入力表記を、どの操作として受け取るか？ |
| `ConsoleDoorReaction`  | Console によるドアの反応の実装 | ドアの反応をどのように実現できるか？ |
| `OperateDoor`       | ドアとユーザーの相互作用の実装 | ドアはユーザーとどのように相互作用するか？ |
| `DoorSystemFlow`                    | ドアにおけるユーザー体験の実装 | ドアはユーザーにどのように体験されるか？ |
| `Program`                        | システムの実体化<br/>Context の組み立て<br/>システムの実行 | どんなドアと、どんなユーザーを組み合わせるか？ |

`OperateDoor` を読むと、一回の操作がどの反応につながるかが分かります。
`DoorSystemFlow` を読むと、そのやり取りがどう繰り返され、いつ終わるかが分かります。
Interaction Flow Architecture では、このようにユーザー体験の構造に沿ってコードの責務を分けます。
各要素が何を担当するかというコードの設計と、操作・反応・終了が自然につながるかというユーザー体験の設計を、同じ構造を見ながら検討できます。

<details>

<summary>💡 Tips：なぜ ConsoleDoorReaction が状態更新と表示を担当するのか？</summary>

> Interaction Flow Architecture では、次の相互作用に影響する状態の変化を、ユーザーが知り得る形でやり取りに組み込むことを重視します。
> システムの反応として変化を伝えるときは、その更新と提示を Reaction にまとめます。
>
> この例では、`ConsoleDoorReaction` が `DoorState.ApplyCommand` で操作を適用し、その結果を表示します。
> ユーザーは「ドアが開いた」という応答を手がかりに、閉めるか、そのまま先へ進むかを選べます。
> 更新と提示の対応を一か所で追えるため、状態だけが変わって応答がなかったり、表示だけが変わって状態が更新されなかったりする不整合を、
> コードレビューや実行結果から見つけやすくなります。
>
> 詳細は、[設計ガイド：文脈値の更新に意味を与える](./docs/guides/INTERACTIONFLOW_DESIGN_GUIDE.md#文脈値の更新に意味を与える) をご覧ください。

</details>

---

# Interaction Flow を支える三つの視点 <a id="three-perspectives"></a>

<p align="center">
    <img
        src="./docs/icon/icon_rich.svg"
        alt="Interaction Flow Architecture icon"
        width="128"
    >
</p>

Interaction Flow とその実装ライブラリについて、三つの異なる視点から説明をしています。

| 視点 | 主に扱う問い | 主な表現 |
| --- | --- | --- |
| Philosophy | 相互作用の流れとはなにか | `Context`、`Context Loop`、関係の歴史 |
| 計算モデル | 相互作用の流れを計算としてどのように考察できるか | `ContextTape`、構成状態、状態遷移 |
| ライブラリの実装 | 相互作用の流れをどのように実装し、何を保証するか | `IFlowContext`、`Interaction`、`SystemFlow` |

読み順は自由で、興味が無ければ飛ばしてもかまいません。
目的別のおすすめの読み順は以下の通りです。

| 目的 | 1. | 2. | 3. |
| --- | :-- | :-- | :-- |
| 感覚的に知りたい | [Philosophy](#philosophy) | [計算モデル](#computational-model) | [ライブラリの実装](#implementation) |
| 原理的に知りたい | [計算モデル](#computational-model) | [ライブラリの実装](#implementation) | [Philosophy](#philosophy) |
| 実践的に知りたい | [ライブラリの実装](#implementation) | [計算モデル](#computational-model) | [Philosophy](#philosophy) |

各自の適切なタイミングで、[サンプル解説](#examples) を参考に実装例を学ぶこともおすすめします。

<details>

<summary>💡 Tips: Context とその派生概念 </summary>

> それぞれの視点において `Context` とその派生概念が登場します。
>
> `Context` は、起点となった Philosophy における第一の概念です。
>
> `ContextTape` は、`Context` を計算テープとして扱うための計算モデル上の概念です。
>
> `IFlowContext` は、`Context` のうち System 側で扱う文脈を提供する実装上のインターフェースです。
>
> `ContextTape` と `IFlowContext` は同じ実体の異なる名前ではありません。
>
> ただし、計算モデルの概念である `ContextTape` から得られる性質は、`IFlowContext` をはじめとするプログラムの API の責務や設計を判断する基準となります。

</details>


## Philosophy <a id="philosophy"></a>

Interaction Flow Architecture は、現実の相互作用を観察することから生まれました。

この見方では、Interaction Flow の根底にあるソフトウェアの解釈や、
なぜ相互作用（Interaction）を第一級の概念に据えるべきなのかを知ることができます。

詳しい背景については、 [Interaction Flow - Philosophy](./docs/PHILOSOPHY.md) をご覧ください。

## 計算モデル <a id="computational-model"></a>

計算モデルとしての Interaction Flow Architecture は、チューリングマシンのようなものとして説明できます。

この見方では、Function である Operation / Reaction / Storage / Silent External の分類の根拠や、
プログラムにおける Context の実装を相互作用に対して十分な範囲で小さく保てることの根拠を知ることができます。

詳しいモデルについては、 [計算モデルとしての Interaction Flow アーキテクチャ](./docs/COMPUTATIONAL_MODEL.md) をご覧ください。

## ライブラリの実装 <a id="implementation"></a>

Interaction Flow Architecture の C# ライブラリでは、アーキテクチャ概念を型によって実装し、Analyzer によって制約を強化しています。

この見方では、どのようにコードの構造とユーザー体験の構造を自然に対応させ、開発品質とサービス品質を同じ視点で設計できるようにしているのかを知ることができます。

詳しい実装については、 [ライブラリの実装](./docs/LIBRARY_IMPLEMENTATION.md) をご覧ください。

---

# サンプル解説 <a id="examples"></a>

各サンプルの目的と、主に確認できる設計をまとめます。実装の詳細は、サンプル名から各プロジェクトの README を参照してください。

| サンプル | 目的 | 主に確認できること |
| --- | --- | --- |
| [HelloDoor](./InteractionFlow.Samples.HelloDoor) | 最小の相互作用の流れを実装する | Context によって同じ操作への反応が変わること、Port / External / Interaction / System Flow の最小構成 |
| [HelloDoor.Lock](./InteractionFlow.Samples.HelloDoor.Lock) | `HelloDoor` にロック状態と操作を追加する | 既存のInteractionとSystemFlowを再利用した、State・Commandの継承による状態と操作語彙の拡張 |
| [Parrot](./InteractionFlow.Samples.Parrot) | メニューと会話の Interaction を合成する | `FlowContext`、Storage、自動入力 Port、出力ごとの色指定、Cancellation |
| [Notepad.Core](./InteractionFlow.Samples.Notepad.Core) | Notepad のユーザー体験を実行環境から分離して定義する | Entity / Port / Interaction / System Flow の分割と、通常版・Secure 版で共有する中核設計 |
| [Notepad](./InteractionFlow.Samples.Notepad) | `Notepad.Core` を通常の Console・ファイル保存で実行する | 新 Console Port、FilePersistence、テキスト Serializer を接続する構成 |
| [Notepad.Secure](./InteractionFlow.Samples.Notepad.Secure) | 同じ中核設計へ安全なログインと保存処理を統合する | 共通 Flow を維持したログイン Operation・Serializer の差し替え、暗号化、鍵素材の寿命管理 |
| [Raylib Counter](./InteractionFlow.Samples.Raylib/README.md) | 小さなカウンターを描画する | フレーム単位の入力・描画とバックグラウンドの非同期フローの接続、停止と合流 |
| [EscapeGame](./InteractionFlow.Samples.EscapeGame) | ターン制ゲームと描画を並行実行する | 役割別Context契約と名前空間、共有状態と実行スコープ、提示完了待機、ポーズ・再開、停止・合流 |
| [ShootingGame](./InteractionFlow.Samples.ShootingGame/README.md) | オブジェクトの更新と描画を並行実行する | フレーム単位の入力共有、生成要求の集約と末尾登録、描画終了を待つオブジェクト削除 |

初めて読む場合は、最小構成の `HelloDoor` から始めます。Context の拡張は `HelloDoor.Lock`、複数の Interaction の合成は `Parrot`、実行環境との分離や差し替えは `Notepad.Core` と二つの実行サンプルで段階的に確認できます。
描画との接続は Raylib Counter で確認し、ターン進行やポーズを組み合わせる例は EscapeGame を参照してください。

---

# ロードマップ <a id="roadmap"></a>

Interaction Flow Architecture は、次の方向で発展させる予定です。

## .Core 0.5.x 運用
- `.Standard 0.5.x` API の整理（API の分類や単純化など）
- Unity Engine 向けの `.Standard.Unity` の開発（NuGet ではなく GitHub 経由での UPM インポートで対応予定）
- 実運用を通して `.Core 0.6` での方針を策定

## .Core 0.6 開発
- 安全な非同期処理や非同期破棄への対応（完全なコントロールではなく、利用者が安全に実装できる窓口を作る）
- テストプロジェクトによるライブラリ API 検査
- 現在のライブラリ設計上の課題を踏まえた改善の検討（[ライブラリの実装 - 設計課題](./docs/LIBRARY_IMPLEMENTATION.md#design-issues) を参照）

## .Core 0.6.x 運用
- 実運用を通して `.Core 1.0` での安定化を目指す

## .Core 1.0 開発
- 公開 API を安定化する（SemVer に従い、破壊的変更はメジャーバージョンで行う）

---

# 資料まとめ <a id="references"></a>

- [.Core/.Standard/.Samples それぞれの役割](./docs/RoleOfMainProjects.md)
- [SystemFlow Builder の詳細](./docs/SYSTEM_FLOW_BUILDER.md)
- [計算モデルとしての Interaction Flow アーキテクチャ](./docs/COMPUTATIONAL_MODEL.md)
- [Interaction Flow - Philosophy](./docs/PHILOSOPHY.md)
- [ライブラリの実装](./docs/LIBRARY_IMPLEMENTATION.md)
- [ライブラリ実装の詳細](./docs/LIBRARY_IMPLEMENTATION_DETAIL.md)
- [InteractionFlow.Analyzers](./InteractionFlow.Analyzers/README.md)

---

## 目次

[パッケージとインストール](#packages) | [ビジョン](#vision) | [Context Loop & System Flow](#context-loop-system-flow) | [はじめに](#getting-started) | [Interaction Flow を支える三つの視点](#three-perspectives) | [サンプル解説](#examples)  | [ロードマップ](#roadmap) | [資料まとめ](#references)

---

<!--- ヘッダ・フッタのリンク表示文字列は、例外的な省略記法を維持する --->
[README](./README.md) |
[Philosophy](./docs/PHILOSOPHY.md) |
[計算モデルとして](./docs/COMPUTATIONAL_MODEL.md) |
[ライブラリの実装](./docs/LIBRARY_IMPLEMENTATION.md) |
[ライブラリ実装の詳細](./docs/LIBRARY_IMPLEMENTATION_DETAIL.md) |
