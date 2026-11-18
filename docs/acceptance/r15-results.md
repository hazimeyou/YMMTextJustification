# R15 独立検証

基点は R14-C の 8cbda1a73126184013824a5cb8ac04d8d9d25d58。R14-A の成果を含む。SDK 10.0.404 と既存の YMM4 Lite 参照を使用。

| 確認 | 判定 | 実測 |
|---|---|---|
| Release、ReleaseTest | PASS | Release は警告・エラー 0。ReleaseTest で ShapeLifecycleTests を完走 |
| 既存回帰 | PASS | 計算器 39、DirectWrite、独立 Direct2D 10 ケース、状態 R5/R6/R7/R12/R12-A は 9/6/6/9/3 |
| 新規モデル・合成保存 | PASS | 7 ケース。書記素・任意分割・同一行結合、重複・移動、長文、異常値、先頭行、SDK JSON と SharedDataStore |
| 独立描画 | PASS | 両軸の補正・回転・倍率を含む範囲、再計算後の手動補正、Target の Transform 復元、不正データ後の以前の Output、全体色と個別色の実画素 |
| 編集ウィンドウ | PASS | 独立 STA の分割・Undo・キャンセル・確定結果。マウスの実操作と YMM4 のプロパティ反映は未実施 |
| パッケージ | PASS | 4 ファイル、CRC、SHA-256、既知プロファイルパス走査、抽出 DLL の既知テスト hook と friend assembly の不在 |
| 実 YMM4 受入 | NOT_RUN | VM の一覧照会はアクセス権不足。利用可能な検証 VM を確定できず、製品環境には導入していない |
| 実プロジェクト保存失敗、再読込、動画出力 | NOT_RUN | ホスト側の挙動は未実施 |

証跡は `artifacts/release-audit/r15/run-01/`。内部パッケージは `r15-candidate/YMM4-TextJustification.ymme`（SHA-256 `388b13ea0971847a81f7f9b0735f5e64b12c44a910e06a1e44bbbb9f84502328`）。抽出 DLL SHA-256 は `29d882ff4a786678b171485e3fad56fb98962b4fb6d12c2b11de21a51603159c`。

R14-C の生成手順を再利用。従来の README の checkout 改行差を正規化し、旧候補の既知 SHA-256 を再現した。R15 は改行を LF に統一する。リリース判定は NOT_READY。次は隔離済み YMM4 で編集ウィンドウの入口・操作・保存再読込を通し、依存解決と出力を受け入れる。
