# R13-A2: Release とテスト構成

開始 e5b3a572b22eaccdfd55eb0db9afa462832646df、Windows、.NET SDK 10.0.404、net10.0-windows。ShapePrototype の `ReleaseTest` は最適化を有効にし `SHAPE_TEST_HOOKS` を定義する。`Release` は定義しない。AssemblyInfo の InternalsVisibleTo と JustificationSource の注入 constructor、afterBegin、testHook、cleanupHook の呼出しをテスト構成に限定した。描画・EndDraw・Close・Target復元・cleanup・例外集約は両構成に残る。Debugではhookを有効にしない。

R11-A〜Eの異常系は `dotnet run --project ShapeLifecycleTests -c ReleaseTest`。`Release` でこの異常系をビルドすることは意図しない。配布Releaseの通常動作は `dotnet run --project ReleaseSmokeTests -c Release -p:DebugType=None -p:DebugSymbols=false` で、公開CreateShapeSourceからWARPで実行する。Hostは未使用。

`tools/ReleaseInspection` は PE metadata を使用し Source constructor parameter/field と InternalsVisibleTo の有無、plugin型、注入箇所の代表的なUTF-16 user stringsを検査する。Release: hooks=False、friend=False、対象文字列=False、constructor devices/parameter。ReleaseTest: いずれもTrue。これは代表箇所の検査であり、全IL命令の解析や任意の未知テスト入口が存在しない完全な証明ではない。未署名friendの悪用可能性を実証したわけではない。

Release通常パスのStateTests、ShapeSource smoke、39 layout、DirectWrite probe、独立Direct2D 10ケースを実行。ReleaseTestでShapeLifecycleTests異常系とOutput ownershipを実行。build警告0エラー0。同一checkout上で無PDB Releaseを2回RebuildしDLL SHA256 5967aaa8fdc31fbe5ce788f75aa3c36a1b12fa8515d202e9e33284f626c90e2e で一致。別環境再現性と実ホストロードは未検証。
