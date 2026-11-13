# 現状レイアウト仕様

NORMAL は間隔を変えず、target 0 は使用しない内部値。LONGEST_LINE は空行と段落末尾を含む全行の measured advance の最大値。FIXED_WIDTH は非負の指定幅。対象行の eligible boundary 数 N が正で不足幅が正なら不足/N を均等に追加し最大間隔に制限する。N=0 の不足、上限到達、圧縮が必要な対象行は診断し、圧縮しない。段落末尾を除外する場合、除外行の幅も最長行の基準には含む。除外された行について overflow 診断は行わない。単一行はデフォルトで末尾除外、末尾も揃える指定なら固定幅で対象になりうる。

明示改行 CRLF/LF/CR は行区切り、空行は段落区切り。空白のみの行は空行とみなさない。末尾改行は空行を残す。元文字列を保持し text element の境界を切らず、shaping cluster 情報を呼び出し側が提供する。soft wrap は入力側が明示する場合に計算器が受け取れるが Shape は未対応。先頭・末尾空白は削除せず、advance と eligible boundary として計測側の定義に含まれる。空行は幅0で基準計算に含まれる。左右余白は現在なし。

R10 は個々の advance が有限でも合計が double の範囲を超える問題を再現し、行幅の非有限値を ArgumentException として拒否した。実フォント計測から導く測定値の精度や位置は renderer 次第。kerning、ligature、fallback、bidi、複雑文字、禁則、縦書きと ink bounds 揃えは未保証。
