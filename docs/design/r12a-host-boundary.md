# R12-A Host 境界

| 対象 | 分類 | 根拠・未確認 |
|---|---|---|
| 形状切替 SharedDataStore | CONTRACT_VERIFIED | 公式サンプル・公開メタデータ、合成in-memory test |
| SDK public JSON / concrete parameter | CONTRACT_PARTIAL | 公開シグネチャと独立round-trip。host project仕様は不明 |
| interface polymorphic identity | CONTRACT_UNAVAILABLE | SDK既定settingsの独立testは失敗。host独自設定は不明 |
| 旧fixture | LEGACY_FIXTURE_UNAVAILABLE | 安全な対象の名称探索に限定 |
| 実project保存/読込・旧互換 | HOST_ONLY | 実機環境未準備 |
| Animation自動context再接続 | HOST_ONLY | 手動再接続後のみ評価一致 |
| host Output参照・公開後Dispose例外 | HOST_ONLY | R11-E独立回帰は成功 |

安全条件が未成立のためR9-B/R13-BはNOT_READY。本番 YMM4起動・ACL調査・本番設定/プロジェクト操作なし。ホストだけが使う可能性のある設定を推測しない。
