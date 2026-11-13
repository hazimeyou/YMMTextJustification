# テスト結果

R1: 27 PASS / 0 FAIL。R2 DirectWrite probe PASS。R3/R4 独立描画10 cases PASS。R5 state 9 PASS、R6 6 PASS / 0 FAIL（失敗の再現を期待する assertion 2件を含む）。最終 build は Shape と StateTests 各 0 warnings / 0 errors。旧 From/To はデータ生成のため試験内に限って CS0618 を明示抑制している。ログは ../../artifacts/feasibility/r6/。

R5 DeepEquals mismatch は再現 PASS、原因未確定。キーフレーム context 損失は MISMATCH を再現、host が補完するか NOT_RUN。3/5個の control value、完全な状態比較、resource lifecycle / device lost、実機 project save は NOT_RUN。

探索: keyframe set の順序・SetAnimationParameters・BeginEdit/EndEdit を変えても正規の多点生成法は確立できず、旧 from/to では2値を生成。探索ログの PASS は例外なく観察が終了した意味で同値性 PASS ではない。最終 assertion の結果を優先。
