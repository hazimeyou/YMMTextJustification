# YMMTestLabManager向け受入依頼 — YMMTJ R19

**オフライン審査依頼。実機操作の承認ではありません。** 状態はWAITING_FOR_SHARED_VM、正式リリースNOT_READY。R15の残り1枠を使用しません。

## 1. 対象と来歴

|項目|固定値・条件|
|---|---|
|Project ID / 製品|YMMTJ / YMMTextJustification（通常のYMM4 Shapeプラグイン）|
|GitHub|https://github.com/hazimeyou/YMMTextJustification|
|ローカル準備checkout|C:\Users\hazimeyou\.codex\worktrees\ymm4-r17-cicd\ymm4-justification-r1|
|候補ソースbranch / 完全HEAD|main / e6d2e5f37114d110600ab87e1de69c5f65c35a19|
|準備branch|codex/ymm-text-justification-r19-shared-vm-acceptance。候補の製品ソースは変更しない。準備資料の最終HEADはPRと提出時のGit記録で照合する|
|候補CI|https://github.com/hazimeyou/YMMTextJustification/actions/runs/44402780150 （main push、SUCCESS、14工程PASS）|
|Artifact|independent-validation / ID 14473552243。取得ZIPのGitHub digest: 82746ac4f567af3d1bcc19f3dabacf01fe6949272978fcedc8fa9de8fd791b4f|
|候補YMMe|YMM4-TextJustification.ymme / SHA256 8e0436fb79210b2ee3c7f7aa728a129b15f3df0df6ad23a4ef3d22684f42a266|
|候補Release DLL|ShapePrototype.dll / 74,240 bytes / SHA256 642580caef102d1533b486cd654d2217779e0bd0837ca5e72e244d93b4d8794a|
|SDK|YMM4 Lite 4.57.0.1 ZIP SHA256 47837e0aa514533bdeb3d018ff28fbac8d2a57e8d6a5665ddfb72e9329ec0553。SDKは配布候補に同梱しない|
|ライセンス|MIT。既存の第三者表示を保持。第三者条件とホストDLL解決の既知確認事項は正式公開前に別途解消|

YMMeはYMM4TextJustification/配下にShapePrototype.dll、README.md、LICENSE、THIRD_PARTY_NOTICES.mdの4点のみ。インストールにはこのYMMeだけを用い、別添の生DLLは照合用で二重導入しない。R18以前の00a6bb...やDesktopのR14-C候補は今回の候補ではない。

参照ガイド: Downloads/YMMTestLabManager_R16_開発スレッド向けVM受入ガイド.md、SHA256 5564b11a9e5eaa35d6b93975170cb3fbe4f801617e3f9af66e5df0e898c678ed。BEGIN/ENDとInstruction IDを確認したTJ.txtのSHA256は73b15747cab332505036a155e2cd7b615e8b47944f30891d632e90998fa4b5ba。

## 2. 環境と適合性

対象候補VMはYMM4-TestLab（ガイドのVM ID 0e76351f-7e41-4299-925a-3714d3ee93ef、保護checkpoint 96c2d13a-d8b6-4218-a530-cd4bcbddff32）。これらは資料上の固定値であり、現VM状態を今回観測したものではない。管理側で実行直前に照合する。

Windows x64、YMM4 Lite 4.57.0.1、.NET 10 Windows Desktop Runtime/WPF、DirectWrite/Direct2D/Direct3D11、WARPが必要。ビルドSDKは10.0.404。標準ユーザーYMMPluginTest・Medium Integrity、NIC切断、PowerShell Directと承認済みGUI Agent、Basic Session・リダイレクト無効を要求する。資格情報は取得・保存・転送しない。

ホスト提供依存: YukkuriMovieMaker.Plugin.dll、YukkuriMovieMaker.Controls.dll、Vortice.Direct2D1.dll、Vortice.Direct3D11.dll、Vortice.DXGI.dll、Vortice.DirectX.dll、Vortice.Mathematics.dll、SharpGen.Runtime.dll、SharpGen.Runtime.COM.dll。全参照Private=false。検証済みLite ZIPを参照した独立Windows/WARPテストは成功したが、GUESTの依存解決・WARP・GPU/ドライバー・フォント・DPI・オフライン起動は未確認。ネットワークを必要とする機能は追加していない。

既存VMと要件は整合する見込み（PARTIAL）。他pluginとの共存は未受入。既存pluginを置換せずRun専用配置・安全な除去方法を管理側で確定する。別VMの必要性は現時点で未確定。同一VMで隔離/ランタイム/描画を満たせない場合だけ、管理側へ別環境を提案し、こちらでは作成・変更しない。

## 3. シナリオと承認要求

[scenarios.md](scenarios.md)と[plan.json](plan.json)にS01〜S17の目的、前提、対象、操作、期待結果、失敗条件、証拠、依存、期限、Recoveryを記載した。plan.jsonはYMMTJの計画資料で、TestLab schema2や実行Jobではない。UI selector、shell、コマンドを渡さず、実行するコードも含まない。

希望は**全17 Run、各Run最大120秒、1シナリオ/Run、自動retryなし**。操作は112秒まで、残り最低8秒を正常終了・証拠処理へ予約する。時間不足なら延長せず停止し、別枠を再提案する。最小受入セットはS01/S02/S03/S04/S11/S12/S13の7 Run。初回承認要求はS01の1 Runのみ。残り16 Runも包括承認済みとは扱わず、各対象と範囲を管理側で承認する。

