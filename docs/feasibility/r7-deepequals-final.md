# DeepEquals の最終分類

**STATE_MISMATCH_CONFIRMED（context 未接続の独立条件）**。R6 の frame 30 の不一致は実測。これを YMM4 実ホストでの製品不具合と断定しない。原因として host が context を付与しないことは未確認。

DeepEquals 自体の false は **PUBLIC_CONTRACT_INSUFFICIENT**。R6 は self true、別 instance / CopyFrom false、公開 subset 値一致、3回の復元でも false を確認。R6 の共有 frame、同一 Bezier points 実験でも false。公開比較可能な全情報・非公開状態を網羅できず、どの比較条件が原因か確定できない。同一 context のサンプル評価一致は限定的であり、全時刻の semantic equivalence ではない。DeepEquals の戻り値を上書きせず、この独立内部仕様調査は R7 で終了する。
