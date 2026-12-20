# 08　自動試験と再現性

## 今回の実行

タグの追跡対象から [.slnx](../../../YMMTextJustification.slnx)、[検証スクリプト](../../../scripts/validate.ps1)、PythonとPowerShellの試験、[CI定義](../../../.github/workflows/release.yml) を列挙。ソリューションの [Debug / Release](evidence/build.log) はともに警告0・エラー0。ReleaseTest は製品と検査を個別実行。主要群の TOTAL を合計し、検査ステップや反復回数を足さない。

|検証|ローカル 3.14.7 / 3.13.17|正式タグCI|検証しているもの|
|---|---:|---:|---|
|[LayoutTests](evidence/layout.log)|47 / 47|47|リンクした製品ソース3本、計算と境界・補助データ|
|[StateTests](evidence/state.log)|18 / 18|18|アセンブリ、SDK JSON、旧設定、Animation。プロジェクト外|
|[TextEffectTests](evidence/text-effect.log)|519 / 519|456|製品プロセッサー、WARP、グリフ位置、画像、復帰、参照数|
|主要3群|584成功、各回失敗0、SKIP記録0|521成功、失敗0、6グループSKIP|同じ試験の再実行を累計しない|
|[梱包](evidence/packaging-tests.log)・[SDKキャッシュ](evidence/sdk-cache-tests.log)|11試験、8チェック成功|同数|旧ZIP、CRC、名前、版、キャッシュ異常|
|[DirectWrite](evidence/directwrite.log)・[RenderHarness](evidence/render.log)・[RenderingTests](evidence/rendering-tests.log)|3プロセス成功|成功|測定、10描画条件と入力拒否、500回の描画やEndDraw失敗検出|
|[Release](evidence/inspect-release.log)・[ReleaseTest](evidence/inspect-test.log)|両方成功|成功|アセンブリ、型、既知の試験用フック、ILを検査。完全な意味検証はしない|

[3実行の集計](evidence/runs.json)。validate の登録13ステップが各回成功。CIは Meiryo / Noto Sans JP / Noto Serif JP の記号群3×17と Noto Sans JP / DotGothic16 / RocknRoll One の画面例3×4をスキップ。6グループ、5書体、差63。CI単独で全書体の合格を主張できない。正式配布DLLを別ディレクトリで TextEffectTests→StateTests の順に再試験し537件成功。validate の逆順でも別プロセスで同じ結果。[実配布試験](evidence/distribution.log) 参照。各群内のシャッフルは未実施。

## 検出力と見落とし

- 期待値に定数位置・DirectWrite文字間隔の対照・元画像・グリフID・COM参照数を使う試験は有効。一方、RenderHarness は製品の増分を DirectWrite に渡すため、目標計算の誤りが共通に残り得る。今回は独立した十進演算、直接の画素・座標比較、旧版対照を追加した。結果は [03](03-algorithm-review.md)・[04](04-unicode-and-rendering-review.md)。
- LayoutTests/Program.cs のT08、09、11、12、13、15とR10の一部は試験用L関数や .NET の書記素列を確認する。T22は同じ入力を再計算した決定性の確認。絵文字をレンダーする経路の証明にはならない。テスト名「all settings」のループは一部の設定を変え、他を別ケースで補う。TestDevices が提供するのは実デバイスコンテキストで、ホストの管理、キーの接続、破棄順序は模していない。
- 位置試験144件はマーカー12×原文有無2×サイズ2×位置3。代表性がある一方、文字列の正規化、多段、複数コマンドの組合せには別の検証が必要。TextEffectTests の PASS 519行を大文字小文字を区別して比較すると485種類。同名でも入力が違う例があり、重複名を無駄な試験と断定しない。失敗時には最初の例外で止まるため入力名とパラメーター記録の費用対効果が高い（034）。
- [旧不具合を使う対照](evidence/sensitivity.log) では、同じ現行試験アセンブリを修正前 `6857f298bfc18873cb1f7968cd843ce47cceb454` の未改変製品に適用。179成功後に非単調入力の Anchor 検査が意図どおり失敗し、現行は519成功。これは過去の実装を使った検出力の検証。人為的変異によるミューテーションスコアは算出していない。該当コミットは前回受入候補と同一視しない。
- AnchorTests.cs 196–203は実際の折返しあり、220–228は FixedWidth でも例外ON。005の通常経路には入らない。NaN時の例外と旧出力維持は TextEffectTests/Program.cs 215–219 の期待そのもの。020で方針を変えるには先に互換性判断が要る。

## カバレッジ

インストール済み Microsoft.CodeCoverage.Console でRelease＋PDBを動的計測。3群は再度全件成功。[集計](evidence/coverage.json) の製品パスと行番号を一意化した実行可能行は **862/909（94.8%）**。複数クラスから同じ行を通る場合はどれかの到達を1とした。TextEffectTests 単独のツール集計では製品884/949行、758/931分岐（81.4%）。LayoutTests プロセスの302行にはテスト自体を含む。集計方式の違う数字を加算しない。ABI転送の低頻度命令、GSUBの失敗分岐、復旧時の二次例外、プラグイン入口が手薄。別途 [SDK履歴試験](evidence/sdk-history.log) で入口を生成。カバレッジには後から加算していない。行到達と期待値の妥当性は区別する。

## 再実行の要点

[再実行手順](evidence/README.md) に環境、取得、ビルド、合成診断を集約。成果物の自動試験ログは主要群と各補助試験の初回分。サンプル用メール文字列をプレースホルダーへ変換し行末の空白を整理。補助ハーネスは観測値の採取目的もあり、終了コード0だけで正常表示と判定しない。
