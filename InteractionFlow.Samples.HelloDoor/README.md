<!--- ヘッダ・フッタのリンク表示文字列は、例外的な省略記法を維持する --->
[README](./../README.md) |
[Philosophy](./../docs/PHILOSOPHY.md) |
[計算モデルとして](./../docs/COMPUTATIONAL_MODEL.md) |
[ライブラリ実装](./../docs/LIBRARY_IMPLEMENTATION.md) |
[ライブラリ実装の詳細](./../docs/LIBRARY_IMPLEMENTATION_DETAIL.md) |

---

# Hello Door

最小の Context Loop を表す Console サンプルです。

- `DoorState` が現在の開閉状態を Context として保持します。
- `OperateDoor`がContextから`DoorState`を取得し、Operationの戻り値である`DoorCommand`とともにReactionへ渡します。
- `ConsoleDoorOperation`が入力文字列を`DoorCommand`へ変換します。
- `OperateDoor` は User の操作を受け、Reaction によって状態更新と観測可能な反応を行います。
- `DoorSystemFlow` はこの一つの Interaction を繰り返し、Context が次の反応を変える流れを表します。

Interaction Flow を初めて読むときの入口です。

---

<!--- ヘッダ・フッタのリンク表示文字列は、例外的な省略記法を維持する --->
[README](./../README.md) |
[Philosophy](./../docs/PHILOSOPHY.md) |
[計算モデルとして](./../docs/COMPUTATIONAL_MODEL.md) |
[ライブラリの実装](./../docs/LIBRARY_IMPLEMENTATION.md) |
[ライブラリ実装の詳細](./../docs/LIBRARY_IMPLEMENTATION_DETAIL.md) |
