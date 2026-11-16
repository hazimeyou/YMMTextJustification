# R13-A3 テスト結果

Run artifacts/release-audit/r13a3/run-20261117、基点 869a221e6813a8b3e22a9dd00873d3e57537ae92、SDK 10.0.404、YMM4 SDKは独立参照のみ。

| 項目 | 判定・実測 |
|---|---|
| M01–M08 | PASS_WITH_NOTES: clean専用worktree、upstream SHAと2ファイル比較。歴史的に実際に参照した版とコピーの有無は未確定 |
| M09–M12 | UNVERIFIED: 公開license/SDK説明とDLL実体を調査。由来、契約、法的義務は確定できない |
| M13–M18 | PASS_WITH_NOTES: Release/TestのPE metadataとmanaged IL既知名照合。対象外は assembly audit参照 |
| M19 | PASS_WITH_NOTES: ReleaseTestの実ShapeSource異常系、COM実失敗と注入境界の違いはログを参照 |
| M20 | PASS: Release独立WARP描画と設定変更 |
| M21 | PASS_WITH_NOTES: 代表モード・合成JSONのboundsのみ一致。lineやpixel比較はNOT_RUN |
| M22 | PASS_WITH_NOTES: ReleaseTestのOutput ownership、実host未確認 |
| M23 | PASS: 39/39 |
| M24 | PASS: DirectWrite probe |
| M25 | PASS_WITH_NOTES: 独立Direct2D 10ケース |
| M26–M28 | PASS_WITH_NOTES: R5 9/R6 6/R7 6/R12 9/R12A 3、合成データのみ |
| M29–M30 | PASS: Release/ReleaseTest build 0 warnings/errors |
| M31 | PASS_WITH_NOTES: 内部ZIP allowlist/CRC/manifest SHA。ライセンス・runtime closureは未確定 |
| M32 | PASS: git diff --check |
| M33 | PASS_WITH_NOTES: 禁止操作を行わず、全環境監視までは未実施 |

以前の内部ZIP SHA256 4fd5181b12f5d47713c63235a719e635f02bf45baee1b059f280c2a820b394a8 をread-only確認。今回無PDB DLL SHA256 3d68af5d0d204b80143a28b3877563977e67932def0bc2fb68185a99b34f7c0e と異なるため新ZIPを作成（差の原因は未調査）。新ZIP SHA256 363706d38d5026ec5537981f4d0c4a902e141773aae07764cd0d2f2f3ad03159、3ファイル。known-path scanのみで機密情報の完全不在は証明しない。packageは正式配布不可。
