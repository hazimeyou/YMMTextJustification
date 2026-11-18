# 書き込み境界

| ID / 対象 | 状態 | 保護・再開条件 |
|---|---|---|
| C01 app | PARTIAL | 別 app 先を設計。正式な利用条件・コピー・アクセス未確認 |
| C02 user / C03 plugin | PARTIAL | 本番 user と user/plugin 存在。別 profile と app/user を使い test user の実効権限を確認 |
| C04 cache / C05 project | UNVERIFIED | test 側への固定と本番の読み書き遮断を確認 |
| C06 temp / C07 APPDATA / C08 LOCALAPPDATA | UNVERIFIED | 別ユーザーで実際の path・アクセス確認 |
| C09 PROGRAMDATA | UNVERIFIED | 同一機械共有。Users 書込 ACE 観測、各対象の実効権限・YMM4 利用先不明 |
| C10 Documents / C11 HKCU | UNVERIFIED | 別 profile / hive を実際に確認 |
| C12 HKLM | UNVERIFIED | マシン共有、標準権限でも依存するサービス経由を含めた影響不明 |
| C13 services / C14 pipe・mutex / C15 helper | UNVERIFIED | 利用、ACL、single-instance、競合、停止手順不明 |
| C16 crash dump / C17 event logs / C18 other | UNVERIFIED | OS の共有ログと dump の行き先・影響未調査 |

所有・実効権限と rollback が不明な場所は、観測や候補 path のみをもって隔離済みとしない。全域に共通する rollback は新規リソースと書き込み先の確定後に対象を限定する。読み取り監視や ACL だけでは YMM4 の全書込先を証明できない。
