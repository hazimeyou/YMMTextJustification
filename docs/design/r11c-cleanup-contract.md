# R11-C cleanup 契約

実 ShapeSource の layout で Dispose後 hook を最初に投げると、修正前は元の描画例外が消え、2件目 layout の解放が行われないことを再現した。修正後は主例外を保持し、target wrapper、brush、各 layout、format、factory の各解放を個別に試し、例外を発生順で集約する。新 Output の公開はこれらの解放後に移動し、解放後 hook 失敗では旧 Output が維持される。再描画を検証。

テストhookは内部専用かつ各実 Dispose 完了後に呼ばれ、COM Dispose が途中で失敗した実例ではない。複数 layout、brush/format/factory、描画/EndDraw/Close/Target復元境界との組合せを測定。wrapper の Dispose 例外の場合も次へ進む実装だが、実際のCOM解放成功は検証できない。layout1 QueryInterface wrapper の using や Source.Dispose 内の実例外は別途未検証。
