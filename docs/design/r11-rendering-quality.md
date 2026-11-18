# R11 描画品質

独立 WIC harness は Yu Gothic / Arial、32 DIP、4096×300、96 DPI 出力。通常・最長・固定・段落・句読点・日英・フォント・fallback候補・長文・末尾空白の10画像を生成し R4 画像とバイト一致。行内の非空 ink、端接触と計算後 advance 差 ≤0.05 を検査。ink bounds、advance、行配置幅、bitmap 寸法は別物である。

R11 RenderingTests は 64×64 PBGRA を透明 clear して色・alpha の全バイト0を確認。これは透明文字描画・アルファ合成の検証ではない。120/144 DPI、baselineの正確性、個々の glyph 欠落・位置、左右余白、face fallback、ShapeSource の clipping は UNVERIFIED。PNGの一致は同一環境・同一 harness の回帰に限定する。画像は run 専用 renders ディレクトリに生成、Git管理外。
