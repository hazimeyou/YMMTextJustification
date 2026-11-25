# R19 受入シナリオ（実行定義ではない）

全工程NOT_RUN。1シナリオ/1 Run、合計120秒以内、112秒で操作打切り・8秒以上を終了と証拠処理へ予約する。時間不足ならPARTIAL/BLOCKEDで停止し、無断延長/再試験しない。共通の前提/Recoveryはplan.jsonとrequest.md参照。依存シナリオの承認済み成果物を専用コピーへ再配置する準備も管理側の個別承認対象。

|ID / 目的|依存|対象・許可操作|期待結果|失敗条件|証拠|
|---|---|---|---|---|---|
|S01 起動・プラグイン認識|なし|exact approved YMM4 executable and installed candidate / 通常権限で起動し、図形一覧の「均等配置 (試作)」を確認。既存pluginを上書きしない。|候補DLLを実ロードし対象図形が一意に存在。正常終了。|起動失敗、候補/ロードDLL不一致、重複図形、未知のダイアログ。|owned-window-png, loaded-dll-hash, start-marker, receipt|
|S02 図形アイテム追加|S01|new synthetic scene, 30fps / 120 frames / 承認された新規合成シーンへ対象図形を1個追加しshort.txtを入力。|文字列と全設定欄が表示され、欠落なく描画。|別図形、設定欄欠落、文字順変更、例外。|owned-window-png, settings-record|
|S03 通常・最長・指定幅・先頭行|S02|multiline.txt, settings-intent.json / 4モードを切替。32px、幅400、最大間隔100、末尾ON/OFF。測定したadvanceを記録。|通常は字間追加0。最長/先頭は対象行基準。指定幅はmin((400-advance)/有効境界数,100)、負なら拡張0。ink端とadvanceを混同しない。|圧縮、字間上限超過、誤った段落末尾、文字欠落。|owned-window-png, layout-expectation, settings-record|
|S04 エディター起動・終了|S02|single selected item / 「配置エディターを開く」から「文字グループの配置」を開きキャンセル、再度開き閉じる。|所有するYMM4の編集画面が一意。キャンセルで元データ不変。|異なるプロセス/所有者、複数候補、勝手な保存。|owned-window-png, settings-before-after|
|S05 分割と結合|S04|short.txt and unicode.txt / 今日は/とても/いい天気ですへ分割、同一属性の隣接groupを結合。Unicodeは書記素単位分割。|原文不変、境界/個数/順序が正しい。改行を跨ぐ結合を拒否。|結合文字/ZWJの分断、文字欠落、不正結合。|owned-window-png, group-record|
|S06 X/Yドラッグ|S05|second group selected / ドラッグと数値でX=20,Y=-10へ調整。他groupは動かさない。|補正が数値/描画に一致し、原文と自動基準を保持。|選択違い、他group変化、補正喪失。|owned-window-png, settings-record|
|S07 回転・拡縮|S06|selected group, Rotate/Scale/ScaleX/ScaleY handles / 回転30度、横1.5、縦0.75を操作と数値で確認。|選択原点を中心に描画し数値と一致。未選択group不変。|別group変更、軸混同、描画欠落。|owned-window-png, settings-record|
|S08 Shiftで比率固定|S07|initial scaleX=2, scaleY=3 / 両軸handleをShift併用で拡縮。|scaleX/scaleY=2/3を維持（数値誤差1e-6）。Shiftなしは独立操作。|比率変化、反転、不正倍率。|owned-window-png, numeric-before-after|
|S09 指定幅ガイド|S04|FixedWidth only / オレンジhandleで400から500pxへ変更しUndo、再度変更しEscape。|幅欄/ガイド/描画が同期。Undo/Escapeで400へ戻る。|幅不一致、Animationの他キー喪失。|owned-window-png, settings-before-after|
|S10 全体色と個別色|S05|three groups / 全体Cyan、第二group Red、その後全体Lime。|第二groupだけRedを維持し、他groupはLimeを継承。alphaも保存。|個別色喪失、継承失敗、透過不正。|owned-window-png, color-record|
|S11 Undo・キャンセル・確定|S06|record original SegmentData and Width values / 移動/幅変更→Undo。変更→キャンセル。再変更→確定。|Undo/キャンセルは元値。確定は1編集単位で反映。再計算で手動補正を保持。|キャンセル漏れ、二重反映、意図しない消失。|owned-window-png, settings-before-after, edit-transaction-record|
|S12 保存・終了・再読込|S10,S11|approved private output path selected by manager / 合成projectを未使用名で保存、正常終了後に同一ファイルを再読込。|保存完了とファイルSHA、終了/再起動、再読込完了を証明。|保存エラー、既存ファイル上書き、PNGだけで保存成功判定。|saved-project, file-hashes, save-reload-record, receipt|
|S13 復元値・描画照合|S12|hash-pinned project created by S12 / group構成、X/Y、色、回転、各倍率、幅を保存前後で比較。|全設定完全一致、同条件同フレームの描画が一致。フォント/DPI条件を記録。|設定欠落、違うproject、PNGだけの同値判断。|saved-project, settings-before-after, owned-window-png, file-hashes|
|S14 Animation時刻別評価|S12|host-created Width animation from recipe / 0/30/60/90/119フレームで値と描画を保存前後に記録。Shape切替も確認。|キー数/時刻/モード/制御値が維持され、各フレーム値差<=1e-6。ホストが再接続した事実を記録。|先頭値だけ一致、キー欠落、評価差、未接続。|keyframe-record, frame-values, owned-window-png, saved-project|
|S15 動画出力|S13,S14|synthetic 4-second scene, approved codec and unused output / 承認された出力方式で4秒を出力し、フレーム0/30/60/90/119を検証。|アプリ成功表示、出力非空/デコード可能、4秒±1frame、期待文字/配置/色/Animationを含む。|失敗/timeout/未完ファイル、PNGだけで出力PASS、未知codec。|video-output, export-record, decoded-frame-check, file-hashes|
|S16 境界入力と設定維持|S05|empty/one/long/unicode/multiline/retention files / 各合成入力を専用コピーで確認。一意groupへの挿入/移動と重複時の安全fallbackを確認。|例外/欠落なく編集可能。書記素保持、曖昧な対応へ誤適用しない。|クラッシュ、ハング、誤ったgroup設定移行。|owned-window-png, group-record, diagnostics|
|S17 連続編集と解放|S11|same owned process, no parallel trial / 10回以内のエディター開閉/確定/取消を時間内で実施。前後memory/handlesを観測し正常終了。|再編集可能、終了時に所有process終了・lease解放。単一memory差でリークなしとは断定しない。|増加傾向/ハング/残存process、lease不明、時間超過。|resource-samples, operation-journal, receipt, recovery-record|
