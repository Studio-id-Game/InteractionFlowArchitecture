<!--- ヘッダ・フッタのリンク表示文字列は、例外的な省略記法を維持する --->
[README](./../README.md) |
[Philosophy](./../docs/PHILOSOPHY.md) |
[計算モデルとして](./../docs/COMPUTATIONAL_MODEL.md) |
[ライブラリ実装](./../docs/LIBRARY_IMPLEMENTATION.md) |
[ライブラリ実装の詳細](./../docs/LIBRARY_IMPLEMENTATION_DETAIL.md) |

---

# Parrot

現在、[設計ガイド](../docs/guides/INTERACTIONFLOW_DESIGN_GUIDE.md)に沿って再構築中です。
旧実装を削除し、新しいフロー・データ・Port契約を設計するためのプロジェクトだけを残しています。
設計段階でもソリューションをビルドできるよう、一時的にライブラリ形式にしています。
実行可能なアプリケーションはまだありません。

会話の設定、入力方法、終了条件を組み合わせたプリセットで各モードを表し、
選択・会話・終了を共通のフローで構成する方針です。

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
