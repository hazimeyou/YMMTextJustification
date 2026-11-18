# R18 CI/CD検証

開始点: main 2866f55f01d9e77fe82c0174486b43e49d505b82。
作業branch: codex/ymm-text-justification-r18-cicd-hardening。
R17のcleanな作業checkoutを再利用し、R17ブランチの参照と他worktreeを保持した。

## mainの確認

PR #1は通常のmerge commitで統合済み。上記mainはR17 HEADを親に持つ。
push CI [44397018703](https://github.com/hazimeyou/YMMTextJustification/actions/runs/44397018703) はSUCCESS。
Artifact independent-validationを取得し、13工程PASS、YMMeのCRC、allowlist、各ファイルとmanifestのSHA256を検証した。
main YMMe SHA256: 9fc30e8d9b6a701ffc3d06da600232179081c160f8330f60e6f7db489cad688b。

## 修正と回帰

- SDK ZIPの固定バージョン・ハッシュを維持し、全展開ファイルのサイズ・SHA256と余分なファイルの不在を毎回確認する。
- 不一致ではSDK環境変数を公開せず停止。既存データを削除せず、新規出力先への再展開を案内する。
- 旧候補のLICENSEは履歴上のSHA256で検証。旧ZIP・DLLの固定ハッシュ、CRCとallowlistは維持。
- 正常旧ZIPの再生成はR14-CのSHA256 d1901d6ac97ed7025fe624683478347432cf3731c437485af6e1c9d7a44922ae に一致。
- 初回PR CI 44399750275ではPython 3.13とローカル3.14の旧ZIP全体ハッシュ差でテストが停止した。元R14-Cの全4エントリーを固定ハッシュ台帳として記録し、再生成はCRCと各内容の完全一致で確認する。入力ZIP・DLL・当時LICENSEの固定ハッシュは変更しない。圧縮ZIP全体のハッシュは各実行のmanifestで検証し、Python/圧縮実装を跨ぐバイト一致は保証しない。
- 6件のPython回帰: 正常旧候補、不正LICENSE/余分なエントリー、不正ZIP、現行候補/上書き拒否、新DLLと旧入力の併用、引数不足を検証。
- PowerShell回帰: 正常・再検証、同サイズ改変、欠落、余分なDLL、修復後検証、新規再展開、不正固定ハッシュ、環境変数非公開、危険なZIPパス、大小文字重複を検証。
- 実SDKの既存展開を2回照合し成功。CI新規ランナーでは取得・新規展開・照合を行う。

製品の描画、設定、保存形式、既存テストは変更しない。新規package依存なし。
ローカルでは固定SDK照合からvalidate.ps1の全14工程がPASS。Release/ReleaseTestは警告0・エラー0。計算器39件、DirectWrite、Direct2D10ケース、ShapeLifecycle、State、Smoke、Release/Test DLL検査、現行YMMe生成を含む。ログは専用 .ci/r18-local-01 に保存した。
Release/Test分離、権限、ActionのSHA固定、タグのDraft/Prerelease処理も維持する。
変更後の全回帰と最終HEADの実行結果はPR Checksおよび independent-validation/test-results.json で追跡する。各実行のpackage/manifest.jsonとSHA256SUMS.txtを成果物の照合に使用する。

## 自己レビューと境界

旧ZIPのハッシュ検証を緩めず、当時のLICENSEと現行表示を分離した。16KBの履歴fixtureはテスト専用で配布allowlistに含まれない。キャッシュの異常は検知して失敗し、元データを自動削除しない。合成テストの環境変数変更が本ビルドへ漏れないよう別PowerShellプロセスで実行する。

実YMM4・共通VM・本番設定・ACL・Private Recovery Backupは変更しない。
タグ作成、Release公開、mainへの直接push、PR mergeは実施しない。
WAITING_FOR_SHARED_VM、正式リリースNOT_READYを維持する。
SDK検証後の同時改変、実ホスト依存解決、実保存再読込、第三者条件の既知未確認事項は残る。
