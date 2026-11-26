# ShootingGameの性能計測

2026-11-24〜26の測定結果と再実行方法。計測用コードは
[ShootingGame.Tests](../../InteractionFlow.Samples.ShootingGame.Tests)に置く。
試行ごとのCSVはGitへ含めず、`artifacts/benchmarks`へ出力する。

## 主要な結果と採用理由

環境はIntel Core i7-14700F、Windows 10.0.26200、x64、.NET 10.0.14、Release。
値はこの環境・配置での観測結果であり、他の条件での性能を保証しない。

| 対象 | 比較結果 | 採用した方針 |
|---|---|---|
| 衝突判定 | 均等配置1000個で全探索5.49ms、初期グリッド0.33ms/更新 | 固定配列の均等グリッド。全探索版を残し、ProfileでReactionを差し替える |
| グリッドの候補巡回 | 50×50分布1000個で3.69→2.91ms、完全密集1000個で8.09→3.20ms/更新 | 候補ソートを昇順リストのマージへ変更。参加状態を構築時に確定し、ペアごとのStateロックを削減 |
| 描画命令キャッシュ | 2000体でView約35.1→35.4fps。有意な改善とは判断できず | ローカル命令を再利用しても、描画要求自体の負荷は残る |
| Raylibへの塗り送出 | 2000体でView 34.52〜34.89→58.90〜58.97fps（目標59fps） | DrawTriangleを3頂点のDrawTriangleStripへ変更。輪郭とプリミティブ・テクスチャを揃え、バッチの分断を抑制 |
| unsafeの廃止 | FPS制限なし・各3回のView平均59.65→59.91fps | 速度低下が見られず、配列オーバーロードを採用。3頂点の配列を描画スレッドごとに再利用 |
| 計測実装の整理 | FPS制限なし・Frameモード・各3回のView平均58.70→148.23fps | 計測をスコープ化し、通常・詳細計測の辺ループを共通化。速度低下は観測されず |

衝突処理の単体試験は更新・衝突イベントを最小化した負荷で、描画込みのfpsとは直接比較できない。
グリッドの追加最適化でも均等配置1000個は約0.33msでほぼ同じだった。
位置・半径・衝突参加状態は衝突処理中に変更せず、ダメージ・破壊要求を次の更新で反映する。
範囲外・不正値への対応を含め、全探索版との衝突イベント列の一致をテストしている。

描画込みの試験は50×50分布、Speed=0.1のEnemy 2000体＋Player、600×600、円32分割。
最適化済みグリッドを使い、60ゲームフレームのウォームアップ後に600フレーム×3回を測定した。
合格基準はGame・Viewとも平均54fps以上。配列化時点ではFPS制限なしでGame平均60.77、View平均59.91fpsだった。
計測実装の整理後はFrameモードでGame平均60.96、View平均148.23fps、OffではView平均150.21fpsだった。
整理前の試行には変動があり、改善をどの変更に帰属させるかは分離していない。
2000体は到達確認した負荷であり、現在の実装での最大数を確定したものではない。
各辺の塗り→輪郭の順序を維持し、描画基盤はEnemy固有の処理を持たない。

## 残っている負荷と計測API

汎用の計測用Functionは`Aspects/Profiling`に配置し、`ProfilingProfile`から計測版・空実装を選ぶ。
ゲームの識別子は`Gameplay/Profiling/Entities/GameMetrics`、描画の識別子は`View/Profiling/Entities/RenderMetrics`にある。
区間計測は新APIの通常Scopeを直接使う。辺・塗り・線の反復計測はサンプリング対象の図形ごとのTimeBatchScope、要求回数はフレーム単位のCountBatchScopeで記録する。
描画モードとサンプリングはRayLibWindowが管理し、取得済みの計測器を描画補助へ渡す。
図形内で全fill、全lineの順に処理し、向き判定はfillと同じループで行う。図形間とレイヤー間の描画順は維持する。
頂点列の末尾へ先頭頂点を複製し、次の頂点はi+1で読む。非計測時の巡回はfillとlineの2回で、辺ごとの剰余演算と向き判定結果の一時配列は使わない。
各ループの外でTimeBatchScope.IsEnabledを確認し、非計測時はStart/Stopを呼ばない。
EdgeまたはFillの計測が有効な場合は同じ計測用fillループを使い、各Batchが個別の無効化を扱う。
Batchはローカルで所有し、usingで反映する。ISubmissionによる実装の切り替えは行わない。
Edgeはfillの向き判定を測り、fillが無効ならサンプル数は0。lineの端点読み出しは含めない。
図形間で共有する要求回数の可変Batchはrefで渡し、所有元のfinallyで反映する。
Snapshotを取得・消費するのは引き続きRayLibWindowのPerformanceCheckerだけとする。

