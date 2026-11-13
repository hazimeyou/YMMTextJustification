# キーフレーム試験

KeyFrames をセット後 CopyFrom、または ShapeParameter の SharedDataStore 復元後、対象では source の frames [0,120] と Length 120 に対し復元は null と 0。線形2値 [10,90]、frame 30 は source 90、復元 30。復元に同一 KeyFrames と SetAnimationParameters(120,30) を与えると 0/15/30/45/60/90 の評価はどちらも90。frame120 は source NaN だったため一致を主張しない。キーと値の組合せは独立で作成したもので、host における妥当性と所有権は未確認。複製が必要か host が付与すべきかは設計契約が不明なため production 修正なし。

D01/D02 単純値を試験、D03 2 control value と2種類の補間を検証。D04/D05 の3/5 control value は Values が getter で公開 key insert のみでは values が増えず、正規生成法を確立できず NOT_RUN。探索時の frames 3/5 と values 1 は多点 test ではない。D06–D13 は個別検証 NOT_RUN。D14 は3 animation の先頭値のみ、D15 は10回先頭値を復元（多点 NOT_RUN）。同時刻の扱いも未確認。
