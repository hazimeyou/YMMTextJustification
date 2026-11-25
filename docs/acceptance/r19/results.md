# R19 準備結果・レビュー

2026-11-25 JST。Instruction ID YMMTJ-R19-SHARED-VM-ACCEPTANCE-PREPARATION-20261125、BEGIN/END一致を確認して実行。総合判定PASS_WITH_NOTES（VM不要の準備）。実機受入WAITING_FOR_SHARED_VM、正式公開NOT_READY。

## 対象・保全

originはhazimeyou/YMMTextJustification。最新origin/mainはe6d2e5f37114d110600ab87e1de69c5f65c35a19で、既知R18 merge 7741677を含む。cleanな既存checkoutから指定R19ブランチを作り、mainと既存worktreeを保全した。準備ID r19-20261125-02はVM Run IDではない。

正式ガイドはDownloadsのYMMTestLabManager_R16_開発スレッド向けVM受入ガイド.mdで確認した（SHA256はrequest.md）。Desktopの管理checkoutは722dba13d2437550d8810e1e8a86b819f51ae402、R16作業checkoutはeff4f527ac61b7a4e438c2abf32059a3a5525d75で、両方に別作業の未コミット変更が存在した。読み取りだけで参照し、ツール起動・書換え・VMへの接続は行っていない。管理スレッド同一性は保証しない。

## 試験対象・成果物

main CI 44402780150（push、SUCCESS）のArtifact 14473552243を取得し、YMMe CRC・4ファイルallowlist・全SHA256を再照合した。ソースは上記mainで固定し、旧R18の候補を最新扱いしない。Release DLLのhook/friend不在を当該CIログでも確認した。

受け渡しディレクトリ:
artifacts/acceptance/r19/r19-20261125-02/handoff/

そのmanifest.jsonのSHA256:
bfa0624f64ee8591c8a7dfd72adf7f105059d24804102d2c66b9be0f78ed378b

15ファイル（plugin.ymme、照合用ShapePrototype.dll、request/scenarios/plan/results-template、test-dataの9ファイル）を収録。原本とSHA256を照合した。生DLLは照合用で、YMMeと二重導入しない。成果物・rawログはGit対象外。バイナリがない別checkoutでは、固定CI Artifactを取得して同じ相対構成へコピーし、plan.jsonの候補SHA256と入力manifestを照合する。資料の修正後は新しい専用出力とmanifestを作り、過去のmanifestを更新しない。

検証コマンド（YMMTJリポジトリroot、VM操作なし）:

```powershell
python tools/acceptance/r19/verify_preparation.py --packet artifacts/acceptance/r19/r19-20261125-02/handoff --manifest-sha256 bfa0624f64ee8591c8a7dfd72adf7f105059d24804102d2c66b9be0f78ed378b
```

manifestのhashは外側の本記録/レビュー済みPRと突き合わせる。隣接するSHAファイルだけを独立した信頼源にしない。これは転送整合性の検証であり、VM受領書や権限の真正性を保証するものではない。

## 今回実行した検証

|検証|結果・証拠|
|---|---|
|固定SDKの全ファイル照合|PASS。prepare-sdk.ps1、4.57.0.1/10.0.404維持|
|Release / ReleaseTest|PASS、各警告0・エラー0|
|既存計算器/計測/描画|PASS、39件・DirectWrite・Direct2D10ケース・RenderingTests|
|ShapeLifecycle/State/Smoke|PASS。Animation、共有状態、JSON、Output所有権と例外、WPFエディター操作を含む|
|Release/Test DLL検査|PASS、製品hook/friend不在|
|現行内部YMMe生成|PASS、CRC・SHA・allowlist。候補ソースとの関連はmain Artifactを採用し、ローカル再生成物を無条件に置換しない|
|R19準備Python 5テスト|PASS。無承認計画、期限/証拠/依存不正、余分なcommand field、改変/欠落/manifest改変、危険なpath/大小文字重複を拒否|
|R19合成入力の実モデル検証|PASS。全txtの保存往復、結合文字/ZWJ、文章変更後の設定保持。実.ymmp互換性の証明ではない|
|準備フォルダー整合性|PASS。外部pinからmanifest/全ファイルを照合|
|実YMM4 UIA要素未検出/階層差|NOT_RUN。既存の独立WPF操作成功と区別し、実selector未確定で停止する手順を定義|
|実GUIのtimeout/二重起動|NOT_RUN。予算の構文拒否は合成PASS。実Controller/Agentの制御を模擬実証したとは扱わない|
|実lease/Recovery/Queue/証拠受領書|NOT_RUN。合成ファイル改変拒否はPASSだが正式受領書検証とは別|
|実VM、保存再読込、動画出力|NOT_RUN。新規合成.ymmp、codec、出力先は管理側の個別承認待ち|

ローカル全15工程は .ci/r19-local-final-20261125/test-results.json と各logに記録。既存CIから再実行できるようvalidate.ps1へ準備テストを追加した。変更後HEADのCI結果はPR Checksで照合する。

## 別工程のレビュー

準備実装とは別工程で、固定main/候補/ガイドの再読取り、plan/入力/packetの整合性検証と下記チェックを実施した。同一Codexによるレビューであり、別の人・スレッド・第三者による独立承認を取得したとは主張しない。管理側の独立審査は引き続き必要。

|観点|確認結果|
|---|---|
|ソース・候補一意性|main Artifactの完全SHA/hashで固定。草案の旧source/候補との差異を明記|
|誤操作防止|process作成identity・所有window・単一対象を要求。未知selector/階層差で操作停止|
|時間制限|120秒全体deadline、112秒操作打切り、8秒以上終了枠。17 Runを一つに結合しない|
|権限・境界|authorized=false、承認0、TestLab Job非互換の計画JSON。Queue/VM連携コードを作らない|
|証拠|対象PNGと診断PNG、保存project/設定/動画decode/終了codeを分離し、HOST回収hashを要求|
|Recovery|同じID再投入と自動retryを禁止。既存履歴を保全し管理側で状態確定|
|保存・Animation|実host-created fixtureを要求。全キー/設定と複数時刻比較を含み、first valueだけでPASSにしない|
|互換性|製品コード/保存形式変更なし。StateTests追加と準備テストのみ|

準備物にCritical/Highの未解決欠陥は確認しなかった。ガイドを承認書と誤認しないこと、旧profileと新候補の差異、実.ymmp/selector/実行承認の不在は、実機開始を防ぐ管理側BLOCKED条件として残した。

## 次工程

request.mdを共通VM管理側へ渡し、候補profile更新・適合性・合成project生成・個別承認のオフライン審査を依頼する。初回はS01の1 Runのみ、フル17 Runと最小7 Runは提案値。承認前にVM/Queue/lease/既存pluginへ触れない。

初回準備フォルダー01は改行正規化前の記録として保持し、提出対象はLFバイト固定後の02のみ。試験データのmanifestも正規化後のバイトへ照合し直した。
