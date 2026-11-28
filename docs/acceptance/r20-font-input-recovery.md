# R20 未設定フォントの描画回復

実機報告: YMM4 Lite 4.57.0.1、Frame 49 / Length 300でCreateTextFormatがE_INVALIDARG (0x80070057)。フォント/サイズ欄には何も表示されていなかったとの申告。実機の引数は未採取なので、nullやNaNだったとは断定しない。

独立した実DirectWriteで、nullフォント名、サイズ0/負/NaNが同じHRESULTになることを確認。実ShapeSourceへnullフォントを与える回帰を追加し、修正前に同じ例外を再現した。.ci/r20-font-fix/before.logに合成データの失敗記録を保持。

修正は描画時だけの補正。null/空白/埋込みNULを含むフォント名はYu Gothic、非有限・非正・float変換不能なサイズは48へ置き換える。正常値は維持し、パラメーターやAnimation制御値は書き換えない。Sourceとエディターの計測/描画で共通処理を使用する。なおSDKが有限値へ補正したサイズはその評価値を使う。

補正後もDirectWriteがE_INVALIDARGを返す場合は、フォント/サイズの再設定を案内する例外へ元のSharpGen例外をInnerExceptionとして保持する。描画失敗を正常終了へ変換せず、既存のOutput保持と一時リソース解放を維持する。

追加試験はnull/空/空白フォント、NaNサイズ、初期フレームと報告相当の49/300、保存値非変更、正常設定へ戻した後の再描画、エディターのgeometry/実WARP preview。全回帰14工程、Release/ReleaseTest、ReleaseInspectionとYMMe CRC/allowlist/SHA256は成功。ログは .ci/r20-font-fix/full-regression-01。DirectWrite単体診断は DirectWriteProbe --invalid-font-inputs。

実機での再確認は未実施。初回既定値の補正によって設定内容が失われないことを確認しているが、今回の実機報告全体が解消したとは扱わない。今回のデバッグ候補はR19固定VM候補と区別する。ユーザーのYMM4を自動停止せず、既存プロジェクトも変更しない。
