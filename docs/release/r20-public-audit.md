# R20 公開前監査

Instruction ID: YMMTJ-R20-PUBLIC-RELEASE-PREPARATION-20261129。BEGIN/END一致を確認。監査日2026-11-29。

## 基準と成果の保全

Repository: hazimeyou/YMMTextJustification（開始時Private）。基準mainはe6d2e5f37114d110600ab87e1de69c5f65c35a19。PR #4は84820b7b5ffe9a57744c3b5ccbc29c117b232949、OPEN・未マージ。R20専用worktree/branchをmainから作り、PR #4までfast-forwardして全成果を含めた。元checkoutと既存worktreeは変更・削除していない。PR #4のマージ・履歴書換えは行っていない。

## PR #4 別工程レビュー

別のCodexエージェントがコード・描画・例外処理・保存・互換性・テストを読み取り専用でレビューした。外部第三者の独立承認ではない。元PR #4はREQUEST_CHANGES、Critical 0 / High 2。

|ID|対象と発生条件|影響・R20対応|
|---|---|---|
|H1|TextCommandSink.DrawImage: 固定SDKのcallbackでnative null矩形と明示的な空矩形が同じ表現になる。可視siblingと空矩形で隠れた文字を合成した場合|隠れた文字が再表示される。内容を持つ複数枝や直接描画との混在を拒否し、元画像を保持する。透明矩形もboundsに寄与する内容として扱う。|
|H2|SetPrimitiveBlend / FillRectangle: Copyブレンドで透明矩形により文字を消した場合|消去が欠落して文字が再表示される。SourceOver以外は未適用。許可した透明bounds矩形は再描画する。|

製品の描画エンジンや保存形式を置換せず、対応対象を安全側へ絞った。6つの回帰ケースを追加し、従来50項目は56項目に拡張。別エージェントの再現ハーネスでは修正前2 PASS / 4 FAIL、修正後6 PASS / 0 FAIL。正常な空背景+単一foreground文字列のネイティブ構造は引き続き適用する。元PR #4単体をそのまま承認する結果ではなく、R20の修正込み候補をレビューする。

## ファイル棚卸し

開始時646 tracked files: 製品13、テスト28、CI/CD 2、開発補助21、文書228、受入証跡331、過去資産23。不要と確定できたtracked fileは0で、削除0。利用中fixture、合成画像、Recovery関連の記録、非表示のグループ編集処理は保全した。空のlegacy-project-history.logは旧fixture探索で結果がなかった証跡であり維持。分類は公開可否の承認とは別。

## 履歴・公開露出監査

開始時の全到達可能refsは59 commits / 748 unique blobs / 1,169 objects。origin headsから到達するobject unionと一致し、local-only objectは0。タグ0。PR #1〜#4のhead/merge refsと本文・コメント・review、現存Actions artifact 10件を確認した。PR #3/#4のmerge treeは各headと一致。artifactはAPI digestとSHA-256、CRC、入れ子YMMeを照合。16 PNGは合成描画画像、唯一のtracked ZIPはテストで使用する過去の4ファイルfixtureで、SDK/Recovery ZIPではない。

Gitleaks 8.30.1（公式checksum照合）と全blobのUTF-8/UTF-16 credential/private-key/JWT走査を実施。確認できた秘密情報0。Gitleaks raw exit=1 / finding=1は、SDKログの空のPublicKeyToken欄token=が次行DLL名にまたがった誤検知で、全7行のメタデータ構造を確認した。raw結果を隠してscan cleanと扱わない。個人メール0、machine SID 0、private-IP風の一致はassembly versionだった。

**Medium HM-01**: 過去の文書・buildログにownerの絶対パスと、検証アカウント/ACL/Recovery運用の内部環境情報が残る（profile pattern 22 hits / 15 blobs、例示も含む）。パス単体を秘密と断定しないが、Public化前にownerが露出を許容するか判断する必要がある。現在のファイルだけを消しても履歴に残るため、削除・書換えを勝手に行っていない。

**Low HL-01**: 過去fixtureのplugin DLLは回帰で必要。無条件削除しない。過去のライセンス/NOTICEを現行文書に差し替えず維持した。

pattern走査は未知形式・難読化・画像内データまでの不存在証明ではない。到達不能objects、削除済refs、失効artifact、全Actions生ログ、外部サービスは包括対象外。R20追加差分と最終候補は別途最終走査を行う。

## 依存関係・権利

製品csprojのPackageReference/ProjectReferenceは0、SDKの明示Referenceは9、すべてPrivate=false。NuGet依存0はruntime依存0を意味しない。.NET/WPF、YMM4、Vortice/SharpGen等はホスト側参照で、配布はplugin DLLと3文書のみ。DLLのPE直接参照と出力一覧を確認し、SDK DLLやPDBを同梱しない。

MITと既存の同一権利者の別名を維持。Vortice/SharpGen/Mathematicsの宣言revisionに対応するMIT本文を固定URLで確認し、THIRD_PARTY_NOTICESを更新した。Communityはユーザーの開発資産との決定を尊重する一方、fork所有だけで上流の権利は消えない。過去比較と今回調査で比較対象の範囲で特徴的な実装部分の直接コピーは特定していないが、由来の全件証明や法的承認ではない。参考範囲の確認は残件。確認済み重大違反0、legal clearance NOT_CONFIRMED。

## 公開判断

公開作業は未実施。Public化にはHM-01の履歴露出判断と由来/権利の確認が必要。Release公開には加えて実機保存・再読込、Animation、短い動画出力、正常終了と候補hash固定が必要。未承認のVM/本番操作は行わない。最終結果・CI・候補hashはR20受入結果を参照。製品DLLのInformationalVersion内の完全SHAもmanifest.sourceHeadと同じコミットに照合し、同じ版の古いDLL取り違えを拒否する。

生ログ・機械台帳はGit対象外の専用 .ci/r20-public-release/ と各監査scratchに保管する。秘密情報の値を監査報告へ転載しない。
