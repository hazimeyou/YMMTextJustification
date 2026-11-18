# R8 実機受入への引き継ぎ

前提: YMM4 4.57.0.1 / Plugin assembly 1.0.0.0 / .NET 10 を起点にするが runtime の互換性未実証。ShapePrototype Release DLL と参照する host が提供する YMM4.Plugin、Controls、Vortice / SharpGen 依存の整合を確認し、再配布の扱いは SDK / 配布条件を検討する。公式 [plugin 配置手順](https://manjubox.net/ymm4/faq/plugin/how_to_use/) は user/plugin を案内するが、今回本番へ配置していない。

安全な非本番環境の分離を事前に確認し、新規 disposable project のみ使用する。起動・ロード・図形登録、テキストと Font、FontSize、Mode、Width、MaxSpacing、JustifyLast、複数段落と描画を確認。3/5 keyframes、直線/加減速、3 animation を設定し Shape 切替前後と保存再読込前後の全キー・補間・複数時刻を比較。正常系に加えて不正値と device 更新、ログを最小限に収集し機密や実テキストを残さない。

依存未解決、host の予期しない exception、描画・値不一致、未知の書込先や rollback 不確実性を停止条件にする。独立試験領域の削除は実際に作成したテスト専用のものに限定し、共有設定の復元を推測しない。R7 は実機用 DLL パッケージを作成・配置していない。R8 用の具体的な分離・rollback・ログ回収手順と host 更新・保存契約は未確定、実機受入は BLOCKED。
