# R13-A テスト結果

Run artifacts/release-audit/r13a/run-20261116、開始HEAD 0c839d2b4cb5d13ddffa9c8fc41bcc30c917b386、YMM4 Lite 4.57.0.1参照、.NET SDK 10.0.404。

| ID | 判定・証拠 |
|---|---|
| T01–T08 | PASS: Git/SDK/csproj/NuGet/CopyLocal調査。PackageReferenceなし、SDK7 file reference |
| T09–T10 | PASS_WITH_NOTES: 静的依存とSDKローカル存在を分類、host供給・native遅延loadはUNVERIFIED |
| T11–T14 | UNVERIFIED: ライセンス/販売/NOTICE/ソース義務を調査、プラグインlicenseとCommunity由来・SDK条件未確定 |
| T15–T19 | PASS: restore、2通常Rebuildと2無PDB Rebuild各成功、同一構成のDLL hash一致、0 warnings/errors |
| T20 | PASS_WITH_NOTES: 内部3fileのみ。runtime closure/license/host未確定で正式配布完全性はBLOCKED |
| T21–T24 | PASS: ZIP作成・展開・allowlist/CRC/path/hash検証。ZIP 712adbb8...3b90 |
| T25 | PASS_WITH_NOTES: ZIPにSDK DLL/PDB/tests/logsなし。ただし本体内のtest hookあり |
| T26 | PASS_WITH_NOTES: 既知ユーザー名とC:\UsersのASCII/UTF16検査、完全な秘密情報scanではない |
| T27 | FAIL: Release DLLにinternal fault hooksとunsigned friend assembly metadataが含まれる。一般公開せず内部監査に限定 |
| T28 | PASS_WITH_NOTES: READMEは未検証導入/host対応を明示 |
| T29 | BLOCKED: 本体LICENSE未決定。架空licenseを同梱しない |
| T30 | PASS: 設定/保存制約明記 |
| T31–T32 | PASS_WITH_NOTES: package DLLに差し替えた独立ShapeLifecycleTestsとStateTests成功、host不可 |
| T33 | PASS: 39 layout tests |
| T34 | PASS: DirectWrite probe |
| T35 | PASS_WITH_NOTES: 独立Direct2D10 casesとR4画像byte一致 |
| T36 | PASS_WITH_NOTES: R5 9/R6 6/R7 6、R12 config 9（うち1観測）、R12-A JSON 3 |
| T37 | PASS: git diff --check |
| T38 | PASS_WITH_NOTES: YMM4起動/本番設定操作なし。全面監視ではない |
