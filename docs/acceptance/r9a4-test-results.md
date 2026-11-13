# 合成テスト

| 項目 | 結果 |
|---|---|
| T01 correct user | NOT_RUN（対象 token 不在） |
| T02 wrong user | PASS：R9-A3 guard が wrapper 経由で probe 前に拒否 |
| T03–T04 admin / profile mismatch | NOT_RUN |
| T05–T06 unset / missing path | PASS：UNVERIFIED |
| T07 access denied | PARTIAL：synthetic deny file で DACL 読取 mask false、実 file 内容読み取りも拒否。一般化不可 |
| T08 read allowed | PASS：synthetic の AccessCheck read true |
| T09–T10 write / modify deny | NOT_RUN |
| T11 delete deny | PASS：synthetic 専用 file の明示 deny で DACL delete false。親 delete-child は別 |
| T12 parent | PASS：parent DACL を個別取得 |
| T13 reparse | NOT_RUN |
| T14 Unicode | PASS |
| T15 long path | NOT_RUN |
| T16 JSON | PARTIAL：probe output の JSON parse 成功、target wrapper output は NOT_RUN |
| T17 redaction | PARTIAL：synthetic JSON に path / SID なし、target output 未実施 |
| T18 output restriction | PARTIAL：wrong user では A3 guard が output 前に拒否、target reparse / race 未実証 |
| T19 rollback | PASS：synthetic marker のみ hash / 一覧確認後に削除 |
| T20 ZIP | PASS：9 entries、CRC、path、duplicate、抽出、checksums |

AccessProbe Release build 0 warning / error。個別 masks の DACL 評価は effective access ではない。対象 token / 昇格拒否 / network share / integrity / Windows 全機能の判定は NOT_RUN。tests log、synthetic-results.json、package-test.log、rollback-test.log は ../../artifacts/acceptance/r9a4/。
