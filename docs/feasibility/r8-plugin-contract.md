# Plugin contract

ローカル実 DLL の reflection により ShapePrototype 1.0.0.0、public JustificationPlugin : IShapePlugin / IPlugin、public parameterless constructor と public JustificationParameter : IShapeParameter、parameterless / SharedDataStore constructors、公開設定を確認。独立 StateTests は public SharedDataStore を使って試作の parameter を実行。ASSEMBLY_VALID は限定 PASS、PLUGIN_CONTRACT_COMPATIBLE は public signature と build の範囲で PARTIAL。HOST_LOAD_UNVERIFIED。reflection はホスト discovery、登録、実描画や runtime dependency の保証ではない。
