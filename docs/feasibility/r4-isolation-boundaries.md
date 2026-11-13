# 隔離プリフライト

| 項目 | 状態 | 根拠 |
|---|---|---|
| C01 app 本体 | PARTIAL | 空のテスト先のみ、実行用コピーなし |
| C02 plugin | PARTIAL | 公式配置先は user/plugin、隔離ロード未確認 |
| C03 setting | UNVERIFIED | user/setting 存在、他の保存先は未確定 |
| C04 cache | UNVERIFIED | user/cache と local app data 候補の実利用不明 |
| C05 temp | UNVERIFIED | user/temp と OS TEMP の実利用不明 |
| C06 project | PARTIAL | 空の検証先あり、YMM4 の保存先を強制できるか未確認 |
| C07 registry | UNVERIFIED | 限定した名前の候補確認のみ |
| C08 user profile | UNVERIFIED | OS 共有 profile を使う実行境界未確認 |
| C09 shared files | UNVERIFIED | 既存設定や外部 plugin 等の参照未確定 |
| C10 external process | UNVERIFIED | 実行せず |
| C11 single instance | UNVERIFIED | 実行せず |
| C12 rollback | UNVERIFIED | 空領域は消去可能だが共有状態を識別できない |

重要な書き込み先が UNVERIFIED のため preflight は FAIL、YMM4 は起動禁止。空のディレクトリ作成は本番を隔離したという証拠ではない。
