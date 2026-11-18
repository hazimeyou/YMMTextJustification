# R13-A4 内部リリース候補

結果 PARTIAL / 正式リリース NOT_READY。SDK 10.0.404、net10.0-windows、SDK参照環境YMM4 Lite 4.57.0.1（実機対応保証ではない）。R13-A3基点 a089f0cd38dd42cd615af1e87ffb0601ed4ce768。既存codeに機能変更なし。

ユーザーはplugin本体をMITと指定。標準MIT本文をLICENSEに整備したが著作権者名は確認できず `[copyright holder to be confirmed]` は仮置き。Git authorは権利帰属の証明ではない。第三者表示・義務をMITで置き換えない。Communityをユーザーの開発資産とする指示を記録するが、その配下の第三者権利と参照コードの由来・条件は別途確認が必要。SDKの使用/配布条件も未確定。

参照７DLLはすべてPrivate=false。Release出力と内部ZIPにYMM4 SDK、Vortice、SharpGenを同梱しない。ホストが互換依存を実際に提供するかは未検証。詳細はR13-A3依存・license台帳を参照。

内部ZIPはShapePrototype.dll、README.md、LICENSE、THIRD_PARTY_NOTICES.mdの４件。CRC、allowlist、重複/パス、manifestのSHA256、展開後hashと抽出DLL inspectionを確認。ZIP SHA256 7c3db489ff7321b850bec7f1e4b294054c97ee1e251f520ae16121a5e3f1057f、DLL SHA256 80ae5ec77e06e49fa4132b2565423f28e4cdfed46dccc431f820b2a4721acb2b。同一環境再ビルドとZIP再生成は同じhash。既知ユーザー名とC:\UsersのUTF-8/UTF-16走査は限定的で、個人情報・secretの完全不在を保証しない。仮LICENSE・権利未確定・host未検証により正式公開禁止。

Run artifacts/release-audit/r13a4/run-20261117、個人パスを含み得るbuildログはGit対象外。Release、ReleaseTest、inspection、WARP smoke、ShapeLifecycle、39 layout、DirectWrite、独立Direct2D 10ケース、StateTests R5 9/R6 6/R7 6/R12 9/R12A 3はいずれも今回実行成功。既知hookのIL参照はRelease 0/Test 17。managed ILと既知識別子の限定検査であり、すべての侵入経路を否定しない。ReleaseTestの境界注入は実COM失敗と区別する。0 warnings/errors。実ホストE2EはNOT_RUN。

| 優先度 | 次の作業 |
|---|---|
| P0 | 著作権者を確定しMIT noticeを完成。Community内部の第三者権利、実際のコード由来とSDK利用・有料頒布条件を確認 |
| P0 | 本番・既存環境を守る実機受入境界を確立し、許可を得てから実機受入 |
| P1 | プラグイン認識、依存解決、設定、animation、保存/再読込、動画出力を実機検証し導入手順を確定 |

ユーザー承認なしにVM/ACL/YMM4を変更せず。R9-B NOT_READY、正式リリース NOT_READY。
