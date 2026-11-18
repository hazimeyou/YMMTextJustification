# 状態と評価の比較

StateTests/AnimationTests.cs の PublicStateEqual は AnimationType、default/min/max/loop/span/length、values、keyframe null/frames、Bezier isQuadratic と各点の3座標を比較する。これは公開状態の一部であり、内部状態や継承状態の完全な照合ではない。真は EXACT_MATCH の証明ではなく UNVERIFIED、false は該当項目の MISMATCH。複数時刻での一致は限定された意味的一致であり、全時刻・全状態に拡張しない。未比較状態が残るため全状態の EXACT_MATCH は判定しない。

GetValue(frame,120,30)、絶対差 <= 1e-9 を検証、同一 SDK / 同一計算環境の再現比較という厳しい閾値。線形 10→90 の 0/15/30/45/60/90/120 frame は 10/20/30/40/50/70/90、コピー後差0。加減速の同じ各時刻も差0。2値は public だが obsolete の From/To で試験データを構成した（#pragma で試験限定の警告を抑制）。実ホストの生成経路・多点扱いの証拠ではない。
