# R9-B 起動前プリフライト — BLOCKED

| ID | 要件 | 現在 |
|---|---|---|
| H01 | 専用 user | BLOCKED：未作成 |
| H02 | 非管理者 | UNVERIFIED：対象 user 不在 |
| H03–H07 | profile、HKCU、AppData、Documents、TEMP 分離 | UNVERIFIED |
| H08–H10 | 本番設定・project・plugin への書込禁止 | UNVERIFIED：実効権限未検証。設定・project の読取も禁止する |
| H11–H13 | test app、plugin、project | UNVERIFIED：空の現ユーザー用構造見本のみ |
| H14 | shared write | UNVERIFIED：ProgramData 等あり |
| H15 | rollback | UNVERIFIED：設計のみ |
| H16 | evidence export | UNVERIFIED：専用受渡し先・権限未決定 |
| H17 | plugin ZIP integrity | VERIFIED：R9-A で hash、CRC、manifest と sums を再確認 |
| H18 | dependencies | PARTIAL：公開参照・ローカル build 確認、test host 解決未確認 |
| H19 | production process conflict なし | BLOCKED：調査時 YMM4 process 1件。既存 process を操作しない |
| H20 | user authorization | BLOCKED：作成・必要な管理者変更は未承認、R9-A は実行対象外 |

H01–H20 の重要項目すべてが VERIFIED になり、安全な共有境界と rollback が成立するまでは YMM4 を起動しない。各項目は R9-B 直前に再測定し、process の終了を自動で行わない。
