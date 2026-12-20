# 09　正式配布、開発差分、GitHub

## 基準と履歴

2026-12-20 JST、[GitHub](https://github.com/hazimeyou/YMMTextJustification) の latest API、[公開ページ](https://github.com/hazimeyou/YMMTextJustification/releases/tag/v0.3.0)、git ls-remote、ローカルタグ、DLLの情報版を照合。公開日時 2026-12-19 13:50:42 UTC（22:50:42 JST）、release ID 489117306、Draft=false、Prerelease=false。調査開始時の [Releases取得記録](evidence/releases.json) はレビュー用ダウンロードの前。カウンターは人数や稼働数を示さない。

|対象|コミット|評価|
|---|---|---|
|v0.3.0|`c1ba0e70a3af7fa54c4c001a13bc97cd4bbdbf20`|正式版、YMMe 11・SHA256SUMS 3ダウンロード|
|main・codex/v0.3.0-draft|同一SHA|リモートの最新先端を共有。正式版との追加差分0。専用のdevelopは一覧にない。別の開発ビルドを試験したとは数えない|
|codex/v0.3.0-advanced-justification|`3bdaca4aa188a597bd79fe3524cc05810946b10e`|正式版より1コミット前、先行0。同一ツリーでファイル差分なし|
|v0.2.0|`a23b2bb9f4188f49a0770d54037f50593425cf1f`|31ダウンロード。v0.3.0までに製品8ファイルに差分。例外・行別配置・記号照合と保護判定が主|
|v0.1.1|`792780064434600e680c745e95da008c03cfa19e`|4ダウンロード。.NET 11への移行、フォント・更新関連|
|v0.1.0|`1cc39da94de2ed613d1b364ec1dde54cf7ea667b`|48ダウンロード。.NET 10。4正式版とも DLL の情報版とタグが一致|

## パッケージ検証

実際の `YMMTextJustification.ymme` は49,396バイト、SHA-256 `7f47cfc02b26dcd26e385c67ffc050088e4208afb77b8661e2b99bd88d0d59de`。GitHubのdigest、隣接のSHA256SUMS.txt、[Actions 50493727262](https://github.com/hazimeyou/YMMTextJustification/actions/runs/50493727262) のrelease-validation、環境を揃えた再生成と同一。リリース本文はタグのノートと空行を除き一致。GitHub上に別の公開候補を作っていない。

[ZIPと各ファイルの照合](evidence/release-check.json) で CRC、重複を許さないパス一覧、展開サイズ、SHA-256を比較。単一フォルダー YMMTextJustification/ 内のみ。

|名前|展開byte|照合|
|---|---:|---|
|YMMTextJustification.dll|96,256|`ffa0144cf978a1350b9193d7f27bd90111e0b39f15a102eef8e8ade20920d696`|
|README.md|2,075|v0.3.0-package-readme.md 由来、導入・更新・復元と制約|
|LICENSE|1,093|MIT、ソースからの梱包と一致|
|THIRD_PARTY_NOTICES.md|10,069|Vortice、SharpGen、フォント等の扱い、折返しの許可についての記述と試作由来の注意書き。031参照|

PDB、テスト、アプリ本体、プロジェクト、SDK、参照先DLL、フォント、サンプル資産は未同梱。ファイル名とASCII／UTF-16内のWindows絶対パス、プロファイル名の既知パターン、主要なトークン形式・秘密鍵ヘッダの調査で該当なし。全秘密情報の不存在や著作権の原資料を保証する検査ではない。

[配布アセンブリ検査](evidence/distribution.log) でAssemblyVersion 1.0.0.0、FileVersion 0.3.0.0、InformationalVersion 0.3.0＋上記完全SHA、551メソッド本体・11,081 IL命令、既知フック・friendなし。[依存とJIT最適化フラグ](evidence/host-probes.log) では YukkuriMovieMaker.Plugin 1.0.0.0、Vortice.Direct2D1 と DirectX 2.1.8.0、Mathematics 1.4.0.0、SharpGen.Runtime 2.0.0.0、.NETライブラリを参照。JIT最適化無効フラグはfalse。Releaseビルドとのバイト一致を併せて判断。インストール、更新前退避、取り外し、復元はREADMEに案内あり。設定復元の方向は [05](05-ymm4-compatibility-review.md)。

## 再現実験

- Windows、固定SDK 11.0.100、同一タグ、同一YMM4参照。初回 Python 3.14.7 と zlib-ng 1.3.1 で YMMe は `98dfaacad1c6100f0742e8c6439b39a3ece1159c194695d865465db9d0ee4f29`。全4ファイルの展開後のバイトは一致、ZIP時刻は固定、各圧縮長が違った。例として DLL は43,328対44,393バイト。
- CIログの Python 3.13.17、zlib 1.3.1 を再現。NuGet.orgの python 3.13.17 パッケージを検証して専用領域に展開。システムへの追加インストールなし。validateを最初から再実行し、YMMe、manifest、SHA256SUMS、RELEASE-NOTES がCIとすべてバイト一致。[ステップの結果とハッシュ](evidence/runs.json)。圧縮環境の差として説明できる。改ざんを示す材料なし。
- CI内部のmanifestに `unverified-internal-test` とあるのは梱包ツールの固定値（tools/release/package.py:90）。公開判定には GitHub Releases の実状態を使用。内部manifest自体はYMMeに含まれない。

## 利用者報告と自動化

[Issues](https://github.com/hazimeyou/YMMTextJustification/issues?q=is%3Aissue) と [PR](https://github.com/hazimeyou/YMMTextJustification/pulls?q=is%3Apr) を全状態で調査。検索連携ではPRも0件だったためRESTで再確認。issues APIの7件はすべてPR。独立Issue 0件、[PR 7件](evidence/pulls.json) は全件closed、うち6件マージ。Issue会話・PR行コメントAPIでコメントなし。Discussions無効。#4～#7で標準テキスト方式、入れ子・合字・フォント、図形削除、v0.1.1を追跡。外部SNS、非公開の個別報告はUNKNOWN。報告件数だけで発生率を判断しない。

[Actions](https://github.com/hazimeyou/YMMTextJustification/actions) は調査時26件、成功22・失敗4。別SHAの旧v0.3.0実行はvalidate段階で失敗しdraftがスキップされた。今回の配布と同じSHAの実行は成功。現行の release.yml は v* タグPush時のみ。レビュー用ブランチのPushはタグ検証の実行証跡にならない。CIの書体差は [08](08-test-quality-review.md)。
