# R11-E Output 所有権

ShapeSource が生成した command list wrapper を保持し、Output は借用者へ同じwrapperを返す現行構造。host が wrapper または独自COM参照を保持する期間は未確認。wrapper.DisposeとCOM全参照の解放は別。DeviceContext は借用物でDisposeしない。

比較: A 旧Dispose→新公開は旧Dispose後の例外でOutputが無効となる（R11-D実測）。B 新公開→旧Disposeは公開済み新wrapperを維持できるが、Updateが例外でもOutputが変わり得る。C 旧参照を先に切り離す方式はOutput不在があり得る。Bを採用し、新command listがEndDraw、Close、Target復元、一時リソース解放を通った後だけ公開する。旧wrapperのDispose成功は確認できない場合がある。ホスト契約は仮定として残す。
