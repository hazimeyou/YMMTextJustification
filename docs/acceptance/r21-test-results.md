# R21 実装とリリース候補の検証

実行日2026-11-28 JST。基点は5c54a58f6dd1b69295b1199c773413a507c01f21、作業ブランチはcodex/ymm-text-justification-r21-text-effect。既存checkoutは開始時clean、既存worktreeは保持。実行環境はWindows、.NET SDK 10.0.404、固定YMM4 Lite 4.57.0.1 SDK。全実行は独立プロセス／WARP／合成データ。

## 試験

`scripts/validate.ps1 -ResultsDirectory .ci/r21-validation-final -Version v0.2.0-preview.1`で再現する。生ログと画像はGit対象外の同ディレクトリ。実機結果として流用しない。

|確認|結果|根拠|
|---|---|---|
|エフェクト|37 PASS|text-effect.log。実processorをRelease DLLから生成|
|独立画素比較|PASS|DirectWrite.SetCharacterSpacingの別経路と全ピクセル一致|
|日本語・結合文字・CRLF・空行・1文字・空文字|PASS|glyph入力と上下ink boundsを確認|
|色・複数フォント・サイズ|PASS|色とフォントで分割されたrunの再配置、3フォントで元入力の上下bounds維持|
|Output・借用context|PASS|Target、Transform、AA、tagsの復元、入力の存続、二重Dispose|
|失敗後再描画|PASS|NaN幅、実Direct2D EndDraw失敗0x88990012、旧Output保持とTarget復元、正常再描画|
|フォント参照|PASS|既知のfont faceで100回更新前後のCOM参照数が5→5|
|SDK JSON|PASS|新エフェクト、句読点設定、非表示SegmentDataの具体型合成往復。実プロジェクト保存は未検証|
|句読点と保存済みグループ境界|PASS|R21 lifecycle追加10項目。間隔配分・元データ非変更・保存を確認|
|既存ShapeSourceライフサイクル|PASS|lifecycle.log、R11系異常・Output所有権・R15/R16エディター回帰を維持|
|計算器|39 PASS|layout.log。既存計算器ソース変更なし|
|R5 / R6 / R7|9 / 6 / 6 PASS|state.log。Animationホスト再接続は未検証のまま|
|R12 / R12A|9 / 3 PASS|state.log。具体型の独立JSONと実プロジェクト保存を区別|
|DirectWrite / Direct2D|PASS / 10ケースPASS|directwrite.log、render.log、rendering-tests.log|
|Release / ReleaseTest / inspection|PASS|ビルド警告0・エラー0、Release hook・friendなし、ReleaseTestは維持|
|YMMe|PASS|4ファイル、CRC、SHA-256、内容照合、個人パス既知パターン検査|
|workflow YAML|PASS（構文のみ）|ローカルPyYAML 6.0.3で解析。GitHub上の今回の実行はNOT_RUN|
|実YMM4・導入・UI・保存・出力|NOT_RUN|本体未起動、インストーラー未実行、VM操作なし|

## 修正前後の証拠

新規callbackのGlyphRunは、固定SDK側でfont faceをAddRefして渡される。参照解放を省いた状態を専用テストで再現すると、100回更新でCOM参照が13→213となり、新しい検査が失敗した（`.ci/r21-reference-before-fix.log`）。callbackの所有する追加参照をDisposeする修正後は5→5で成功（`.ci/r21-reference-test.log`および最終text-effect.log）。初期値の差を比較せず、同じ試験内の増分を比較する。これは全種類のCOMリソースのリーク不存在の証明ではない。

Direct2Dの実エラー試験では、正常に作成した別リソース領域のbrushを含むcommand listを利用した。無効ポインター・解放済みメモリ・他プロセスは使用していない。hookによる模擬失敗ではない。

## 残件

普通の標準テキストが対応するglyph command listとして届くか、表示名の読みやすさ、元アイテムを選択しない状態、実プロジェクト再読込・動画出力は公開前に実機で確認する。入れ子画像や装飾などは現在、未対応として元入力を表示する。これらを実機受入済みとは扱わない。
