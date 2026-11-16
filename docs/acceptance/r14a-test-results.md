# R14-A テスト結果

2026-11-17、開始HEAD 4f02544bc3fb142d8ea6ae31c9d926a0473d47f5、.NET SDK 10.0.404。ログは artifacts/acceptance/r14a/run-20261117/、private pathが入り得るためGit管理外。

| 項目 | 結果 |
|---|---|
| Release / ReleaseTest build | PASS、各0 warnings / 0 errors |
| ReleaseInspection | PASS_WITH_NOTES: 既知hook IL参照 Release 0、ReleaseTest 17。全脆弱性の証明ではない |
| ReleaseSmoke / ShapeLifecycle | PASS_WITH_NOTES: WARP独立描画、設定変更、注入異常、Output所有権。YMM4 hostは未確認 |
| 計算器 | PASS 39/39 |
| DirectWrite / Direct2D | PASS_WITH_NOTES: probe、独立10ケース、実hostではない |
| R5 / R6 / R7 | PASS 9 / 6 / 6 |
| R12 / R12-A | PASS_WITH_NOTES 9 / 3、合成JSON・host projectではない |
| MIT | PASS: Copyright (c) 2026 hazimeyou、仮置きなし、ZIP内と一致。第三者義務は別途未確定 |
| 内部ZIP | PASS_WITH_NOTES: CRC、manifest SHA、4-file allowlist、LICENSE一致。runtime closureとhostは未検証 |
| 環境 | BLOCKED: optional featuresの取得に管理者権限必要、Hyper-V VM CIM namespaceが無効。既存VM無しと断定しない |
| git diff --check | PASS |

ZIP SHA256 87ce3aa2d0d5488d8ce23b4b0978271d78319e512e88e95b25f381c9b362bdd4、DLL SHA256 601335d95e9079e5a4e8629981993bcd5497cd73e7d32df168b7e9ebbc32d7b1。前回ZIPは指定hashに一致し変更なし。

包装初回はユーザー名単体走査が指定copyright名に反応して失敗。ユーザー名単体でなくC:\Users\と/Users/<username>/を既知pathとして検査する修正を行い、合成fixtureでcopyright名を許可、C:\Users\を拒否、実ZIP再検証成功。限定path検査であり秘密情報・個人情報の全検出は保証しない。
