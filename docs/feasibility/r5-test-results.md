# 試験結果

Shape Release build PASS 0 warnings / 0 errors、StateTests Release build PASS 0 warnings / 0 errors。R1 27 PASS、R2 DirectWrite probe PASS、R3/R4 独立描画10ケース PASS。StateTests 最終 9 PASS / 0 FAIL。state-tests-initial-failure.log は DeepEquals の失敗と obsolete setter 警告を記録。DeepEquals の動作原因や animation 全状態は未解決。最終の first-value test は範囲を限定しており元の DeepEquals 失敗の解消を主張しない。

キャッシュ key/hit/miss は存在せず NOT_APPLICABLE、host での再描画と device recreation は NOT_RUN。独立 JSON record は実 YMM4 保存ではない。YMM4 起動・実機試験は実施禁止のため NOT_RUN。

再現: YMM4_DIR を互換アセンブリの読み取り先に設定し、dotnet build ShapePrototype -c Release、dotnet run --project StateTests -c Release、dotnet run --project Prototype -c Release、dotnet run --project DirectWriteProbe -c Release、dotnet run --project RenderHarness -c Release -- artifacts/feasibility/r5/renders。
