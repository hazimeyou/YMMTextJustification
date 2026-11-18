# R11 技術的負債

1. 高: 共有 DeviceContext の BeginDraw 後の例外時回復、従来 Output の使用、Target 復元と host 所有権が未確認。host を起動せず Source 経路を駆動する fixture を検討。
2. 高: Host DLL load、Shape描画、Animation の評価 context 再接続、保存再読込、動画出力は未検証。R9-B は NOT_READY。
3. 中: 描画経路の cluster/spacing 重複。共通化には Source 実行の比較テストが必要。
4. 中: DPI、baseline、glyph 単位の欠落、フォールバック face、長期リソース検証が未完。
5. 中: エラー分類と利用者への通知、前フレーム Output の失敗後ポリシーが未確定。
6. 有料配布: ライセンス、配布・サポート、対応ホスト、実機品質は未確定。
