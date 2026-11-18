# R11-D Update 状態遷移

基点 f7e67aecf547069443aee77b738b6dac584b682b。公開 shape source、独立WARP、既存SDK、合成データを使用。YMM4 本体は起動しない。

Idle → 値評価/format/layout → layout1 spacing → 一時 target・BeginDraw → EndDraw → Target復元 → Close → target wrapper/brush/layout/format/factory解放 → 新command list ready → 旧Output Dispose → 新Output公開。失敗前に公開されたOutputは維持する設計だが、旧Output Dispose 後・新Output公開前の境界例外では旧wrapperが既に解放され、新wrapperもcleanupで解放され、Outputが解放済みwrapperを指すことを独立試験で確認。これは実COM Dispose途中失敗ではなくDispose完了後hookの模擬例外。原因と実測の範囲を明記し、この問題は未修正。

Update正常・描画失敗・Close/Target hook失敗・cleanup hook失敗と再描画は既存テストで検証。HostがOutputを保持する期間とDeviceContextを使用する順序は未確認。失敗後に新Outputを公開するか、旧Output破棄の不確実性をどう報告するかはhost契約を含む設計判断が必要。
