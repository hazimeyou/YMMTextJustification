# R16 独立開発と検証結果

VM 不要工程の判定は PASS_WITH_NOTES。VM 受入状態は WAITING_FOR_SHARED_VM。リリースは NOT_READY。基点は R15 の 6f729bd3b1f396325f15b5898476b46a7a19267c、remote なし、clean を確認して専用 worktree と指定ブランチを作成した。既存 R14-C の生成方法と履歴を継承する。

## 変更とレビュー

回転、縦横/各軸の拡縮、Shift による比率固定、幅ドラッグ、数値同期、Undo、Escape とキーボード移動を追加した。操作は画面の DPI 非依存座標を使い、回転中心はグループの左上。ドラッグ中は viewport と倍率を固定し、完了後に全体を収め直す。幅は確定時に既存 Width Animation の先頭値へ反映する。

プレビューは WARP 上の実 ShapeSource を通して Direct2D で描画する。WPF は bitmap と選択枠・ハンドルを表示する。初期フレームを対象とし、表示は最大 2048×1200 px。長文は自動縮小する。字形・字間・色・変形に別の WPF テキスト描画処理を使わなくなった。

グループ ID を後方互換の省略可能項目として追加した。旧データは読込時に ID を付け、次回確定時に保存する。変更前後で一意の行全体を対応付けられるときは、行中に同じ文字列が複数あっても各グループを維持する。変化した同一行中の重複など、対応が曖昧なものは初期設定へ戻る。グループごとの整形による境界でのカーニング・合字の違いは、独立して変形する単位を明示する仕様として維持する。

レビューで修正した点は、未反映の数値が選択変更で失われる問題、幅と補正の同時編集、空の command list の境界を使った異常な縮小、重なるグループによる選択ハンドルの隠れ、legacy ID 読み込み。既知の Critical/High は残っていない。独立テストの手順はプログラムによるジェスチャー座標と WPF イベントを使う。

## 今回のテスト

| 対象 | 結果 | 確認範囲 |
|---|---|---|
| Release / ReleaseTest | PASS | 既存 SDK、.NET 10.0.404。Release 0 warnings / 0 errors、ReleaseTest もビルド・異常系完走 |
| 計算器 | PASS | 39 件 |
| DirectWrite / Direct2D | PASS | probe と既存独立 10 ケース、透明描画/500 回描画 |
| R5 / R6 / R7 | PASS | 9 / 6 / 6 |
| R12 / R12-A | PASS | 9 / 3、具体型の SDK 合成 JSON |
| R15/R16モデル | PASS | 既存 7 ケースと ID・行文脈の新規ケース |
| WPF操作 | PASS | 丸/四角/幅ハンドル存在、回転/拡縮/移動の座標計算、数値、幅、Undo、Esc、矢印、無効値、縮小window、プログラムで150% DPIを設定 |
| SDK property binding | PASS | 実 ItemProperty/Create2 と編集ボタンからウィンドウを開く。確定は BeginEdit/EndEdit 各1回、キャンセルは0回。グループと幅を反映 |
| 描画 | PASS | 実 Source の変形、全体色/個別色のpixel計測、Transform復元、異常後Output保持 |
| プレビュー/保存後描画 | PASS | 日本語、混在、空、1200文字分割。初期生成とグループJSON復元後で全pixel一致。実ホストとは条件が異なる |
| Output / cleanup | PASS | 既存 ShapeLifecycle の実COM異常とhook注入、後続解放、旧Output、再描画 |
| ReleaseInspection | PASS | managed ILとmetadataで既知hook参照0、friend指定なし。未知の全入口を保証する検査ではない |
| 内部候補 | PASS | ZIP allowlist/CRC/hash/既知path走査、抽出DLL一致と再inspection |
| 実YMM4/実プロジェクト/動画 | NOT_RUN | 共通VM受入で実施 |

証跡は artifacts/release-audit/r16/run-01/。画像は images/ に4枚、従来描画10枚は renders/、各テストとビルドは同ディレクトリの log。ローカルパスを含むログと生成バイナリはGit対象外。

実機受入では、物理マウス/モニターのDPI、ホストのUndo/Animation時刻と保存、プロジェクト再読込、GPU・依存解決・動画を確認する。独立プレビューは同一Sourceを使うためglyphの経路を共有するが、ホストの合成・表示条件は未測定。

## 候補と依存

candidate/YMM4-TextJustification.ymme SHA-256 は ecf3f8982634c4407f4d659149f71b81393cbe4f001764db68dcc9e2de7a5249。
DLL SHA-256 は 6dcc77b5ffeef44c01f10c9a1af72718cb88ea654cca2162b3f326769118305b。

SDK参照環境は YMM4 Lite 4.57.0.1、.NET 10/WPF。プレビューのため既存ホスト提供の Vortice.Direct3D11/DXGI に明示参照を追加し、Private=false にした。NuGet依存の追加はない。実ホスト依存解決と第三者条件の確認は継続事項。MIT Copyright (c) 2026 hazimeyou を保持。

handoff/ に候補、手順、合成テキスト、ハッシュをまとめる。実プロジェクトは共通VMの新規作成手順で得る。YMMTestLabManagerへの登録・通信、VM操作、製品環境への導入は実施していない。
