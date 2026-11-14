# R11-B リソース所有権

| 所有物 | 所有と現在の解放 | 残る課題 |
|---|---|---|
| DeviceContext | host借用、Disposeしない。テスト側が WARP contextを所有 | host lifetime・draw session契約未確認 |
| previous Target | getter wrapperを using で解放し、元Targetへ設定 | 実 setter はvoidで遅延errorがあり得る。COM参照寿命のホスト確認必要 |
| 新command list | 失敗時Dispose、成功時Outputへ移す | 実Dispose途中の失敗未注入 |
| 旧Output | 成功commit時に旧wrapper Dispose | 実Disposeが途中失敗した場合、旧wrapperが使用可能か不明 |
| layout | finally内で順番にDispose | Disposeがthrowすると残りのlayoutを試さず、元例外を上書きし得る |
| format / factory / brush / previous target wrapper | usingによりDispose | Dispose中例外と元例外の同時発生は未注入、usingによる例外上書きの可能性 |

commit前の模擬例外で新command listが未解放となることを再現し、commit失敗時も新wrapperをDisposeし、追加のcleanup例外を集約するよう修正。模擬例外は旧OutputのDispose自体の失敗ではない。残存のfinally/usingの課題を解決済みとは扱わない。