2026-11-26のISubmission削除比較では、Enemy 2000・300ゲームフレーム・描画FPS制限なしで各モード5回を測定した。
View平均はFrameで151.19→146.23fps（-3.3%）、SampledCallsで151.53→143.97fps（-5.0%）。
通常側にも無効Batchの判定が入るため性能同等とは判断しない。元実装の再測定も含むが、試行間の変動が大きく、差の全てが実装に由来するとは断定できない。
画像90条件の差分0と通常・詳細描画の追加管理ヒープ割り当て0Bを確認した。

呼び出し側は`LastPerformance.Game`と`LastPerformance.Rendering`を読み、同じ値を再取得して消費しない。
時間は`TotalTime`・`AverageTime`・`SampleCount`、回数は`Total`・`Average`・`Min`・`Max`から読む。
`CollectPerformance()`はウィンドウなしのゲーム単体検証でも利用できる、同じ取得経路である。

`RenderingProfileMode`は`RayLibWindow.ProfileMode`で指定する。

| モード | 内容 |
|---|---|
| Off | 描画の計測を無効化 |
| Frame（既定） | フレーム内の大きな区間と要求回数 |
| SampledShapes | Frameに加え、64命令に1件の詳細。対象を毎フレームずらす |
| SampledCalls | サンプル命令の辺処理・塗り・輪郭要求も分離 |
| AllShapes | 命令単位の詳細を全件計測 |

詳細は描画全体の内訳で、全体へ重ねて加算しない。
API要求回数はGPUドローコール数ではなく、時間にはRaylib内部の処理・送出・待ちも含まれる。
ゲーム側の統計は完了したGameUpdate、描画側は完了した描画区間を数える。
両ループの区間が常に同時刻・同フレームに対応するとは限らない。
ゲームフレーム計測はGameUpdate内の待機を含み、ViewはRayLibWindowの描画開始〜終了を測る。
SystemFlowの制御や入力取得は除外する。

移行前後の2000体・300ゲームフレーム×2回の確認では、FrameモードのView平均は155.77→158.70fps、
SampledCallsでは152.15→148.77fpsだった。試行間の変動が大きく、この差を高速化・悪化の証明とは扱わない。
画像比較90条件は差分0、ウォームアップ後の描画関数とBatch集計・取得経路は管理ヒープ割り当て0Bを確認した。
過去の表は当時の実装による測定値である。

## fillとlineのループ分離・事前分岐（2026-11-26）

| 版 | コミット | 内容 |
|---|---|---|
| A | `0152ce9` | 辺ごとにfill→line、無効BatchにもStart/Stopを呼ぶ基準版 |
| B | `3e5dbb3` | 向き判定→全fill→全line。計測方法はAを維持 |
| C | `e2384a1` | Bの各ループでIsEnabledを事前判定し、非計測時のStart/Stopを省く |

Enemy 2000＋Player 1、50×50分布、円32分割、600×600ウィンドウ、Release、描画FPS制限なし。
各モード5回の平均。実行順はABC／BCA／CAB／CBA／ACB、モード順も巡回して入れ替えた。
各版の実行ファイルは分離して保存し、再ビルドを挟まず同じ試験を順番に実行した。

ゲームを並行実行した比較（各回60ゲームフレームのウォームアップ＋300ゲームフレームの測定）:

| View平均fps | A | B | C |
|---|---:|---:|---:|
| Off | 143.67 | 143.25 | 144.58 |
| Frame | 144.81 | 138.13 | 144.21 |
| SampledCalls | 140.79 | 140.24 | 143.15 |

