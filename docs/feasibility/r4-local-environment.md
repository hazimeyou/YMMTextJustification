# R4 環境

R3 repository、remote なし、開始 branch codex/ymm4-text-justification-r3-isolated-acceptance、HEAD b9674ef6a783e20e4d6be8fc2582a7ca5681c3d8、clean。R4 branch codex/ymm4-text-justification-r4-local-isolation。.NET SDK 10.0.404、Windows 10.0.26300 x64、YukkuriMovieMaker assembly 4.57.0.1、Plugin assembly 1.0.0.0。

検証場所 artifacts/feasibility/r4/test-environment の app、projects、logs を空で作成した。アプリと user、プラグイン、本番 project はコピーしていない。空ディレクトリは Git には保存されない。独立レンダリングは同じ R3 harness を用い、YMM4 DLL を読み取り専用で参照する。管理者変更、ユーザー作成、VM、Sandbox は使用しない。

参照元の主な SHA256: YukkuriMovieMaker.exe 9459C62B54EAB07D320C5484A86998A5BF6387F52AE84F524F34474E28904F91、YukkuriMovieMaker.dll 20485A97F2C5717446F0834CE35131DA13BD2F2135E7F51EA63385A211CA5C2A、YukkuriMovieMaker.Plugin.dll 4B64AE98A97F8FC11C374DD3409CEF368B9B3D15059DF031DBD450C2BDEBC3C0、Vortice.Direct2D1.dll 14152902AED012AB4DA108365602F03E1A6CB3C28708917568B41BA3B1BD86D1。コピーは行っていないためコピー先との照合は該当なし。
