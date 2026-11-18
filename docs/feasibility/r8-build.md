# Release build

SDK 10.0.404、Windows x64、Microsoft.NETCore.App/WindowsDesktop.App 10.0.15、YMM4 assembly 4.57.0.1、Plugin assembly 1.0.0.0。YMM4_DIR をローカル SDK ディレクトリに設定し Prototype、ShapePrototype、StateTests、DirectWriteProbe、RenderHarness をそれぞれ dotnet restore、dotnet build -c Release --no-restore。5件成功・警告0・エラー0。Shape target net10.0-windows、出力 ShapePrototype.dll 28672 bytes。SHA256 20583c5a49c05a5c3eeb502b97a45808402fbad09fcd0d7452dc887e4df72c70。

Source commit 6e94f0f939c6fa3c1139a4dcafd2818882667e91（R8 は package script と資料のみ）。ビルド環境への依存、SDK / host DLL version の固定、決定論的 binary 再現は未保証。個別ログは ../../artifacts/feasibility/r8/。
