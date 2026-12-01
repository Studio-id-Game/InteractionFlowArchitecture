# InteractionFlowの設計ガイド

[InteractionFlowの設計ガイド](./INTERACTIONFLOW_DESIGN_GUIDE.md)が、ライブラリ利用時の基本方針です。
責務と相互作用、フローとデータの先行設計、Context、同期、Storage、終了、実行環境への接続と検証を扱います。
基本原則、条件に応じた選択、シューティング等のサンプル固有の採用例を区別して説明しています。

データの管理要件を土台に、フロー（Port契約を含む）とデータを、具体的なFunction実装から独立して設計・実装します。
双方を往復して調整し、データの識別・存在・所有・寿命からStorage化を検討します。
誰が何を保証するかを明確にし、実行環境への接続で前提の不足が分かった場合も、フローとデータへ戻って調整します。

旧アプリケーション設計ガイドと旧描画接続ガイドは、新ガイドへ必要な意味を引き継いで削除しました。
個別APIの契約は[APIリファレンス](../api/README.md)を参照してください。

## 関連資料

- [Shooting Game](../../InteractionFlow.Samples.ShootingGame/README.md)：責務とデータの分担、入力共有、オブジェクトの生成と削除の具体例。
- [Raylib counterの分析](../../InteractionFlow.Samples.Raylib/ARCHITECTURE_ANALYSIS.md)：Counter固有の採用例と留保。
- [一部屋のターン制脱出ゲーム仕様書案](../specs/TURN_BASED_ESCAPE_GAME.md)：初版実装の仕様書案。現行の利用方針とは区別して参照します。
- [ライブラリの保証拡張と開発支援の検討](../design-notes/LIBRARY_GUARANTEES_AND_DEVELOPMENT_SUPPORT.md)：未実装の検討記録。
