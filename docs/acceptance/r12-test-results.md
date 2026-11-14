# R12 テスト結果

Run artifacts/feasibility/r12/run-20261114、R11-E HEAD 120bc04c6fcb333b29394acb0e174233ffead57e、.NET SDK 10.0.404、YMM4 Lite 4.57.0.1参照DLL。YMM4本体は未起動。R11-E lifecycle baseline成功。

| ID | 状態・方法 |
|---|---|
| T01–T05 | PASS_WITH_NOTES: Git、7属性、IShapeParameter生成、既定値。表示そのものはhost未実施 |
| T06–T09 | PASS_WITH_NOTES: enum値、固定幅と段落末尾計算器、変更通知と独立再描画。実UI未確認 |
| T10 | PASS_WITH_NOTES: 計算器は負/非有限拒否、0はoverflow診断。SDK Animationの評価は -1→0、10001→10000、NaN→NaN、±∞→10000/0。NaN Update例外で旧Output保持 |
| T11 | PASS: 未定義enumは計算器・実Sourceで拒否、旧Output保持 |
| T12 | PASS_WITH_NOTES: 存在しないfont名で独立Update成功。使用faceはUNVERIFIED |
| T13–T15 | PASS_WITH_NOTES: 空/異種store既定、全設定snapshot、既存DeepEquals false再現。host保存でない |
| T16–T20 | PASS_WITH_NOTES: R6/R7のAnimation試験、contextを明示設定した評価。host自動再接続は未確認 |
| T21 | PASS_WITH_NOTES: in-memory SharedDataStore snapshot、実project serializerではない |
| T22 | PASS_WITH_NOTES: 空/異種store、null Textの復元のみ。不完全な同型データは未試験 |
| T23 | UNVERIFIED: 実過去project fixture・YMM4読込なし。識別子/初期値/enumは維持 |
| T24 | PASS_WITH_NOTES: Source command-list bounds Normal right=197、FixedWidth right=297、size72 right=295、text A right=49。host表示は未試験 |
| T25–T26 | PASS_WITH_NOTES: R11-E lifecycle後例外/所有権回帰、実COM途中・hostは未検証 |
| T27 | PASS: 計算器39/39 |
| T28 | PASS: DirectWrite probe |
| T29 | PASS_WITH_NOTES: 独立Direct2D10/R4 byte一致、host描画でない |
| T30 | PASS_WITH_NOTES: R5 9/R6 6/R7 6、独立環境のみ |
| T31 | PASS: 7 project Release警告0/エラー0 |
| T32–T33 | PASS: diff --check・変更範囲 |
| T34 | PASS_WITH_NOTES: 本番起動・変更操作なし、環境全体の監視なし |

追加設定試験9件は8件の属性・状態assertと1件のAnimation入力観測。観測の成功は不正値を拒否した意味ではない。final-ShapeLifecycleTests.logに再描画・invalid値・font観測、final-StateTests.logにsnapshotと値の実測を保存。
