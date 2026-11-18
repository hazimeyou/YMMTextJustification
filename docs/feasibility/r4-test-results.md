# テスト

- R1 27 PASS / 0 FAIL / 0 skip、合成幅。
- R2 DirectWrite probe PASS、実フォントの計測。
- R3 6ケースの独立描画再実行 PASS、R4 追加4ケース PASS。個別 assertion は render.log とコードを参照。全画像の目視確認は未実施。
- Shape Release build PASS、0 warnings / 0 errors。runtime や統合試験は NOT_RUN。
- E01–E15 BLOCKED / NOT_RUN、隔離条件未達。

再計算ベンチ: 1000文字、100回、初回 warm-up 後の layout 作成・cluster取得の平均と managed allocation、process private memory 差を render.log に記録。再使用 metrics と比較したが cache 実装の検証ではない。private bytes は process 全体の snapshot 差で native memory や leak の証明ではない。描画時間は単発観測、YMM4 全体へ外挿不可。

再現: YMM4_DIR に読み取り専用の互換 DLL フォルダーを設定し、dotnet run --project Prototype -c Release、dotnet run --project DirectWriteProbe -c Release、dotnet run --project RenderHarness -c Release -- artifacts/feasibility/r4/renders、dotnet build ShapePrototype -c Release。
