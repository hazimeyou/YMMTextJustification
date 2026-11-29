# v0.1.0 公開前チェック・監査と残件

v0.1.0は初期一般公開版、v1.0.0は別の正式安定版。現在は公開承認・実機受入待ち。リポジトリのPublic化、タグ、Release公開、SNS投稿を自動的に許可しない。

## 候補の固定

1. mainとの差分、PRの依存、完全sourceHead、cleanな作業ツリーを確認する。
2. [開発手順](../development.md)の15工程を新しい結果ディレクトリで実行する。
3. Releaseにhook/friendがないこと、版とDLL内完全SHAがsourceHeadに一致することを検査する。
4. YMMeの4files allowlist、CRC、SHA-256、SDK/EXE/PDB/個人path不在を確認する。
5. 同じソースのGitHub Actions成功とArtifact内hash/manifestを確認する。PR仮想mergeの候補とbranch HEADの候補は区別する。
6. sourceHead・YMMeの完全hashを指定して[実機受入](../acceptance/host-acceptance.md)を実施する。
7. 履歴の公開露出と[由来の権利確認](../legal/source-provenance.md)を判断し、Public化とRelease公開を別々に承認する。

SDKはYMM4 Lite 4.57.0.1、.NET SDKは10.0.404固定。既存設定のCLR識別子・enum値・AssemblyVersion1.0.0.0は維持する。古い未公開0.2.0-preview.2よりFileVersionが小さくなるため、上書き/rollbackを実機受入に含める。

## 解消済みの描画問題

PR #4 HEAD 84820b7b5ffe9a57744c3b5ccbc29c117b232949は、空cropの隠れた文字を複数枝の合成で再表示する問題と、Copy+透明消去を欠落させる問題があった。別CodexエージェントがHigh 2件を再現し、R20で修正した。原PR単体の無修正マージを承認する結果ではない。

修正は内容を持つ複数枝/直接描画との混在/特殊ブレンドを未適用にして元画像を保持するもの。エフェクト56件、計算器39件、独立6再現ケース等で検証。旧プレビューのユーザー成功報告はv0.1.0候補の実機成功ではない。別Codex工程レビューを外部第三者承認と混同しない。

## 保持する公開監査の結論

2026-11-29、c5da98027dfce8306be05ff6a1c03e996b3a95ccまでの全refs 62 commits/770 blobs/1,218 objectsを別Codexエージェントが走査した。PR #1〜#4の関連refs/本文、既存Artifact 10件、作成後のPR #5仮想mergeの同一treeとCI Artifactも確認した。

確認できた資格情報・秘密鍵・machine SIDは0。Gitleaks 8.30.1の全履歴raw1件は、旧SDKログの空PublicKeyToken欄token=と次行DLL名による誤検知。該当全7行の版数構造を照合した。最終追加差分の検出0。独自のUTF-8/UTF-16 credential/private-key/JWT走査でも確認された秘密は0。pattern走査は未知形式や画像内データの不存在証明ではない。

**Medium HM-01**: 過去のownerローカルpath、検証アカウント/ACL/Recovery運用情報がGit履歴に残る。現在の不要資料を削除しても過去blobは残り、Public化時の露出判断が必要。履歴を書換えたり、既存worktree/Recoveryを削除したりしていない。現在のファイルと履歴の監査を分け、公開前に最終追加差分も確認する。

到達不能objects、削除済refs、期限切れArtifact、全Actions生ログ、外部システムは包括対象外。SDK PublicKeyTokenは認証Tokenではない。過去の合成画像とテストfixtureを、ユーザーの実projectとは扱わない。

## 依存関係・ライセンス

製品csprojのPackageReference/ProjectReferenceは0、明示SDK Referenceは9、すべてPrivate=false。NuGet0はruntime依存0を意味しない。.NET/WPF、YMM4/Vortice/SharpGen等はホスト側参照で、同梱しない。実ホストの依存解決は受入待ち。

MITと既存の同一権利者の別名を維持。Vortice/SharpGen/MathematicsはDLLの宣言revisionと固定公開MIT本文を確認し[NOTICE](../../THIRD_PARTY_NOTICES.md)に記載した。これは第三者バイナリのソース再現証明ではない。Community参考範囲の由来確認は残件で、法的clearanceとはしない。

## 不要資産の整理

ユーザー承認に基づき過去の工程別報告・受入ログ・合成画像、旧ACL/Windows権限調査・Recovery ZIP生成・旧packager・未使用比較ツールを現行treeから削除した。ソリューションから旧AccessProbeを外した。必要な描画/保存/Animation契約は開発ガイドへ、由来の固定比較情報はlegal資料へ集約した。

製品、現行回帰、CI、ライセンスは維持。文字グループの内部実装/保存情報は以前の指示どおり残す。回帰に必要な過去ZIPと再現READMEはtests/fixturesに限定して維持する。生成物は.ciへ出力し、artifacts/bin/objもGit対象外。以前の大量の作業記録を同じ形で追加し直さない。

## 公開と運用

現時点の実機保存/再読込・Animation自動再接続・動画出力・正常終了はNOT_RUN。承認済み隔離のQueue/leaseとS01〜S09に従う。R15残枠を流用せず、R9-Bを独立回帰だけでREADYにしない。

[リリース説明](v0.1.0-release-notes.md)、[初月計画](../planning/v0.1.0-first-month.md)、[動画・告知案](../promotion/v0.1.0-video-and-social.md)を現物・承認後の状態に合わせて確認する。公開日D0から約1か月を目安とするが、v1.0.0は重大不具合解消・実機受入・ユーザー承認が必要。
