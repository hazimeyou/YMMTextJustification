# DeepEquals 調査 — 原因 UNVERIFIED

R5 再現: Animation(48,1,1000) の値を44にして別 instance に CopyFrom。公開された比較対象の一部（型、値、範囲、span、length、null KeyFrames、Bezier 座標）一致、DeepEquals(a,a)=true、a.DeepEquals(b)=false、逆も false。AnimationValue や Bezier は別参照。共有 KeyFrames に変更、Bezier.Points を同一 list にしても false（points-probe.log）。この実験では参照同一性、内部 ID、その他の内部条件のいずれが原因か切り分けできない。共有・変更していない非公開状態は読まず、比較仕様を推測で確定しない。

H02/H03/H05/H06/H09 は単純な再現範囲の公開数・値・type・範囲に差なし。H04 は別の非空キーケースで差を確認。H07 CopyFrom が keyframes と length をコピーしないことを観察。H08 shared frame/Bezier point のみ同じでも false、全参照同一性の影響は未確定。H01/H10/H11 は未確認。H12 store 経由でも DeepEquals false、原因の場所は未確定。コードの全 Bezier 座標も subset 比較するが他の公開継承状態・内部状態は網羅していない。

初期の探索ログは観察だけのケースに PASS ラベルを含む。最終 assertion の判定は animation-tests.log の R6 6件を使う。R5 初期失敗は解消・仕様と認定していない。