FrameのDrawing平均はA 6.58ms、B 6.88ms、C 6.60ms。CはBの悪化をほぼ取り戻した。
ただしゲームの実効速度が約36〜61fpsと揺れ、Aに対する小さい差を改善の証明とはしない。

ゲームを停止した描画単独の比較（同じ2001個のStorage、各回120描画フレームのウォームアップ＋300描画フレームの測定）:

| View平均fps | A | B | C |
|---|---:|---:|---:|
| Off | 148.12 | 147.48 | 151.23 |
| Frame | 147.49 | 146.74 | 150.42 |
| SampledCalls | 145.79 | 143.45 | 147.11 |

FrameのDrawing平均はA 6.49ms、B 6.52ms、C 6.34ms。
CはAに対してOff +2.1%、Frame +2.0%、SampledCalls +0.9%だった。
試行間の範囲は重なっており、普遍的な速度向上を保証するものではない。
ライブでは概ねAの速度を維持し、描画単独では小幅に改善したため、描画順も改善できるCを採用する。
環境は.NET SDK 10.0.403／.NET 10.0.14、Windows build 26200、x64、論理プロセッサ28、Raylib-cs 8.1.0。

Bは独立した参照実装と90条件で一致し、CもBの保存画像90条件と全RGBA一致。
画像試験には透過・加算・反転・縮退・図形間の重なりを含む。輪郭が塗りに覆われなくなる意図的な画像変更はAとの差として記録した。
Edge/Fill/Lineの個別有効化8通り×fill/lineの表示3通りでサンプル数と要求回数を確認し、両描画経路の追加管理ヒープ割り当ては0Bだった。
EdgeはB以降でfillの向き判定へ範囲を変更しているため、Aとの時間の直接比較には使わない。
生データと実行ログは`artifacts/benchmarks/fill-line/`（Git管理外）に保存した。

## 巡回・剰余演算の削減（2026-11-26）

上のCを基準に、D1で向き判定をfillへ統合して3巡を2巡に減らし、bool一時配列を削除した。
D2では頂点列の末尾へ先頭頂点を複製し、両ループから剰余演算を除去した。Scopeの数は変更していない。

描画計測Off、2000体＋Player、円32分割、Release、FPS制限なし。版の実行順を入れ替えて各5回。
描画単独はウォームアップ120描画フレーム＋1000描画フレーム、ライブはウォームアップ60ゲームフレーム＋600ゲームフレーム。

| View平均fps | C | D1 | D2 | 旧ISubmission版 |
|---|---:|---:|---:|---:|
| 描画単独 | 153.26 | 154.86 | 157.87 | 158.80 |
| ライブ | 144.07 | 未測定 | 148.08 | 145.78 |

D2はCに対して描画単独で約3.0%、ライブで約2.8%改善した。描画単独での旧版との差は約-0.6%で、試行範囲は重なる。
ライブは変動が大きいため、旧版を上回った平均だけを速度向上の証明とは扱わない。
D2を採用し、全fill→全lineの描画順を維持する。Scopeの単純な使用回数だけを以前の低下原因とはしない。
Edgeの測定位置はfillループ内の向き判定へ変わるため、区間内訳の直接比較には使わない。
両案は参照実装・Cと同じ保存画像90条件に一致し、個別計測設定24条件と追加割り当て0Bも確認した。
生データと比較用ソースは`artifacts/benchmarks/render-loop-optimization/`（Git管理外）に保存した。

## 再実行

通常テストでは下記5試験をスキップする。GUIが使える環境で、リポジトリのルートからReleaseで実行する。
GUI試験のウィンドウは自動で開閉する。以下は現在の描画込み2000体試験の例。

