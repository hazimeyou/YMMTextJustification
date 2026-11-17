# R14-C YMMe形式と検証

公式 [プラグインを作成する](https://manjubox.net/ymm4/faq/plugin/how_to_make/) と [公式サンプルREADME](https://github.com/manju-summoner/YukkuriMovieMaker4PluginSamples) は、プラグインをZIP圧縮し拡張子を .ymme に変更する手順を記載。公式 [4.29.0.0更新情報](https://github.com/manju-summoner/manjubox.posts/blob/master/ymm4/release/4.29.0.0.md) にこのインストール機能の追加がある。従って単なる推測ではなく同手順に従いZIP形式で作成した。公式公開手順には必須manifestの記載がなく、独自manifestをアーカイブへ入れていない。これは全形式・全バージョンの完全な仕様の証明ではない。

独立した親ディレクトリ YMM4TextJustification/ 内に DLL、README、LICENSE、THIRD_PARTY_NOTICESを入れた。フォルダ配置と複数ファイルの実インストーラー挙動は未実測。DLLを改名せず `ShapePrototype.dll` を保持。SDK DLLを同梱せず。依存はYukkuriMovieMaker.Plugin、Vortice.Direct2D1、Vortice.Mathematics、SharpGen.Runtimeなどであり、参照環境には存在するが実ユーザー環境のホストによる解決は未検証。静的なZIP検査はYMM4認識やロード成功を意味しない。

使用DLLはR14-A内部候補ZIP SHA256 87ce3aa2d0d5488d8ce23b4b0978271d78319e512e88e95b25f381c9b362bdd4 から取得、DLL SHA256 601335d95e9079e5a4e8629981993bcd5497cd73e7d32df168b7e9ebbc32d7b1。再ビルドなし。TargetFramework net10.0-windows。LICENSE Copyright (c) 2026 hazimeyou、MIT。第三者由来とSDK条件は未確定。
