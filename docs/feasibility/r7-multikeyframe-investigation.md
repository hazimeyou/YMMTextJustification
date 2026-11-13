# 多点の生成

R6 の Animation.SetKeyFrames と個別 Animation の edit lifecycle だけでは values は増えなかった。R7 の別経路: ShapeParameter.SetKeyFrames → keyframes.Insert → ShapeParameter.SetAnimationParameters → ShapeParameter.BeginEdit → AnimationType 変更 → ShapeParameter.EndEditAsync。3/5 keyframe で values 5/7 が生成され、公開 AnimationValue.Value を変更できた。public API の組合せとして独立実行できたが、公式の唯一の生成手順・host の実装順とまでは確認していない。

3 keyframe /5 values 線形、5 keyframe /7 values 加減速で SharedDataStore 復元後に同一 context を手動再接続。0,15,20,25,30,50,60,80,90,100,110,119,120 frame、total120 / 30fps の13点は全差 <=1e-9（実際差0）。異なる間隔も含む。値・mode と変更独立性を assertion。3点・5点は keyframe 数であり endpoint を含む control value 数ではない。範囲外、random、Bezier 各制御点、実 host と serializer は未検証。ログ ../../artifacts/feasibility/r7/contract-tests.log。
