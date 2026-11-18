# R17 GitHub移行・CI/CD検証

判定: PASS_WITH_NOTES。R16履歴の移行と独立CIは成功。正式リリースはNOT_READY、共通VM受入はWAITING_FOR_SHARED_VM。

## Git保全

開始HEADは9eefcbf8056fea6500ad96faa02c18066c296b89。専用worktree・作業ブランチ codex/ymm-text-justification-r17-github-cicd を使用。Privateの hazimeyou/YMMTextJustification にoriginを追加。既存main d247a63f4343f772328e61c6880c29ee88835430 とR16をmerge commit 383c8abで統合し、両方が祖先であることを確認。READMEを統合し、MITの既存両著作権表示を保持した。

移行前の全参照bundleはローカル outputs/r17-history-preservation/pre-migration.bundle に保管。SHA256: 63d3ea68ff749ab3ab21d160fd233d87edcc856382a0bcc19295c4b292e06163。bundle verify成功、別bare cloneでR16ブランチHEADを復元確認。既存worktreeは削除・流用せず、mainへの直接push・merge・force・reset・clean・stashは行っていない。

作業ブランチのみpush。Draft PR: https://github.com/hazimeyou/YMMTextJustification/pull/1 。

## 実測結果

ローカルで固定SDK ZIPの取得・SHA256確認から scripts/validate.ps1 全工程成功。GitHub上でもHEAD 4590accaa5279976626e4e6694797457f0ea4129 のPR CI実行44393472418が成功:
https://github.com/hazimeyou/YMMTextJustification/actions/runs/44393472418

- Release/ReleaseTest build: PASS、各警告0・エラー0。
- ShapeLifecycleTests: PASS。R11-EのOutput所有権、R12/R12-Aの設定・合成JSON、R15/R16の編集とプレビューを含む。
- StateTests: PASS。R5/R6/R7のAnimation・SharedDataStore回帰を含む。
- ReleaseSmokeTests、計算器39件、DirectWrite、Direct2D10ケース、RenderingTests: PASS。
- 再ビルドした配布Release DLLのReleaseInspection: PASS。hookなし、friend assemblyなし、既知hook IL参照0。
- ReleaseTest DLLの検査: PASS。テスト入口はテスト構成に維持。
- YMMe生成・allowlist・CRC・SHA256・Artifact保存: PASS。
- YAMLは構文確認し、実際のGitHubジョブが受理・実行した。
- 最終SDK選択はglobal.jsonでも10.0.404に固定。最終コミットのActions結果はPRのChecksで別途追跡する。

Artifact independent-validation をダウンロードし、YMMe CRCとmanifest SHA256をローカルで再確認した。この実行のYMMe SHA256は642fcf1feb23641ae68341690e828a0ec23e5d0c78ff49115ae2c748b28d3299。Git SHA・ランナー・ZIP時刻が異なる実行間のバイト一致を保証するものではない。

## 配布候補と変更範囲

Artifactは14日保存。package/YMM4-TextJustification.ymme、SHA256SUMS.txt、manifest.json、test-results.json、検証ログと独立描画画像を含む。YMMe内はYMM4TextJustification配下のShapePrototype.dll、README.md、LICENSE、THIRD_PARTY_NOTICES.mdの4ファイルのみ。SDK、PDB、テストEXEは入らない。

変更はCI/release workflow、固定SDK取得と検証スクリプト、既存パッケージ生成器の新規ビルド入力対応、global.json、ignore、文書。製品の描画・設定・保存形式は変更しない。新しいNuGet依存なし。

## Release・残存リスク

release.ymlは承認済みv*タグpush時に同じCIを再利用し、成功Artifactのhash照合後にdraftかつprereleaseを作る。contents:writeはDraft作成jobだけ。タグ既存確認・Release既存時停止により上書きを避ける。今回タグ作成・push・Draft Release実生成・正式公開はNOT_RUN。ユーザー承認前にタグを作成しない。

SDKは公式Lite v4.57.0.1の固定URLとSHA256を使用。SDKはArtifact/配布物に含めない。既存の第三者ライセンス・ホスト提供DLLの解決確認事項は引き継ぐ。取得元の削除・ネットワーク障害時は失敗し、latestへ切り替えない。

実YMM4起動・導入・保存再読込・動画出力はNOT_RUN。本番環境・ACL・Windowsアカウント・Private Recovery Backupは変更しない。YMMTestLabManager連携は未確定、独自VM操作・キューは追加しない。

次工程はPRレビュー・承認後のmain取り込み判断。その後、共通VMで実YMM4受入を行い、公開可否を判断する。CI成功だけで実機受入成功や正式公開可能とはしない。
