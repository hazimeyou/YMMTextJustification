# 技術的負債

1. 高: YMM4 host 認識、ShapeSource 描画、保存/reload、animation context と video output 未検証。安全な実機環境が必要。
2. 高: 境界の追加単位は shaping cluster。日本語禁則、複雑文字・RTL、color emoji、soft wrap、font fallback face、glyph 省略と ink bounds は保証できない。
3. 高: diagnostics は Shape UI へ表示されず、overflow / spacing limit がユーザーに見えない。EndDraw 失敗時の device context / resource lifetime 未確認。
4. 中: renderer と harness の測定・配置コードが重複。設計変更前に ShapeSource を適切な公開 context で検証する。
5. 中: 固定 line height=fontSize*1.3、左基準・白色、アウトライン・影未対応。scale・DPI・透明背景・baseline 未検証。
6. 中: UI 日本語説明、margin、保存・migration・unknown enum/font 不正値の扱いは Review Required。商用配布ライセンス・third party redistribution 未確認。
7. 隔離: ユーザー申告の既存 profile への FullControl と ACL 問題は未解決。R10 で ACL 調査を再開せず、R9-B は NOT_READY。
