# R13-A2 検証結果

総合 PARTIAL。安全な独立成果を確保したが実ホスト・ライセンス・完全なIL監査が未完了。

| 項目 | 判定 | 根拠・制限 |
|---|---|---|
| T01–T07 | PASS | clean専用worktree、hook/IVT棚卸し、ReleaseTest/Release 0 warnings/errors |
| T08, T10–T12 | PASS_WITH_NOTES | PE metadataと代表文字列: Release hook引数とfriend不在、test構成には存在。未知の入口を全証明しない |
| T09 | NOT_RUN | 全IL opcode解析は行っていない |
| T13–T18 | PASS_WITH_NOTES | ReleaseTest ShapeLifecycle、実COMとhook境界の失敗を区別。ホスト契約未検証 |
| T19 | PASS | 39/39 |
| T20 | PASS | DirectWrite probe |
| T21 | PASS_WITH_NOTES | 独立Direct2D 10ケース、実ホストではない |
| T22–T24 | PASS_WITH_NOTES | StateTests Releaseで状態・Animation・synthetic JSON。ホスト自動接続と保存未検証 |
| T25 | UNVERIFIED | 参考経緯とGit導入時期を確認、版固定の行単位由来比較は未完 |
| T26–T29 | UNVERIFIED | 公開条件とupstream licenseを調査、DLL由来・SDK許諾・義務未確定 |
| T30–T32 | PASS | 内部ZIP、CRC、allowlist、manifest内SHA-256再検証 |
| T33 | PASS_WITH_NOTES | Release metadata検査後のDLLを同梱、runtime closureは未確定 |
| T34 | PASS_WITH_NOTES | 既知ユーザー名/C:\Users のUTF-8/UTF-16 scanのみ、完全な個人情報検出ではない |
| T35 | PASS_WITH_NOTES | 同一環境の2回の無PDB Rebuildハッシュ一致 |
| T36 | PASS | git diff --check |
| T37 | PASS_WITH_NOTES | YMM4起動・本番への明示変更なし。全面監視は未実施 |

証跡 artifacts/release-audit/r13a2/run-20261117/。ログにローカルパスを含み得るためGit管理外。ZIP SHA256 4fd5181b12f5d47713c63235a719e635f02bf45baee1b059f280c2a820b394a8。packageは内部監査のみ、licenseなし、配布完全性は未確認。ReleaseSmokeは独立正常描画と設定変更のみ、ホストの受入ではない。初回smoke compileはSystem.IOの不足とFrameTime曖昧参照で失敗し、using/型修飾で修正し再実行成功。metadata test初回は並列restore競合でassets未生成、ビルド完了後の再実行成功。
