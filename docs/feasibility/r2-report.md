# R2 実測・統合報告 — PARTIAL

## 環境と再現
Windows 10.0.26300 x64、.NET SDK 10.0.404、ローカル YMM4 Lite 4.57.0.1、Plugin assembly 1.0.0.0。実行対象のコピーや本番 plugin フォルダへの配置はしていない。`YMM4_DIR` に DLL のあるディレクトリを設定し、`dotnet build ShapePrototype -c Release`、`dotnet run --project DirectWriteProbe -c Release`、`dotnet run --project Prototype -c Release` を実行。DLL はローカル環境から参照、追加 NuGet なし。R1 から新規ブランチを作成し HEAD 3261a10、開始時 clean。コミット詳細は git log を参照。

## DirectWrite 実測
DirectWrite の TextLayout.ClusterMetrics の UTF-16 長と幅、Metrics.WidthIncludingTrailingWhitespace を取得。20 組（Yu Gothic / Arial × 24 / 48 × 5 テキスト）でクラスタ合計と行幅の差が 0.05 未満、余白追加後の目標との差が 0.05 未満であることを assertion で確認。ログは ../../artifacts/feasibility/r2-directwrite.log。たとえば Yu Gothic 24 の `AV office` は整形済 97.922、独立クラスタ計測合計 98.883、差 0.961。個別測定は隣接するクラスタ間のコンテキストを失う。Yu Gothic `office` は UTF-16 6 単位に対して 4 shaping clusters。`AV` に対する SetPairKerning の on/off はこの環境では 30.188/30.188 で差なし。font 機能設定や実際の字形 run は未調査であり、kerning 機能の全般的な有無は判断できない。

Arial 指定で日本語と絵文字の幅は得られたが、実際の選択 font face の取得はしていないため fallback の発生や正確さは未証明。明示複数行の描画ではなく、別々に計測された行を想定。DirectWrite の独立 layout の自動折返しでは LineMetrics の Length/NewlineLength と6行を観測した。YMM4 標準 TextItem にその情報が公開される証拠にはならない。

## 図形試作
ShapePrototype は公開 IShapePlugin、ShapeParameterBase、IShapeSource と DirectWrite/Direct2D を使用する。原文はプロパティとして保持。独立 R1 計算器をリンクし、行の shaping cluster 幅から配置間隔を計算、IDWriteTextLayout1.SetCharacterSpacing で適用し、DrawTextLayout を呼ぶコードを実装した。左基準、NORMAL / LONGEST_LINE / FIXED_WIDTH、段落末尾設定、上限を公開する。ソフトラップは実装せず、空行区切りと明示改行の R1 ポリシーを使用。対象の RTL や grapheme を分断する cluster は例外で拒否。スタイル、禁則、基準位置の互換性は対象外。診断は計算器内にあるが UI に未表示。範囲選択した文字間隔を実描画で検証していない。Shape 切替時の SharedData 復元を実装していない。常時再構築のためキャッシュ更新の設計と性能は未検証。初回ビルド時に抽象 SharedData メソッド不足 1回、空実装追加で解消（共有状態保存は未対応）。

## テストと未実行
- PASS: R1 27件（合成値、0失敗、0 skip）、shape Release build（警告0、エラー0）、DirectWrite probe（上記限定 assertion）。
- PASS（限定）: 結合文字、絵文字、句読点、全半角、2フォント・2サイズ、末尾空白の幅測定。合字は cluster 個数の観察。自動折返しの行数観察。実表示・glyph の正しさは対象外。
- NOT_RUN: font face fallback の検証、独立した異常 font 検証、実機保存再読込、property 編集、再描画・連続編集・cache、実際の D2D 画像出力、映像出力。R1 の空行・複数段落・異常入力は合成データで継続確認。
- YMM4 の plugin 認識、図形追加、入力、フォント変更、モード切替、最長行、固定幅、段落末尾、保存、再読込、再生、動画出力: すべて NOT_RUN。YMM4 本番ファイルを変更せずに完全に隔離できるデータ保存先・起動方法の確認と実機試験の準備を本実行時間内に完了していない。隔離が不可能という意味ではない。
- 比較画像: NOT_RUN。実描画も UI スクリーンショットも作成していない。

## 性能
DirectWrite の短文（日本語、AV、office）format/layout 作成と cluster 取得100回の平均 0.0134 ms、ウォームアップ・allocation 厳密測定なし。R1 再計算ベンチは r2-r1-regression.log に記録。DirectWrite の画像化や YMM4 のフレーム性能とは別物。

## A / C 再評価
A: 標準 TextItem の公開プロパティは R1 で確認。Community の source と公開メンバーの追加確認でも行単位間隔、layout 差替え、描画前の文字情報、soft wrap 取得、正式な選択アイテム編集の契約は見つかっていない。存在しないことの証明ではない。C: 実 DirectWrite 計測と shape ソースのビルドは前進だが、実 YMM4 との統合や実描画は未実証。A は UNVERIFIED、C は CONDITIONAL のまま。B は画像しか確認できないため NOT_RECOMMENDED。C の限定試作を次の検証候補とし、製品方式の決定は実機検証後。

## 次の1工程
YMM4 のデータ保存先を隔離できる方法を確認し、隔離コピーへ試作 DLL を配置して、認識から図形編集・画像比較・プロジェクト保存再読込まで実施する。その結果を用いて A/C の採否を決める。実装済みの共有状態復元、診断 UI、シェイピング安全性は別途検討する。
