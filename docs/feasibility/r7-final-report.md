# R7 最終報告 — PASS_WITH_NOTES

R7 調査工程は完了。公開 metadata と公式 sample / Community を確認し、parameter 経由の公開 API が keyframe と animation length を3 animation に伝播できること、編集 lifecycle で3/5 keyframe の control values を生成できることを独立検証した。手動 context 再接続後、対象の linear / 加減速の複数時刻は一致した。

DeepEquals の原因と host が自動で context を再接続するかは未確認。context がない場合の独立評価不一致は STATE_MISMATCH_CONFIRMED として残す。production の無条件コピーは行わない。R1〜R6 regression と R7 tests、4 Release build は成功。YMM4 は起動せず、実機受入・project 保存再読込は NOT_RUN。PASS_WITH_NOTES は調査終了を示し、アニメーション全状態・実機受入が成功した意味ではない。

証跡は r7-public-animation-contract、animation-ownership、copyfrom-contract、multikeyframe-investigation、deepequals-final、shared-state-review、test-results、r8-handoff および ../../artifacts/feasibility/r7/。次の工程は R8 の安全な受入環境と試験パッケージを準備し、host による context 自動接続、3 animation の多点、実描画と保存再読込を確認すること。
