# R8 保全検証結果

- Git bundle を非公開ローカル作業領域に作成し、git bundle verify、別クローン、commit d6219420bd79c920c0f89d187696a963429bac9d の存在と R1〜R8 branch refs を確認。元の作者情報と過去 log のユーザー名を含むため user-facing ZIP には含めない。off-device backup はない。
- SourceBackup ZIP は commit d6219420bd79c920c0f89d187696a963429bac9d の source、project、tests、docs、package script の sanitized snapshot（履歴と過去 artifacts 除外）、76 entries、74437 bytes、SHA256 4f54a6276c88b081443dc522253773eb8e29427f67df98297f5c32935189a13d。個人名の既知文字列検査、CRC、path/重複、source inventory を検証し、展開後に Shape build 0 warnings/errors、state 9 / R6 6 / R7 6 PASS。redaction は既知文字列の確認であり一般的な秘密情報検出の保証ではない。
- Evidence ZIP は R8 reports、sanitized R8 logs、試験 package docs、R5 初期 failure の sanitized log と bundle 検証要約、33 entries、19012 bytes、SHA256 1caa4c6d88a6acd8265cdcdc0af89292006edf719f8b8ef3677dbe10b0eb3c88。CRC、path・重複、既知文字列の不在を確認。
- 初回 source export は docs 内に個人 GitHub 識別子が存在し中断した。未完成 ZIP は個人作業領域に退避、一般の固有識別子 redaction を追加して別試行に成功。1回の異なる修正。source zip は既存の個人 URL を置換しており raw repository と byte-identical ではない。

各 ZIP は artifacts/packages/r8/ に置く。source の履歴欠落、第三者再配布条件と host 統合未確認により全体 PARTIAL。今後さらに commit が追加される場合、この時点 snapshot と commit が一致しない点に注意。
