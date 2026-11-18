# R14-B 最小受入計画（未実施）

前提: 独立したWindowsゲスト、.NET10、対象YMM4 Lite、内部検証DLL、合成テキスト、専用project/output/log、復元点。ホスト・既存YMMPrint・本番profile/settings/plugin/projectへ影響しない境界を確認し、必要なVM作成・起動、YMM4導入・起動を個別にユーザーが承認する。証跡と出力の移送先、共有権限、rollbackも先に確認する。条件不足なら実行しない。

1. 認識: YMM4起動、plugin読み込み、Shape一覧、依存DLL、エラーを確認。
2. UI: テキスト、フォント、サイズ、配置、指定幅、最大間隔、段落末尾の各設定を編集。
3. 描画: Normal/最長/固定、複数段落と設定変更後の更新を確認。
4. Animation: 初期値、複数キーフレーム、時間移動時の評価と描画。
5. 専用合成projectを保存、終了、再起動、再読込し、全設定・animation・画面を比較。
6. 短い合成動画を専用出力先に書き出し、画像・ログ・差を記録。
7. 不正幅/存在しないfont/読込失敗の挙動を、隔離環境で影響を限定して確認。
8. 証跡のhashと必要なredaction、専用領域のみのrollback、元環境保全を確認。

各項目はPASS/FAIL/BLOCKED/NOT_RUNで記録。ホストへの書込み可能性不明、本番settings/plugin/projectにアクセス可能、所有権・復元不明、想定外のfile/process/DLL、管理者権限が必要な状況では停止する。上記は計画であり実機受入結果ではない。
