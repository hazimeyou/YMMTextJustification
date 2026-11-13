# CopyFrom の確認範囲

R6 再現と R7 test: 文字設定と単一・2値を保持。R7 は3 keyframe（20,60,100）で5値 [20,30,40,50,60]、5 keyframe（10,25,50,80,110）で7値 [20,30,40,50,60,70,80] を確認し、mode は各々直線/加減速として復元。source の値変更後も destination の先頭値は独立。比較は両方に同じ keyframes と長さ120 / FPS30を手動で設定して実施。

R6 の別の実験では CopyFrom / SharedDataStore のみでは KeyFrames が null、Length 0。復元元は [0,120] / 120、frame30 の評価が 90 対 30 と異なった。同一 context を手動で与えた時に比較したフレームは一致。CopyFrom は host context の再接続なしに評価同値性を保証しない。仕様上の責務または bug かは未確定。通知の詳細、default/range が異なる instance、全 Bezier と異常値は未検証。3回の独立反復で先頭値復元と DeepEquals false を確認した。
