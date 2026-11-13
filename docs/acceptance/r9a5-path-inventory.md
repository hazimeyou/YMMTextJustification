# 対象パスマップ（2026-11-14 UTC 調査）

個人 path の全文は Git 文書に記載しない。INSTALL_ROOT は R4 の環境記録に示す本番 YMM4 配置を指し、配置の現行性は別途確認が必要。

| ID | 用途・根拠 | 存在・状態 | 必要な保護と残件 |
|---|---|---|---|
| A01 | INSTALL_ROOT | VERIFIED: directory | 対象 token での read/write/delete UNVERIFIED |
| A02 | INSTALL_ROOT/user/setting、YMM4 公式 user backup 文書と version dirs | PARTIAL: directory と 4.56.1.0、4.57.0.1 が存在、owner は開発 user、ACL 継承、5 ACE、updated 2026-11-10T14:08:13Z。4.57.0.1 は 2026-11-11T14:36:22Z | 実行中の全設定保存先とは断定せず。対象 token UNVERIFIED |
| A03 | INSTALL_ROOT/user/plugin、公式 plugin 手順 | PARTIAL: directory、owner 開発 user、ACL 継承、5 ACE、updated 2026-11-11T14:35:31Z | host で実際に load されたこと・target token UNVERIFIED |
| A04 | user/project は存在、個々の本番 project 実保存先不明 | UNVERIFIED | path 確定しない |
| A05 | user/cache は存在、全 cache 先不明 | PARTIAL | target token・外部 cache 未確認 |
| A06–A08 | 開発ユーザーの Documents、APPDATA、LOCALAPPDATA | PARTIAL: OS 既定候補。LOCALAPPDATA/YukkuriMovieMaker/v4 が存在 | 実際の YMM 書込との関係未確定 |
| A09 | R8.1 private recovery ZIP と親 folder | PARTIAL: 対象 user の metadata denied は user report、raw evidence 未受領 | write/modify/delete と親の実効権限 UNVERIFIED |
| A10 | 本 repository | VERIFIED: Git root | target token UNVERIFIED |
| A11 | 既存 YMMPrint 環境 | UNVERIFIED: profile の内容は開発 context から読めず | 推測で設定しない |
| A12 | 専用環境 | BLOCKED: 未作成 | target user で親・重複・ACL 等確認後 |

本番設定の内容や project 本文は読んでいない。公式: https://manjubox.net/ymm4/faq/startup_trouble/manualupdate/ と https://manjubox.net/ymm4/faq/plugin/how_to_use/ 。ACL 数は effective permission を示さない。
