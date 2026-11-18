# GitHub CI/CD

移行先は https://github.com/hazimeyou/YMMTextJustification 、Private、default branch は main。R16とGitHub初期コミットを作業ブランチのmerge commitで保持した。初期mainは d247a63f4343f772328e61c6880c29ee88835430、R16は 9eefcbf8056fea6500ad96faa02c18066c296b89。GitHub LICENSEの「はじめよう」と指定された「hazimeyou」を両方保持した。移行前の全参照をローカルbundleで保全しverify成功。既存worktreeを保持する。

## 実行

PowerShellで ./scripts/prepare-sdk.ps1 の後に ./scripts/validate.ps1 を実行する。再試行は -ResultsDirectory .ci/results-2 など新しい出力先を指定する。

SDKは公式v4.57.0.1のLite ZIPを固定取得し、SHA256 47837e0aa514533bdeb3d018ff28fbac8d2a57e8d6a5665ddfb72e9329ec0553 を検証後に展開する。.ci/sdk に保存し、アプリは起動しない。hash不一致は停止しlatestへフォールバックしない。SDKをYMMe/Artifactに同梱しない。SDK・第三者ライセンスの既知未確認事項は引き継ぐ。

ci.ymlはPR、main push、手動実行、workflow_callに対応。windows-latest、.NET 10.0.404、Python 3.13、SHA固定の公式Actionsを使う。contents:read。Release/Testビルド、ShapeLifecycle、StateTests、Smoke、39計算器、DirectWrite/Direct2D、ReleaseInspection、YMMeとSHA256を検証する。失敗はジョブ失敗。結果は .ci/results のみ14日保存。SDKや全workspaceはアップロードしない。ログは合成データと診断、secretや全環境変数は出さない。

release.ymlはv*タグを受け、同じ検証で作ったArtifactを取得、hash照合してDraft/Prereleaseを作る。このジョブだけcontents:write。既存Releaseを上書きしない。タグは明示承認後に作成・pushする。今回タグ作成なし。通常の手動実行はworkflowがdefault branchに入った後に利用でき、初回はPRで確認する。

候補のバージョンはtag/Git SHA/hashで追跡。AssemblyVersionは既存のまま。正式公開は別承認。SDK依存不足・WPF環境・test失敗時は各logとtest-results.jsonで原因を確認する。Actions成功と実YMM4受入は別で、VM状態は WAITING_FOR_SHARED_VM。

YMMProjectManagerのrelease.ymlを参考にしたが、latest依存を固定版へ変更し、このrepoのテストと製品出力に適合した。公式plugin案内 https://manjubox.net/ymm4/faq/plugin/how_to_make/ を参照。SDKや第三者の再配布条件は追加確認事項のまま。

## R18: キャッシュと旧候補の検証

SDK準備は毎回、固定SHA256を確認したZIPの全ファイルを展開先とSHA256・サイズで照合する。必須DLLだけでなく、余分なファイル、欠損、Windowsで同名になるZIPエントリー、危険なパス、展開先のreparse pointを拒否する。成功後だけYMM4_DIRを設定する。失敗時に既存キャッシュは削除・自動修復しない。新しい -OutputDir を指定すれば検証済みZIPを新規取得・展開できる。これは検証時点の整合性であり、同一ユーザーによる検証後の同時改変を防ぐアクセス制御ではない。

旧R14-A ZIPの再生成は tools/release/r14c-package.py --source-zip tests/fixtures/r14a-source.zip --output-dir NEW_DIRECTORY を使う。固定ZIP・DLLハッシュに加え、当時のLICENSEハッシュを検証し、その表示を保持する。現行LICENSEとのバイト一致は要求しない。現行DLLを指定する --release-dll と --readme の経路は現行LICENSE・第三者表示を使う。旧ZIPと新DLLを併せて指定した場合も現行候補として扱う。LICENSE本体は変更しない。

tests/test-sdk-cache.ps1 と python tests/test_packaging.py が合成SDKの異常系と、真正な旧ZIP・現行候補・再実行を検証する。validate.ps1からも実行する。旧ZIP fixtureは16,708 bytesで、出典と固定ハッシュは tests/fixtures/README.md を参照。古いDLLを実行・導入・現行YMMeへ自動同梱しない。
