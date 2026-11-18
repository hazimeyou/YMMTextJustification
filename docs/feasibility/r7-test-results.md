# 試験結果

R1 27 PASS、R2 DirectWrite probe PASS、R3/R4 独立描画10 cases PASS、R5 state 9 PASS、R6 animation 6 PASS、R7 contract 6 PASS / 0 FAIL。R6 の再現テスト PASS は DeepEquals と context 不一致が解消されたことを意味しない。R7 の多点試験は手動で context を再接続した条件に限定する。

ShapePrototype、StateTests、DirectWriteProbe、RenderHarness の4件の Release build は各0 warning / 0 error。R6 旧 From/To のテスト専用 CS0618 抑制を維持し、拡大なし。リソース exception・device lost、YMM4 実機、serializer、host context 自動接続は NOT_RUN。

方法: YMM4_DIR に SDK DLL を指定、dotnet build <project> -c Release、dotnet run --project StateTests -c Release、Prototype、DirectWriteProbe、RenderHarness を実行。ログは ../../artifacts/feasibility/r7/。再生成 PNG は ignored、Git には含めない。
