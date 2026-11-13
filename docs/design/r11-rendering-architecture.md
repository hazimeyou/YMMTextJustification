# R11 描画経路

Shape: JustificationPlugin → JustificationParameter (Animation/SharedDataStore) → JustificationSource.Update → DirectWrite factory/format/layout と cluster metrics → Prototype.Justification → TextLayout1 spacing → host DeviceContext/command list → Output。bitmap 自体は生成しない。各行を size×1.3 の位置に描く。

RenderHarness: 固定サンプル・設定 → 独立 DirectWrite factory/layout と同じ計算器 → WIC bitmap/Direct2D render target → PNG。描画原点・行間・背景、出力型と所有者が異なる。両者の shaping/spacing の実装は重複し、計算器のみ同一ソースを共有する。例外診断は主に例外である。

共通化は今回行わない。ホストの command list と WIC target の寿命・描画契約が異なり、ShapeSource を実行できる fixture がない状態で描画部を統合すると所有権を検証できない。重複した cluster 抽出と spacing は将来、実際の ShapeSource テストを確立してから小さく統合する。新依存なし。
