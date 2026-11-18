# R11-C Target 復元

公開 SetTarget は void。異なる resource domain の target で context が error state になり得る（https://learn.microsoft.com/en-us/windows/win32/api/d2d1_1/nf-d2d1_1-id2d1devicecontext-settarget）。GetTarget は現在の target を返す。ホストの session と所有権は未確認。

独立実測: 別々の WARP D3D/D2D device の有効な command list を他方の新規 context に設定。setter は managed exception を投げず、BeginDraw/Clear/EndDraw は HRESULT 0x88990012 を返した。これは実 API の遅延エラーであり、既存 Target を復元する setter 自体の失敗やホスト回復の実証ではない。不正ポインタ、解放済み参照、本番機能は使用していない。

R11-B の before-target-restore hook は setter 前の模擬失敗。Target が戻らなかった場合はテスト所有者が戻し、その後の再描画を実行した。復元 setter の遅延失敗を必ず検出できるという契約は未検証。
