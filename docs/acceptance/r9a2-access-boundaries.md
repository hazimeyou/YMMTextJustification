# 本番アクセス境界 — UNVERIFIED

| 対象 | 観察 | 実効権限 |
|---|---|---|
| C01–C06 本番 app / user / plugin / setting / cache / project | 既存 user/plugin/setting の ACL は読み取り可、継承 sandbox group allow あり | YMMPrintTest の read/write/modify/delete は UNVERIFIED |
| C07–C09 本番 Documents / AppData | 個別権限・共有先の特定未実施 | UNVERIFIED |
| C10 Private Recovery Backup | protected ACL、Users/sandbox group の直接 allow なし。owner/SYSTEM/Administrators allow | 対象 token の実効権限は UNVERIFIED |
| C11 開発 repository | 継承 sandbox group allow | 対象 token の実効権限は UNVERIFIED |
| C12 その他データ | 網羅不可能 | UNVERIFIED |

ACL の列挙は group 展開、親 traverse、deny、特権、別サービスを考慮した access check ではない。本番で書込・削除テストは行わず、対象ユーザーを impersonate せず、credentials を取得しない。安全な Windows の access check を対象 token で実行できる方法は未確認。
