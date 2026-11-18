# R13-A Release ビルド

.NET SDK 10.0.404、net10.0-windows、Release、AnyCPU、YMM4 Lite 4.57.0.1 SDK。既存参照を使用してrestore、`dotnet build ShapePrototype/ShapePrototype.csproj -c Release -t:Rebuild --no-restore -o <独立出力先>` を2回、各0 warnings/0 errors。2回の通常DLL SHA256は D7E6938C9770C364DAE97791BC8660A5436C71F3EB46D94587DDC5564658B4CB で一致。通常DLLは個人ユーザー名を含むデバッグパスを検出、配布候補に使用しない。

`-p:DebugType=None -p:DebugSymbols=false` を追加した別の2出力のDLL SHA256は両方 8755AF97853CAE3DC9574466E13D411782ED34A735D8B467C9F4D3C149D2062D。既知user名とC:\Users文字列をASCII/UTF16で走査し不検出。限定パターン検査であり秘密情報・個人情報が絶対にない証明ではない。PDB出力なし。両者は同一マシン・checkout・SDKであり別machineの再現性ではない。パッケージDLLを独立StateTestsとShapeLifecycleTestsのコピーに差し替えて実行、両方成功。hostロードではない。
