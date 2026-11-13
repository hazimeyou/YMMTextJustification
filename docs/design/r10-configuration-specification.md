# 設定仕様案と既存値

現状の Shape の公開設定。UI の表示、保存、互換性は実 YMM4 未検証。範囲は Animation の構築時の min/max と slider 表示範囲を区別する。

| 現在の表示 | 用途 | 既定値 | 内部範囲 / slider | Animation |
|---|---|---|---|---|
| テキスト | 原文 | 日本語の文章＋改行＋短い行 | 文字列、null時の処理は現状未確定 | なし |
| フォント | font 指定 | Yu Gothic | フォント候補、fallback の face は未検証 | なし |
| サイズ | font size | 48 | 1–1000 / 1–200 | あり |
| 配置 | Normal / LongestLine / FixedWidth | LongestLine | 3 enum、未知値は計算器が拒否 | なし |
| 幅 | FixedWidth target | 400 | 0–10000 / 0–1000 | あり |
| 最大間隔 | 追加 spacing 上限 | 100 | 0–1000 / 0–100 | あり |
| 段落最終行も均等配置 | 最終行を対象に含める | false | bool | なし |

設定は SharedDataStore に保存する設計、実 project 保存・reload・過去 version 互換性は UNVERIFIED。既存 state の変更や未知 enum/null を勝手に補正しない。通常/有効切替は現状 Mode.Normal、独立した toggle なし。左右余白と debug 表示は未実装。将来の UI には「通常／最長行／指定幅」、最終行も揃える toggle、最大間隔を優先する案。左右余白の追加・正式な表示名・互換 migration・不正 font の UI 表示は **Review Required**、本工程で仕様確定や実装を主張しない。
