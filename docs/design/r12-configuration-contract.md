# R12 設定契約

| プロパティ | 型 | 表示 | 既定 | 用途 |
|---|---|---|---|---|
| Text | string | テキスト | 日本語の文章\n短い行 | 原文、null時rendererは空として扱う |
| Font | string | フォント | Yu Gothic | 指定font、fallback face 未確認 |
| FontSize | Animation | サイズ | 48 | 1–1000、slider 1–200 |
| Mode | Mode | 配置基準 | LongestLine | Normal=0、LongestLine=1、FixedWidth=2 |
| Width | Animation | 指定幅 | 400 | 0–10000、slider 0–1000 |
| MaxSpacing | Animation | 最大間隔 | 100 | 0–1000、slider 0–100 |
| JustifyLast | bool | 段落最終行も均等配置 | false | trueで最終行も対象 |

既存Mode.Normalを無効相当として再利用し、toggleを増やさない。最長行の基準には段落最終行・空行も含む。単一改行は同段落の行区切り、空行は段落区切り。余白・デバッグ表示・自動折返しは追加しない。属性の表示名2件のみ変更、プロパティ名・型・enum値・初期値は変更しない。

計算器は未定義enum、非有限・負の固定幅を拒否、幅0は許容し圧縮せずoverflow診断。Animation.SetFirstValueは -1,10001,NaN,±Infinity をそのまま保持したが、同一評価条件のGetValueはそれぞれ0,10000,NaN,10000,0。NaNをShapeSourceへ与えるとArgumentException、旧Output保持。SDKによる評価値制約と計算器の入力検証は別。値補正を新規実装していない。無効フォント名で描画更新は成功、実際のfaceは未確認。
