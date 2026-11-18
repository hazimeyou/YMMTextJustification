# 検証結果
../../artifacts/feasibility/tests-benchmark.log、build.log。コンソール自己検証 27 PASS、0 FAIL、0 SKIP。入力 advance は合成値、実際のフォント計測や YMM4 受け入れではない。

T01–T09 PASS、T10 PASS（比例幅の合成値のみ、実フォント BLOCKED）、T11–T20 PASS、T21 BLOCKED（フォント測定器未実装）、T22–T23 PASS、T24–T25 BLOCKED（YMM4 統合・描画未実装）。T08/T09 はクラスタ保持の検証で禁則処理の検証ではない。明示改行、空行段落、soft wrap の入力、1行段落、段落末尾除外、分割 grapheme の拒否を追加検証。soft wrap の YMM4 からの取得は未検証。
