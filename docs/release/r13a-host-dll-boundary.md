# R13-A host DLL 境界

YukkuriMovieMaker.Plugin/Controls、Vortice.Direct2D1/DirectX/Mathematics、SharpGen.Runtime/COMはSDK側参照候補でPrivate=false。今回のRelease outputにはコピーされずinternal ZIPにも含めない。これらが実際のhostに存在・互換・解決できることは未確認。Vortice Direct2D1 file/assembly 2.1.8.0、Math file 1.4.12.16505 assembly 1.4.0.0、Plugin/Controls 1.0.0.0、SharpGen Runtime/COM 2.0.0.0。SDKフォルダーの存在確認は配布/host保証ではない。

https://github.com/manju-summoner/YukkuriMovieMaker4PluginSamples はYMMフォルダーDLLの参照例とplugin package例を公開するが、全DLLの提供・ABI互換は保証しない。第三者DLLの安易な再同梱は禁止。実ホストへのロードはNOT_RUN。
