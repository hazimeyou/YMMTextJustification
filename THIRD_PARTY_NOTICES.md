# 第三者ライセンスと依存関係

本書はYMMTextJustificationの配布物、参照ライブラリ、および開発時に参照した実装の権利表示をまとめたものです。2026年12月28日までに v0.3.1 候補 `de93fe6` のDLL、YMM4付属の通知と参照先を照合しました。

## プラグイン本体

YMMTextJustificationはMIT Licenseで提供します。著作権表示と許諾条件の全文は、同梱の[LICENSE](LICENSE)を参照してください。

- Copyright (c) 2026 はじめよう

本プラグインのMITライセンスは、YMM4本体や第三者のライブラリ、フォント、素材のライセンスを変更するものではありません。

## 配布パッケージの内容

`YMMTextJustification.ymme` には、日英表示版では次の5ファイルを収録します。

- `YMMTextJustification.dll`（日本語を内蔵）
- `en/YMMTextJustification.resources.dll`（本プラグインの英語リソース）
- `README.md`
- `LICENSE`
- `THIRD_PARTY_NOTICES.md`（本書）

YMM4本体・SDK、Vortice／SharpGenのDLL、.NETランタイム、WindowsのシステムDLL、フォント、画像、音声、テスト用実行ファイルは同梱しません。

## 日英表示のビルドツール

