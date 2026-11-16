# R12-A テスト結果

Run artifacts/feasibility/r12a/run-20261116、開始HEAD 590a8aa4cc1e452888c1789c24d3dab858a9f5d0、Windows、.NET SDK 10.0.404、YMM4 Lite 4.57.0.1、Plugin 1.0.0.0、Controls 1.0.0.0。SDK DLLは読み取り参照。ソース/API/docs/観測は別分類。

| ID | 結果・範囲 |
|---|---|
| T01–T05 | PASS_WITH_NOTES: Git/SDK metadata、公式Shapeサンプル、Animation公開APIと既存挙動。host契約は未検証 |
| T06 | PASS_WITH_NOTES: public Json.GetJsonText/LoadFromText等を発見・具体型合成往復。正式project保存APIか不明 |
| T07 | UNVERIFIED: interface型引数の既定settingsは$typeなし、LoadFromTextはJsonSerializationException。host型識別不明 |
| T08–T13 | PASS_WITH_NOTES: 7 CLR名前/型/既定・enum値確認、具体型合成JSON keys。Displayと実project識別の関係は不明 |
| T14–T15 | PASS_WITH_NOTES: repoと公開2 treeの名称探索実施。LEGACY_FIXTURE_UNAVAILABLE |
| T16–T18 | PASS_WITH_NOTES: SDK public JSON合成具体型round-trip、全7と3 animation first values、missing/unknown。host projectではない |
| T19 | UNVERIFIED: JSON復元時KeyFrames null、Length 0。hostによる保存/再接続は未実施 |
| T20 | PASS_WITH_NOTES: 5 control values/直線modeを復元、同一キー・長さを手動再接続、7 frames比較0〜120誤差1e-9以下 |
| T21 | PASS_WITH_NOTES: JSON往復前後の実ShapeSource command-list boundsがNormal/Longest/Fixed各一致。pixelやhost保存の証明ではない |
| T22–T23 | PASS_WITH_NOTES: 現行合成JSONからFont欠損→既定値、未知property追加→読込。旧形式や全欠損は未検証 |
| T24 | PASS_WITH_NOTES: 既存R12 NaN/幅/enum test、読み込み後の全異常ケースは未検証 |
| T25 | UNVERIFIED: 旧project fixtureなし |
| T26 | PASS: R12 configuration 9件（1件は値観測） |
| T27 | PASS_WITH_NOTES: R11-E lifecycle、COM途中失敗/host未確認 |
| T28 | PASS: 39件 |
| T29 | PASS: DirectWrite probe |
| T30 | PASS_WITH_NOTES: 独立10画像、R4 byte一致、host描画でない |
| T31 | PASS_WITH_NOTES: R5 9、R6 6、R7 6、host context未確認 |
| T32 | PASS: 7 projects Release、0 warnings/0 errors |
| T33–T34 | PASS: git diff --checkと変更範囲 |
| T35 | PASS_WITH_NOTES: 本番起動/本番設定操作なし、環境全体監視なし |

`final-json-tests.log` は3件の具体型合成JSON試験とinterface失敗観測。`restore-render.log` は3 modeの復元後独立再描画。`metadata-and-state.log` はpublic属性/署名と既存テスト。生成bitmapはgit管理外。JSONは合成設定のみで実projectではない。