YMM4とpluginの配置・初回合成project作成・再読込用コピーの準備も別途明示承認を要する。既存YMMProjectManager導入物を無断変更せず、本番plugin/project/設定を使わない。YMMTJの図形一覧名は「均等配置 (試作)」、エディター名は「文字グループの配置」。対象processの作成identityと所有windowを確認し、一意な対象がない場合は操作しない。

実YMM4用のUIA selectorと子HWND構成は未確認。製品Uid（TargetWidth/OffsetX/OffsetY/Angle/ScaleX/ScaleY/Color、Rotate/Scale等）はWPF側の名前であり、ホストUIAのAutomationId保証ではない。未検出・複数候補・階層差では停止し、診断採取後に管理側でselectorをレビューする。画面座標の推測fallbackや別windowのクリックはしない。

## 4. 合成入力・保存・出力

tests/fixtures/r19/の短文、段落、英日混在、ZWJ絵文字、結合文字、1文字、空文字、長文、文章変更入力とsettings-intent.jsonを使う。manifest.jsonに各ファイルSHA256、用途、削除可否、再生成元を記録した。コミット済みの正確なUTF-8バイトが再生成元。グループ例は[今日は][とても][いい天気です]、第二groupをX20/Y-10/回転30/横1.5/縦0.75とする。色は全体Cyan→個別Red→全体Lime。

settings-intent.jsonは人間向け入力レシピでYMM4プロジェクトではない。実.ymmpは捏造せず、管理側が承認後に新規合成scene（30fps、120frames）を作成・保存・ロード確認し、SHA256を固定するまで関連ケースはBLOCKED。保存用と読込用のコピーを分け、未使用の出力名だけを使う。

AnimationはWidth、0/60/119のキー、制御値400/500/600、直線移動を提案する。ホスト上で生成し、実際の値/モード/キー対応を記録してから固定する。比較フレームは0/30/60/90/119、再読込前後の値誤差1e-6以下。同じfirst valueだけで合格にしない。出力codec・出力先・再生/デコード手段は管理側で承認・確認し、不明なら動画ケースを開始しない。

## 5. 必須証拠と判定

必要な論理role: Run/Job/Execution ID、start-marker、operation-journal、owned-window-png、worker-result、receipt、host-transport、対象設定・保存project・Animation frame値・動画とdecode確認、各ファイルSHA256、候補と実ロードDLLのSHA256、YMM4/Worker終了コード、lease/Recovery、VM隔離、Queue前後比較。対象PNGと診断PNGを区別する。YMM4/Worker/pluginログの存在と実パスは管理側が確認し、未生成なら「取得不可」と記録する。pluginが専用ログを出すと仮定しない。

開始/終了/受領書は同一Run/Job/Executionへ紐付ける。PNGの見た目だけで保存/再読込/動画出力をPASSにしない。HOST回収後に別途記録したmanifestハッシュと各ファイルのSHA256を照合する。添付verify_preparation.pyは計画/移送ファイルの整合性補助で、TestLab正式受領書の判定器ではない。

各ケースは機能条件に加え、YMM4/Worker終了コード0、所有processの終了確認、lease解放、Recovery不要または別途解決確認、HOST証拠照合、VM隔離と本番Queue不変が揃って初めて実機PASS。欠落/矛盾/診断PNGだけ/不明な終了はPARTIALまたはBLOCKEDであり成功に変換しない。結果記入にはresults-template.jsonを使う（計画用。TestLabの結果スキーマではない）。

## 6. 安全停止とRecovery

実行前に候補hash不一致、古いsource/承認、未解決Recovery、稼働中lease、並行試験、VM/checkpoint/NIC/ユーザー/Integrity不一致、未知の書込先、誤ったUI対象を認めたら開始しない。実行中の時間切れ・対象消失・保存/出力失敗・Worker/GUI Agent切断・終了不明も停止対象。

管理側でRun/Job/Execution、YMM4/Worker/Agentの所有process状態、lease、Recovery、証拠完全性、VM隔離、Queue差分を確認する。名前やPIDだけで一括killせず、対象外processは停止しない。過去Recovery/証拠は上書きせず、同じRun IDを再投入しない。再試験は原因分析→合成修正→レビュー→残承認枠確認→新規Run IDの順で個別承認を得る。今回、実lease取得・Queue登録・Recovery操作は行っていない。

## 7. 管理側で解消・承認をお願いする事項

1. R16の正式な受入契約/配備を確定する。参照した管理checkoutはeff4f527ac61b7a4e438c2abf32059a3a5525d75上に未コミットのR16実装がある。今回変更していない。
2. 草案R16AcceptanceDefinition.csのYMMTJ profileは旧source 4be241a/旧候補00a6bb...を固定している。今回のe6d2e5f/8e0436.../642580...への更新を独立審査する。旧schema2へ値だけ差し替えて受付可能とは扱わない。草案file SHA256は2494b9ffb364efeaebbe0b520a2cc16ec6ea8324fd8ade532ccc97f70ba8322f（読取時点）。
3. ガイドのR15固定6工程PASSは報告と保存文書による確認であり、YMMTJのGUI実証ではない。R15一次証拠・現VM状態の最終照合は管理側で実施する。
4. Run専用plugin配置、GUESTランタイム/フォント/WARP、既存plugin競合と除去/rollback、UIA探索、合成.ymmp作成、動画codec/出力先、ログ実パスを確定する。
5. VM・候補・操作・回数・120秒期限・権限・証拠・停止条件を束縛した個別承認を得る。初回はS01のみ、R15残枠は使わない。

本依頼書の提出は、VM接続/起動停止、NIC/Checkpoint/ACL変更、任意コマンド、資格情報保存、ネットワーク送信、既存plugin上書き、無制限GUI、未承認retry、本番配備・正式公開の許可を含まない。
