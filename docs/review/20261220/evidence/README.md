# 再実行と証跡の読み方

Windows / PowerShell 7、dotnet 11.0.100、Python 3.13.17（CI再現）または3.14.7（展開後比較）。SDKは Lite 4.58.0.0 の独立コピーを使う。診断は本体を起動しない。必要書体と各測定の条件は [描画](../04-unicode-and-rendering-review.md)、[性能](../06-memory-and-performance-review.md) を参照。

## 1　基準を固定する

レビューブランチのルートから独立した空のパスへ。validate.ps1 は現在のHEADを情報版と照合するため、レビュー文書のコミット上で直接実行すると別のバイナリになる。

```powershell
$review = (Resolve-Path docs/review/20261220).Path
$base = Join-Path $env:TEMP ("ymmtj-" + (New-Guid))
git worktree add --detach $base c1ba0e70a3af7fa54c4c001a13bc97cd4bbdbf20
Set-Location $base
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
if ((dotnet --version) -ne '11.0.100') { throw 'select pinned SDK' }
./scripts/prepare-sdk.ps1
./scripts/validate.ps1 -Version v0.3.0 -ResultsDirectory .ci/results
```

今回の参照先は既存の専用キャッシュ。ZIPのハッシュ一致を確認し、[検証用関数](../../../../scripts/verify-sdk-cache.ps1) で同ZIPと展開先を照合した上で YMM4_DIR を設定すれば、prepare-sdk の再取得は不要。2回目は CI と同じPython 3.13.17（zlib 1.3.1）を選び、`./scripts/validate.ps1 -Version v0.3.0 -ResultsDirectory .ci/results313` とする。初回からCI同等なら1回でもよい。SDK・Python・PATHの切替は検証プロセス内だけで行う。

## 2　公開物の照合と試験

```powershell
gh release download v0.3.0 -D .ci/download
gh release download v0.2.0 -D .ci/v020
gh release download v0.1.1 -D .ci/v011
gh release download v0.1.0 -D .ci/v010
git archive v0.2.0 --output=.ci/v020/source.zip
Expand-Archive .ci/v020/source.zip .ci/v020/base
& "$review/evidence/distribution.ps1"
& "$review/evidence/sdk-history.ps1"
& "$review/evidence/host-probes.ps1"
dotnet build YMMTextJustification.slnx -c Debug
dotnet build YMMTextJustification.slnx -c Release
& "$review/evidence/sensitivity.ps1"
& "$review/evidence/coverage.ps1"
```

CIのartifactは保持期限あり。取得できる間は次も実行する。期限後は[照合記録](release-check.json) と [実行記録](runs.json) にあるハッシュ、GitHubの公開SHA、展開後全ファイルの一致を比較する。

```powershell
gh run download 50493727262 -n release-validation -D .ci/ci-tag
python "$review/evidence/release.py"
```

- [distribution.log](distribution.log) は実配布DLLを独立した試験用binに入れて実行。旧版はその版のテストを使用。v0.3.0の10画像、v0.2.0との共通8画像のバイト一致を確認。表示の妥当性は別途対照画像・座標で評価した。
- [sdk-history.log](sdk-history.log) は旧版と新版を別プロセスで実行。Updaterオブジェクト取得時の[警告](sdk-warning.log) は診断コードのコンパイル時。更新確認APIは実行しない。
- [host-probes.log](host-probes.log) はSDKとWARPによる合成。ファイル名のhostは呼出し側を指す。YMM4実機ログではない。ホストの設定データは使用しない。001、002、003、005、010、020、021、022、030の再評価には同名のps1と3本のcs.txtを使う。
- [sensitivity.log](sensitivity.log) は古い製品と最新試験を組み合わせる負の対照。最初の失敗を捕捉して報告するので、プロセス終了コードに加えて失敗名と現行対照の完走を確認する。製品にも試験にもパッチを当てない。
- [coverage.json](coverage.json) は動的計測。XMLは絶対パスを含むため共有対象外。各プロセスの集計は重複する。診断目的のソース・ビルド一時物、SDK、既存パッケージはGitに含めない。

## 3　追加試験

```powershell
& "$review/algorithm/run.ps1"
& "$review/render/run.ps1" -Package .ci/download/YMMTextJustification.ymme
& "$review/render/run.ps1" -Tag v0.3.0
& "$review/render/run.ps1" -Tag v0.2.0
```

性能・反復・寿命は [06の再実行](../06-memory-and-performance-review.md#再実行)。公開済み証跡を上書きせず、新規の作業フォルダーで比較する。CI・ローカルの個別ログ、ソースリンク、実機でしか確認できない内容は [08](../08-test-quality-review.md)、[05](../05-ymm4-compatibility-review.md) を参照。
