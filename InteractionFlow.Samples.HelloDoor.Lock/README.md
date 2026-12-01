<!--- ヘッダ・フッタのリンク表示文字列は、例外的な省略記法を維持する --->
[README](./../README.md) |
[Philosophy](./../docs/PHILOSOPHY.md) |
[計算モデルとして](./../docs/COMPUTATIONAL_MODEL.md) |
[ライブラリ実装](./../docs/LIBRARY_IMPLEMENTATION.md) |
[ライブラリ実装の詳細](./../docs/LIBRARY_IMPLEMENTATION_DETAIL.md) |

---

# Hello Door Lock

`HelloDoor` にロック状態と Lock / Unlock 操作を加えたサンプルです。

- DIでLock対応のOperation・Reactionを登録し、既存の`OperateDoor`と`DoorSystemFlow`を再利用します。
- `DoorLockState`は`DoorState`を継承し、開閉・終了の状態にロック状態と規則を追加します。Programがこの一つの状態をContextへ登録します。
- `DoorLockCommand`は`DoorCommand`を継承し、基本の操作にLock／Unlockの語彙を追加します。Operationが入力文字列をこのCommandへ変換し、戻り値として返します。

Interactionは基本型のStateをContextから取得し、Operationから受け取ったCommandとともにReactionへ渡します。
Lock対応のReactionは、State・Commandがそれぞれ`DoorLockState`・`DoorLockCommand`であることを確認します。
不一致の場合は、状態の更新や表示に先立って、必要な型と引数名を示す`ArgumentException`を送出します。

状態の遷移規則は`DoorLockState.ApplyCommand`が担い、Reactionがその結果を表示します。
FunctionへIFlowContextを渡したり、Commandを共有のStateへ一時保存したりする必要はありません。
これは対象の状態と操作を型の継承で拡張する採用例であり、すべてのデータに継承を要求するものではありません。

---

<!--- ヘッダ・フッタのリンク表示文字列は、例外的な省略記法を維持する --->
[README](./../README.md) |
[Philosophy](./../docs/PHILOSOPHY.md) |
[計算モデルとして](./../docs/COMPUTATIONAL_MODEL.md) |
[ライブラリの実装](./../docs/LIBRARY_IMPLEMENTATION.md) |
[ライブラリ実装の詳細](./../docs/LIBRARY_IMPLEMENTATION_DETAIL.md) |
