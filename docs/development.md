# 開発・テスト・描画と保存の契約

## 構成

|場所|役割|
|---|---|
|ShapePrototype|製品DLL。図形・標準テキストエフェクト・共通の句読点方針・非表示のグループ編集|
|Prototype|均等配置計算器と39件の回帰。計算器ソースを製品からリンク|
|DirectWriteProbe / RenderHarness / RenderingTests|文字幅、独立描画10ケース、透明clear、EndDraw失敗、連続描画|
|StateTests|設定・SharedDataStore・Animation・SDK合成JSON・グループデータ|
|ShapeLifecycleTests|実ShapeSource、例外注入、Output所有権、editor/Undo/preview。ReleaseTest専用|
|ReleaseSmokeTests / TextEffectTests|製品Releaseの描画・設定・エフェクト56項目|
|tools/ReleaseInspection|製品とテストの分離、版・DLL内ソースSHA、ILの既知hook参照を検査|
|tools/release/package.py|現行YMMe生成と過去fixtureの再現試験|

## ビルド・全回帰

Windowsと.NET SDK 10.0.404を使用する。global.jsonでSDKを固定する。

```powershell
./scripts/prepare-sdk.ps1
./scripts/validate.ps1 -ResultsDirectory .ci/results-new
```

毎回新しい結果ディレクトリを使う。YMM4アプリは起動しない。SDKはYMM4 Lite 4.57.0.1の公式ZIPを固定し、SHA-256 47837e0aa514533bdeb3d018ff28fbac8d2a57e8d6a5665ddfb72e9329ec0553と全展開ファイルのhash/sizeを検証する。余分なファイル、危険path、Windows同名entry、reparse pointを拒否し、既存キャッシュを勝手に削除・修復しない。失敗時は新しいOutputDirを使う。

全15工程はSDK/packagingテスト、Release/ReleaseTest build、lifecycle、state、smoke、text-effect、layout、DirectWrite、render、rendering-tests、候補rebuild、製品/テスト検査、YMMe生成。ログと画像はGit対象外の.ciへ保存する。単一メモリ測定だけでリークなしと断定しない。

ReleaseTestだけSHAPE_TEST_HOOKSとfriend assemblyを含める。通常のReleaseへ有効化しない。solutionのDebug/Release一括buildではShapeLifecycleTestsを除外し、専用ReleaseTestで実行する。古いZIPと当時のREADME/NOTICE/LICENSEはtests/fixturesに必要最小限を置き、回帰にだけ使う。古いDLLは起動・導入しない。

## 描画・所有権

計算器は文字列と計測済みclusterを受け取る。graphemeとglyph clusterを区別し、advanceとink bounds、行幅、bitmap寸法を同一視しない。原文に空白を挿入せず、DirectWriteで計測した描画位置を調整する。空行・段落末尾、間隔上限、狭い指定幅での非圧縮はREADMEを参照する。

ShapeSourceはDeviceContextを借用しDisposeしない。自分で開始したBeginDrawとEndDrawを対応させ、EndDraw/CloseのHRESULTとTarget復元の失敗を保持する。一時layout/format/brush/factory等は個別に解放を試み、元例外と追加例外を失わず、1つの解放失敗で独立した残りの解放を止めない。

新command listは描画・EndDraw・Close・Target復元・一時リソース解放を通過後に公開する。output=pendingが公開の確定点。公開前の失敗は旧Outputを保持し、公開後の旧wrapper解放失敗は新Outputを維持したまま伝播する。Source.DisposeはOutputを切り離してから解放し、切り離したCOM wrapperを無条件に再Disposeしない。Dispose前/後のhook例外を、実COM Dispose途中失敗の再現と混同しない。ホストがOutputを保持する期間は未確認。

標準テキストエフェクトは公開COMのcommand listを2回Streamし、1回目でglyph/cluster/advanceを収集、2回目で間隔を調整する。元のTextItem探索や非公開memory改変は行わない。借用input/brush/DeviceContextはDisposeせず、callback内の文字情報だけをコピーする。固定SDKのGlyphRun marshallingが追加したfont-face参照はcallback終了時に解放するが、再描画用GlyphRunの借用faceを二重解放しない。SDK更新時はこの契約を再調査する。

固定SDKでnative null画像矩形と明示的な空矩形が同じcallback表現になるため、内容を持つ複数枝・直接描画と入れ子の混在・SourceOver以外は未適用として元画像を保持する。空背景＋単一の文字描画経路、正のscaleを対象とし、未知の字形・装飾・clip等を推測で処理しない。元の文字情報がない場合は検証可能なcmap対応だけを使う。Stream callbackのBeginDraw/EndDrawは実セッションを開始しない。

## 保存・Animation互換性

既存CLR型JustificationShape.JustificationParameter、AssemblyVersion1.0.0.0を維持する。Text/Font/FontSize/Mode/Width/MaxSpacing/JustifyLastと追加のKeepPunctuation/TextColor/SegmentDataの識別子・型を変更しない。Mode Normal=0/LongestLine=1/FixedWidth=2/FirstLine=3を維持する。文字グループUIは非表示だが、既存保存情報・描画・内部編集とテストを保持する。

SharedDataStoreはShape種類切替の一時的な設定引継ぎであり、実project保存の証明ではない。Animation.CopyFromの値・モードのコピーと、KeyFrames/Length/評価contextの再接続は別。公開SetKeyFrames/SetAnimationParametersで手動再接続したフレーム評価は独立検証しているが、ホストの自動再接続は未確認。

SDK公開JSON APIの具体型による合成round-tripは検証する。interfaceを既定settingsで復元する試験は型情報不足で失敗し、ホストが使う型識別・保存settingsは確定していない。安全な旧YMM4 project fixtureは未取得。現行合成JSONや旧plugin ZIPを、旧project互換の証明と扱わない。

## CI/CD・配布

PR/main push/手動/workflow_callでWindows回帰、通常jobはcontents:read。公式Actionを完全SHAに固定し、結果.ci/resultsだけを14日保存する。SDK全体やworkspaceはArtifactに含めない。

Versionはcsproj、FileVersionは製品版の数値部分、AssemblyVersionは互換識別、InformationalVersionは版+完全ソースSHA。検査でDLL内SHAとmanifest.sourceHeadを照合する。YMMeはZIP形式でYMM4TextJustification/以下のDLL/README/LICENSE/NOTICEの4filesだけを含め、manifest/hash/notesは外側へ保存する。SDK DLL/PDB/testEXEは同梱しない。

v*タグは同じ回帰成功後だけDraftを生成し、そのjobだけcontents:write。版/notes/manifest/sourceHead==tag commit/hashを照合し、既存Releaseは上書きしない。常に--draft --verify-tag、ハイフン版だけ--prerelease。タグ/公開にはユーザー承認が必要。PRのcheckoutは仮想mergeのため、branch HEADとtreeが同じでもDLL内SHAと候補hashは異なる場合がある。配布候補と受入はsourceHead/hashを明示して固定する。

対応YMM4の実機範囲、公開条件、権利は[README](../README.md)、[公開前チェック](release/public-release-checklist.md)、[実機受入](acceptance/host-acceptance.md)、[ソースの由来](legal/source-provenance.md)を参照する。
