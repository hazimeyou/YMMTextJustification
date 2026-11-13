# A 標準テキスト
判定 UNVERIFIED。TextItem は Text、Font、FontSize、LetterSpacing2、WordWrap、MaxWidth、Decorations、Style 等を public として公開する（api-inventory）。Text 文字列の明示改行は読めるが、実際の折返し行、行ごとの測定幅や spacing、layout interception の公開契約は確認できなかった。public setter はサポートされた選択アイテム編集、undo、更新通知を証明しない。全体の文字間隔と行単位の間隔は別。タグ・装飾、アニメーション、元テキストの保持を含む実機操作は未検証。

Unicode の半角/全角/NBSP/thin/hair space 挿入はフォント・fallback・shaping・末尾空白除去で幅が変化し、近似であり内容や装飾位置を変える。計測実験未実施なので精度を主張できない。原文を別に保持しても保存形式・再編集同期が未解決。明示改行は段落区切りと同義ではない。YMM4 の soft wrap と改行を識別する公開 API は未確認。