```powershell
dotnet build InteractionFlow.slnx -c Release --nologo -v quiet
$settings = @{
    SHOOTING_ENEMY_CAPACITY = '1'
    SHOOTING_ENEMY_CAPACITY_OUTPUT = (Join-Path (Get-Location) 'artifacts/benchmarks/enemy-capacity.csv')
    SHOOTING_ENEMY_COUNTS = '2000'
    SHOOTING_ENEMY_FRAMES = '600'
    SHOOTING_ENEMY_TRIALS = '3'
    SHOOTING_RENDER_MODES = 'Off'
    SHOOTING_RENDER_REQUEST_FILTERS = 'All'
    SHOOTING_VIEW_TARGET_FPS = '0'
    SHOOTING_PROFILER_NULL = '0'
}
$previous = @{}
try {
    foreach ($name in $settings.Keys) {
        $previous[$name] = [Environment]::GetEnvironmentVariable($name, 'Process')
        [Environment]::SetEnvironmentVariable($name, $settings[$name], 'Process')
    }
    dotnet test InteractionFlow.Samples.ShootingGame.Tests/InteractionFlow.Samples.ShootingGame.Tests.csproj `
        -c Release --no-build --nologo -v quiet --filter FullyQualifiedName~EnemyCapacityTests
}
finally {
    foreach ($name in $previous.Keys) {
        [Environment]::SetEnvironmentVariable($name, $previous[$name], 'Process')
    }
}
```

体数の比較は`SHOOTING_ENEMY_COUNTS='1800,1900,2000'`のように指定する。
詳細計測は`SHOOTING_RENDER_MODES='Off,Frame,AllShapes'`などで切り替える。
要求を省く診断は`SHOOTING_RENDER_REQUEST_FILTERS='All,FillOnly,LineOnly,None'`で指定し、
通常比較では`All`を使う。FPS制限0は無制限、未指定時はViewOpenの設定（現状59fps）になる。
`SHOOTING_PROFILER_NULL=1`で空実装を使い、描画とゲーム進行を維持したまま計測を無効化できる。
集計CSVのほか、`.frames.csv`・`.rendering.csv`・`.clock.csv`も生成する。

他の試験は上の`$settings`とテストフィルターを次の組み合わせへ差し替える。

| テストフィルター末尾 | 有効化する環境変数 | 出力先を指定する環境変数 |
|---|---|---|
| CollisionPerformanceTests | `SHOOTING_COLLISION_BENCHMARK=1` | `SHOOTING_COLLISION_BENCHMARK_OUTPUT` |
| RaylibBackendProbeTests | `SHOOTING_BACKEND_PROBE=1` | `SHOOTING_BACKEND_PROBE_OUTPUT` |
| RaylibShapeImageTests | `SHOOTING_RENDER_IMAGE_TESTS=1` | `SHOOTING_RENDER_IMAGE_OUTPUT` |
| FrozenRenderingPerformanceTests | `SHOOTING_FROZEN_RENDERING=1` | `SHOOTING_FROZEN_RENDERING_OUTPUT` |

衝突単体試験はウォームアップ後の11バッチの中央値を比較し、衝突イベント数も検査する。
BackendProbeはゲーム更新を除いた描画送出・バッチ診断であり、通常ゲームのfpsとは区別する。
画像試験はfill→line順の参照実装と通常・詳細計測経路を実Raylibで描き、90条件の192×192全ピクセルのRGBAを比較する。
出力先に`.case-000.png`〜`.case-089.png`も保存する。`SHOOTING_RENDER_IMAGE_BASELINE`に以前の出力先CSVのパスを指定すると保存画像とも比較する。
現在は全条件で差分0、ウォームアップ後の64図形描画の管理ヒープ割り当ても両経路0Bを確認している。
過去版との比較表を再現するには、その時点の実装も必要になる。

FrozenRenderingPerformanceTestsは初回Updateだけを行い、その後は同じStorageとDrawSystemをRayLibWindowで描画する。
並行するGameLoop・衝突判定はなく、ゲームの同時実行性能とは区別する。`SHOOTING_RENDER_MODES`でモードを指定し、
各モード120描画フレームのウォームアップ後、`SHOOTING_FROZEN_RENDERING_FRAMES`（既定300）を測る。
比較時はこの試験のアセンブリと依存ライブラリを共通にし、製品のShootingGameアセンブリだけをA/B/Cに差し替えた。

ゲームフレームごとのCollision時間は消費せず、描画側で取得した統計から集計Collision平均を算出する。
`.frames.csv`のgame行のcollision_ms列は0、描画側の処理内訳は`.rendering.csv`へ記録する。
