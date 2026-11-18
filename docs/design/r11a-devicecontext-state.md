# R11-A DeviceContext 状態

テストでは借用 DeviceContext に独立 command list を設定し、GetTarget の返却 wrapper の NativePointer を元と比較した。元 target はテスト側が所有する。getter で取得した COM 参照 wrapper は using で解放し、元オブジェクト本体は解放しない。元の target が null の場合も同様に復元する。元 wrapper の同一性ではなく native identity を比較した。

修正前は正常描画後 target=null。BeginDraw 直後の例外の後、次の Update は 0x88990001 で失敗した。修正後、正常・例外・EndDraw失敗・再描画後は元 Target を観測し、例外後再描画も成功。共有ホストがセッションを開始済みの状況・ホスト実動作は未検証。Target getter の COM 参照契約と SDK 側 lifetime は実ホスト受入でも要確認。

Direct2D は BeginDraw に対応する EndDraw を要求し、失敗 HRESULT の EndDraw を再実行しない: https://learn.microsoft.com/en-us/windows/win32/api/d2d1/nf-d2d1-id2d1rendertarget-begindraw 。Target API: https://learn.microsoft.com/en-us/windows/win32/api/d2d1_1/nf-d2d1_1-id2d1devicecontext-gettarget
