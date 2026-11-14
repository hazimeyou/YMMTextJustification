# R11-A ShapeSource ライフサイクル

開始 HEAD 5cdb735f74e4f48585a2606cffa16665c0b93dac、.NET SDK 10.0.404、参照 YMM4 Lite 4.57.0.1。YMM4は起動しない。公開 IShapeParameter.CreateShapeSource の生成を先に確認し、例外注入は InternalsVisibleTo により同じ internal JustificationSource を直接生成する。テスト用 D3D11 WARP device → DXGI device → D2D device → DeviceContext6 を作り、IGraphicsDevicesAndContext の DeviceContext のみ実装する。残りの property は使用されれば例外を出す。

Update は Animation 評価、DirectWrite format/layout と cluster、計算器、spacing、borrowed DeviceContext の brush と command list、BeginDraw、描画、EndDraw、Target復元、Close、成功時Output更新の順。プラグイン自身が BeginDraw を呼ぶため、その開始分を EndDraw する。ホストが事前に BeginDraw 済みか、再描画をいつ要求するか等の契約は未確認。

初回Outputは例外。正常更新は command list 出力、次の成功で旧 wrapper を Dispose。失敗では旧 Output を保持して例外を返す。Dispose は現状出力を解放、再呼出し可能。Dispose 後 Update は現在成功するが、これがホスト契約上正しいか UNVERIFIED。
