# R6 最終報告 — PARTIAL

R5 指定 HEAD、clean を確認し R6 branch を作成。DeepEquals false は再現、公開 subset の差だけでは原因を特定できない。CopyFrom はこの実験で2 control value と mode を維持したが、KeyFrames と length を維持しない。独立で作った keyframe context の未接続では時刻評価値が異なることを再現。同一 context を与えた観測時刻では一致するが、YMM4 host が自動的に context を再接続するか未確認。公式 Community の Shape 実装も CopyFrom を使うため、所有契約未確認のまま host-owned context を複製する修正は入れていない。

3/5値、全 animation 同値性、原因、通知、実機 save は未完了。R1〜R5 regression と新たな6 assertion は成功。Shape/StateTests build 警告0。YMM4 は起動していない。生成した独立画像は ignored、Git に生成 binary を含めない。

次工程: YMM4 の公開 host 側で KeyFrames と animationLength/FPS が ShapeParameter に結び付く契約と、正規の複数 control value 生成手順を確認し、独立で 3/5点と復元前後の評価を比較する。実機受入は安全な環境が確保できるまで BLOCKED。

証跡: r6-animation-api、deepequals-investigation、animation-state-comparison、keyframe-tests、shared-state、test-results と ../../artifacts/feasibility/r6/ の api、探索・最終試験・回帰・build logs。元画像は R3/R4 に保持。
