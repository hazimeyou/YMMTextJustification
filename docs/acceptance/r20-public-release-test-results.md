# R20 v0.1.0 公開準備 — テスト結果

Run ID: run-20261129-054509。Instruction ID: YMMTJ-R20-PUBLIC-RELEASE-PREPARATION-20261129。

## 実行条件

Windows build 26300、.NET SDK 10.0.404。固定YMM4 Lite 4.57.0.1 ZIPのSHA-256をprepare-sdk.ps1で検証。合成入力・専用WARP/Direct2D/DirectWriteテストのみ。実YMM4・VM・本番設定は操作していない。

SDK ZIP SHA-256: 47837e0aa514533bdeb3d018ff28fbac8d2a57e8d6a5665ddfb72e9329ec0553。

## 実施結果

|対象|方法・結果|判定|
|---|---|---|
|PR #4の2つのHigh|別Codexエージェントの再現ハーネス: 修正前2 PASS/4 FAIL、修正後6 PASS/0 FAIL|PASS（R20修正）|
|標準テキストエフェクト|従来50を56項目へ拡張。空矩形crop・複数枝・透明bounds・直接描画混在・Copy消去等で元画像のpointer/pixels維持|PASS 56/56|
|均等配置計算器|Prototype、Unicode/段落/各幅/異常数値|PASS 39/39|
|DirectWrite|計測probe|PASS|
|Direct2D|RenderHarness既存10ケース、advance/ink/clip観測|PASS|
|描画継続・透明clear|RenderingTests 500回、透明alpha/色、EndDraw失敗|PASS（単一測定でリークなしとは断定しない）|
|ShapeSource lifecycle|ReleaseTest、例外/所有権/復旧/エディター/Undo/preview、PASS行83|PASS|
|State/Animation/JSON|StateTests、旧設定・手動再接続・SDK合成JSON・グループ、PASS行41|PASS（実project保存ではない）|
|製品DLL smoke|ReleaseSmokeTests、正常描画・設定・Output|PASS|
|Release / ReleaseTest build|両構成別出力、候補Rebuild|PASS|
|ReleaseInspection|製品hook/friendなし、ILの既知hook参照0。Test側hook/friendあり。製品Version0.1.0/File0.1.0.0/Assembly1.0.0.0|PASS|
|SDKキャッシュ|正しいhash/安全パス/重複等8ケース|PASS|
|packager|過去fixture再現/現行MIT/追加物拒否/不正version/SHA/元ZIP再ラベル拒否/上書き拒否、10 tests|PASS|
|版不一致ガード|validate -Version 0.1.1を0.1.0 notesで実行、結果folder作成前に拒否|PASS|
|DLLソースSHA照合|ReleaseInspectionでInfoVersionの完全SHAを期待ソースと照合。別SHA指定で拒否を実測|PASS|
|YAML|両workflowの構文解析。外部Action完全SHA固定/最小権限/needs確認|PASS（タグイベントの実行ではない）|
|配布YMMe|4file allowlist、全entry読出し/CRC/hash/相対パス/SDK・PDB・EXE不在/既知profile path走査|PASS（開発時候補）|
|15工程回帰|scripts/validate.ps1が15件すべてexit 0|PASS（commit前実行）|
|実ホストの保存/再読込/Animation/動画出力/正常終了|未承認のため操作なし|NOT_RUN|
|タグからDraft生成/公開|タグもReleaseも作成していない|NOT_RUN|

commit前の検査は先行検証であり、そのmanifestのsourceHeadを最終のcleanなソース対応として採用しない。最終コミット後に同じ15工程を新しいfinal-validationディレクトリで実行し、sourceHeadとInformationalVersion内の完全SHAの一致を検査し、YMMe hashを固定する。最終HEADのGitHub Actions結果とURLはPR checks、および専用run証跡のfinal-state.json/CI結果に記録する。成功していないCIを成功扱いしない。

## CI/CDの契約

PR、main push、手動実行でWindows独立回帰。SDK ZIPと.NET SDKを固定。通常jobはcontents:read。タグworkflowはvalidation成功後だけDraft jobにcontents:writeを付与する。環境変数経由でtagを扱い、version/notes/manifest名/sourceHead==tag commit/hashを照合する。既存Releaseが見つかれば拒否し、--verify-tag --draftを維持する。ハイフン版のみ--prereleaseを付与し、v0.1.0も自動公開しない。タグやReleaseは今回実行していないため、その実イベント動作はNOT_RUN。

## 証跡と再現

Git対象外: .ci/r20-public-release/run-20261129-054509/。precommit-validation/各log、test-results.json、wrong-version-rejection.log、最終のfinal-validation/とpackage/manifest.json、SHA256SUMS.txtを分ける。前の成果を上書きしない。

第三者独立承認はない。別Codexエージェントのレビュー、Controllerの実装/回帰、実ホスト受入は別の証拠として扱う。旧0.2.0-preview.2のユーザー報告をv0.1.0の実機成功へ読み替えない。
