# R4 最終報告 — PARTIAL

R3 の clean HEAD を引き継ぎ、要求された R4 branch で実施。ローカルの user フォルダーや official docs を確認したが、同一ユーザー起動による profile・registry・cache・外部 process 等の完全な隔離を確認できず、YMM4 を起動しなかった。E01〜E15 は BLOCKED / NOT_RUN。本番プラグイン導入、ユーザー作成、管理者変更は行っていない。

独立 Direct2D harness を拡張し、Yu Gothic / Arial、10描画ケース、ink pixel bounds と advance、長文、再計算、管理ヒープ allocation、異常入力を測定。R1 27件、R2 probe、R3 6ケース、Shape build は成功。実際の font fallback、Shape cache、YMM4 runtime と serialization は未検証。計算器と原文は保持し、production code に修正は加えていない。独立ハーネスの機能拡張のみ。

次: 文書化されたローカル隔離の根拠とアクセス制御を確保し、C01–C12 を再評価してから実機検証する。専用 Windows ユーザーの作成を無断で行わない。推測や事後監視だけで起動可としない。

証跡: r4-local-environment.md、r4-write-locations.md、r4-isolation-boundaries.md、r4-launch-methods.md、r4-plugin-acceptance.md、r4-rendering.md、r4-test-results.md、../../artifacts/feasibility/r4/ のログと renders/ の画像。R1/R2/R3 の証跡は保持。
