# R9-B プリフライト — NOT_READY

| ID | 状態 | 根拠・残件 |
|---|---|---|
| J01 | VERIFIED | enabled local account 存在 |
| J02 | PARTIAL | Administrators 直接非所属、Users 直接所属。effective token 未確認 |
| J03 | PARTIAL | 別 profile record / path 存在、内部未読取 |
| J04–J08 | UNVERIFIED | HKCU / AppData / LocalAppData / Documents / TEMP の実際の context 未取得 |
| J09–J13 | UNVERIFIED | 本番 settings/project/plugin、private backup、既存 YMMPrint の対象 token による effective access 不明 |
| J14–J16 | BLOCKED | 専用 app/plugin/project 未作成 |
| J17 | UNVERIFIED | ProgramData 等の実利用・影響・rollback 不明 |
| J18 | PARTIAL | 現ユーザーの build 参照確認、対象 host で解決未確認 |
| J19 | VERIFIED | R8 ZIP SHA256、manifest、CRC 一致 |
| J20–J21 | UNVERIFIED | evidence transfer / rollback は設計のみ |
| J22 | BLOCKED | 調査時 YMM4 process 1件、単一起動・競合未確認 |
| J23–J24 | UNVERIFIED | 対象ユーザー context と起動方式未確認 |
| J25 | PARTIAL | 既存 user 利用は指示済み、ACL変更・管理者操作・実機実行は今回非対象 |

重要境界が未検証／blocked。R9-A2 は YMM4 を起動せず R9-B は別タスク。現 user が本番ファイルを変更して権限を試すことはしない。
