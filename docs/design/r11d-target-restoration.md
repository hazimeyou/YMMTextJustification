# R11-D Target 復元

GetTarget は現在の targetを返す。SetTarget はvoid、無効なtargetや別resource domainによりcontextがerror stateへ入る。根拠 https://learn.microsoft.com/en-us/windows/win32/api/d2d1_1/nf-d2d1_1-id2d1devicecontext-gettarget と https://learn.microsoft.com/en-us/windows/win32/api/d2d1_1/nf-d2d1_1-id2d1devicecontext-settarget 。

R11-C テストを今回再実行し、2つの有効なWARP domain間のSetTargetはmanaged exceptionなし、次のEndDrawで0x88990012を確認。これは復元setter自体の失敗ではない。正常復元・既存の復元前hook失敗・描画/EndDraw後の復元は独立context上で確認。ホストの描画セッションを追加開始/終了せずに復元後の遅延エラーを確実に検出する方法と、getter wrapperのhost参照契約はUNVERIFIED。