[YukkuriMovieMaker.Generator](https://github.com/manju-summoner/YukkuriMovieMaker.Generator/tree/3f358dd4ef27dca17f223a0f045ea40b03842081) をビルド時に使用し、生成されたローカライズ用のクラスと本プラグインの翻訳を組み込んでいます。Generator本体、MSBuildタスクおよびその依存DLLは同梱していません。[ライセンス原文](https://github.com/manju-summoner/YukkuriMovieMaker.Generator/blob/3f358dd4ef27dca17f223a0f045ea40b03842081/LICENSE.md)を以下に掲載します。

```text
MIT License

Copyright (c) 2024 manju_summoner

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## 参照DLLとライセンス

### TextWrapping

折り返しの幅基準と禁則処理は、TextWrapping 1.0.0の挙動を製作者の許可を得てYMMTextJustificationの描画処理に取り入れたものです。製作者から提供された `TextWrapping.dll` の解析と、本プラグインへの実装について許可を確認しました。DLLは参照・同梱していません。別途のライセンス条文やDLLの再配布条件は未確認です。

### YMM4と描画ライブラリ

以下はYMM4 Lite 4.58.0.0を開発参照として使用したときの一覧です。すべて `Private=false` で参照しており、プラグインには同梱しません。参照方法は[YMM4公式プラグイン開発手順](https://manjubox.net/ymm4/faq/plugin/how_to_make/)に基づきます。

|参照DLL|プロジェクト／提供元|参照版|ライセンス・利用条件|
|---|---|---|---|
|`YukkuriMovieMaker.Plugin.dll`、`YukkuriMovieMaker.Controls.dll`|YMM4／饅頭遣い|YMM4 Lite 4.58.0.0付属|YMM4提供元の利用条件。下記MITライブラリとは別扱い|
|`Vortice.Direct2D1.dll`、`Vortice.Direct3D11.dll`、`Vortice.DirectX.dll`、`Vortice.DXGI.dll`|Vortice.Windows|2.1.8-beta|MIT License。本文・著作権表示は次節|
|`Vortice.Mathematics.dll`|Vortice.Mathematics|1.4.12|MIT License。本文・著作権表示は次節|
|`SharpGen.Runtime.dll`、`SharpGen.Runtime.COM.dll`|SharpGenTools|2.0.0-beta.10|MIT License。本文・著作権表示は次節|

表の9本は製品プロジェクトで指定した開発用の参照先です。候補の製品DLLから直接参照するのは、このうち `YukkuriMovieMaker.Plugin`、`Vortice.Direct2D1`、`Vortice.DirectX`、`Vortice.Mathematics`、`SharpGen.Runtime` の5本です。ほかに .NET 標準のアセンブリを参照します。間接的に使われるライブラリをすべて列挙したものではありません。

VorticeとSharpGenの版は、参照したDLLの InformationalVersion に基づきます。Vortice.Mathematics の省略リビジョンは `407974e503`、SharpGen の2本には完全なコミットIDが記録されています。YMM4 Lite 4.58.0.0の依存関係の記録では、Vortice.Windowsの4本がプロジェクト参照、Vortice.MathematicsとSharpGenはパッケージ参照です。

YMM4本体・SDKの利用条件は[YMM4公式サイト](https://manjubox.net/ymm4/)で確認してください。本書はYMM4 DLLの再配布許諾を表明するものではありません。

現行の製品プロジェクトに直接・推移的なNuGetパッケージ依存はありません。CI用のActionや開発ツールは配布物に含めていません。

## MITライブラリの著作権表示・許諾文

以下は各固定リビジョンのライセンス原文です。DLLの同梱有無と区別し、参照ライブラリの権利表示として掲載します。

### Vortice.Windows

参照版は `2.1.8-beta` です。[YMM4作者の公開フォーク](https://github.com/manju-summoner/Vortice.Windows/blob/ccad6da0c9dd6a03e1f2547931b5fb82ef9428e5/LICENSE) のソースが、YMM4付属のデバッグ情報で照合できた290ファイルと一致しました。ビルド元を単一のコミットに特定する情報はありません。

**YMM4 Lite 4.58.0.0 付属の著作権表示**（`Resources/License/Vortice.Windows.txt`）

Copyright (c) 2019 Amer Koleci and Vortice contributors.

以下のMIT許諾文と免責条項は、上記の付属通知と公開フォークで共通です。公開フォーク側の著作権表示も原文のまま掲載します。

[上流のライセンス原文](https://github.com/amerkoleci/Vortice.Windows/blob/7adb7e8b5cfb849737a93491122cce68af35c760/LICENSE)

```text
The MIT License (MIT)

Copyright (c) Amer Koleci and Contributors

Permission is hereby granted, free of charge, to any person obtaining a
copy of this software and associated documentation files (the "Software"),
to deal in the Software without restriction, including without limitation
the rights to use, copy, modify, merge, publish, distribute, sublicense,
and/or sell copies of the Software, and to permit persons to whom the
Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in
all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL
THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER
DEALINGS IN THE SOFTWARE.
```

### Vortice.Mathematics

参照版: `1.4.12` / ソースリビジョン: `407974e50374c984916476f38a76eb406ab09bc7`。

[上流のライセンス原文](https://github.com/amerkoleci/Vortice.Mathematics/blob/407974e50374c984916476f38a76eb406ab09bc7/LICENSE)

```text
The MIT License (MIT)

Copyright (c) Amer Koleci and contributors.

Permission is hereby granted, free of charge, to any person obtaining a
copy of this software and associated documentation files (the "Software"),
to deal in the Software without restriction, including without limitation
the rights to use, copy, modify, merge, publish, distribute, sublicense,
and/or sell copies of the Software, and to permit persons to whom the
Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in
all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL
THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER
DEALINGS IN THE SOFTWARE.
```

### SharpGen.Runtime / SharpGen.Runtime.COM

参照版: `2.0.0-beta.10` / ソースリビジョン: `795f04e87a8915f56ce540214b308731c3a52e5d`。

[上流のライセンス原文](https://github.com/SharpGenTools/SharpGenTools/blob/795f04e87a8915f56ce540214b308731c3a52e5d/LICENSE.txt)

```text
MIT License

Copyright (c) 2010-2017 Alexandre Mutel, 2017 Jeremy Koritzinsky

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## .NET・Windows・フォント

- **.NET / WPF**: YMM4の動作環境にあるランタイムを利用し、本パッケージには同梱しません。公開ソースはMIT Licenseです。[.NET Runtime](https://github.com/dotnet/runtime/blob/main/LICENSE.TXT) と [WPF](https://github.com/dotnet/wpf/blob/main/LICENSE.TXT) の原文を参照してください。ランタイムに含まれる個別コンポーネントの第三者表示は提供元のものに従います。
- **Windows / DirectX**: Direct2D・DirectWrite等のWindows APIを利用します。Windows本体やSDKヘッダーは同梱しません。COM相互運用の宣言は公開APIのABIを参照しています。[win32metadataのライセンスにある注意書き](https://github.com/microsoft/win32metadata/blob/main/LICENSE)のとおり、SDKヘッダーの元のライセンスをMITへ読み替えるものではありません。
- **フォント・素材**: フォントファイルや画像・音声を同梱しません。利用者が使用するフォント・素材には、それぞれの提供元の利用条件が適用されます。

## 旧試作で参考にした実装

削除済みの図形試作では、YukkuriMovieMaker.Plugin.Communityの [NumberText](https://github.com/manju-summoner/YukkuriMovieMaker.Plugin.Community/tree/a6462c30568f333e16b770a4b56551fa3b294129/YukkuriMovieMaker.Plugin.Community/Shape/NumberText) の描画と、NumberTextおよび [PdfPage](https://github.com/manju-summoner/YukkuriMovieMaker.Plugin.Community/tree/a6462c30568f333e16b770a4b56551fa3b294129/YukkuriMovieMaker.Plugin.Community/Shape/PdfPage) の設定保存の例を参考にしました。現行の製品プロジェクトはCommunity DLLを参照していません。配布用YMMeにCommunity DLL、旧図形DLL、これらの例のソースや素材は含めていません。

- 当時の環境記録に残るfork（実際に参照した版は未確定）　[hazimeyou/YukkuriMovieMaker.Plugin.Community](https://github.com/hazimeyou/YukkuriMovieMaker.Plugin.Community/tree/dde4279e2bbaadcbe7444cd694a8c13d7bd9def0)
- 比較に使った上流の版　[manju-summoner/YukkuriMovieMaker.Plugin.CommunityのLICENSE.txt](https://github.com/manju-summoner/YukkuriMovieMaker.Plugin.Community/blob/a6462c30568f333e16b770a4b56551fa3b294129/LICENSE.txt)（GNU LGPL version 3）

上記2版のNumberText、PdfPageの各フォルダーとライセンスはそれぞれ同一です。現行の製品コードと両例を照合した範囲で、固有の処理の直接コピーは特定していません。過去の試作で参照したコードの権利は各権利者に帰属します。本プラグインのMIT LicenseはCommunityの利用条件を変更しません。
