# 第三者ライセンスと依存関係

本書はYMMTextJustificationの配布物、参照ライブラリ、および開発時に参照した実装の権利表示をまとめたものです。確認日: 2026年11月30日。

## プラグイン本体

YMMTextJustificationはMIT Licenseで提供します。著作権表示と許諾条件の全文は、同梱の[LICENSE](LICENSE)を参照してください。

- Copyright (c) 2026 はじめよう

本プラグインのMITライセンスは、YMM4本体や第三者のライブラリ、フォント、素材のライセンスを変更するものではありません。

## 配布パッケージの内容

`YMMTextJustification.ymme` には、次の4ファイルを収録します。

- `YMMTextJustification.dll`
- `README.md`
- `LICENSE`
- `THIRD_PARTY_NOTICES.md`（本書）

YMM4本体・SDK、Vortice／SharpGenのDLL、.NETランタイム、WindowsのシステムDLL、フォント、画像、音声、テスト用実行ファイルは同梱しません。

## 参照DLLとライセンス

### TextWrapping

折り返しの幅基準と禁則処理は、TextWrapping 1.0.0の挙動を製作者の許可を得てYMMTextJustificationの描画処理に取り入れたものです。配布パッケージに `TextWrapping.dll` は含まれません。

### YMM4と描画ライブラリ

以下はYMM4 Lite 4.58.0.0を開発参照として使用したときの一覧です。すべて `Private=false` で参照しており、プラグインには同梱しません。参照方法は[YMM4公式プラグイン開発手順](https://manjubox.net/ymm4/faq/plugin/how_to_make/)に基づきます。

|参照DLL|プロジェクト／提供元|参照版|ライセンス・利用条件|
|---|---|---|---|
|`YukkuriMovieMaker.Plugin.dll`、`YukkuriMovieMaker.Controls.dll`|YMM4／饅頭遣い|YMM4 Lite 4.58.0.0付属|YMM4提供元の利用条件。下記MITライブラリとは別扱い|
|`Vortice.Direct2D1.dll`、`Vortice.Direct3D11.dll`、`Vortice.DirectX.dll`、`Vortice.DXGI.dll`|Vortice.Windows|2.1.8-beta|MIT License。本文・著作権表示は次節|
|`Vortice.Mathematics.dll`|Vortice.Mathematics|1.4.12|MIT License。本文・著作権表示は次節|
|`SharpGen.Runtime.dll`、`SharpGen.Runtime.COM.dll`|SharpGenTools|2.0.0-beta.10|MIT License。本文・著作権表示は次節|

参照版はSDK付属DLLのInformationalVersionを基にしています。VorticeとSharpGenは、そこに記録されたソースリビジョンのライセンス本文を照合しました。Vortice.Mathematicsの省略リビジョン `407974e503` は完全SHAへ解決しています。SDK付属バイナリを上流ソースから再現したという意味ではありません。

YMM4本体・SDKの利用条件は[YMM4公式サイト](https://manjubox.net/ymm4/)で確認してください。本書はYMM4 DLLの再配布許諾を表明するものではありません。

現行の製品プロジェクトに直接・推移的なNuGetパッケージ依存はありません。この一覧は製品DLLの参照を対象とし、CI用Actionや開発ツールを配布ライブラリとして扱うものではありません。

## MITライブラリの著作権表示・許諾文

以下は各固定リビジョンのライセンス原文です。DLLの同梱有無と区別し、参照ライブラリの権利表示として掲載します。

### Vortice.Windows

参照版: `2.1.8-beta` / ソースリビジョン: `7adb7e8b5cfb849737a93491122cce68af35c760`。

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

削除済みの図形試作では、YukkuriMovieMaker.Plugin.CommunityのNumberText実装を参考にした経緯があります。現行の製品プロジェクトはCommunity DLLを参照・同梱していませんが、図形方式の削除によって過去のコードの由来や第三者の権利が変わることはありません。

- 参照したfork: [hazimeyou/YukkuriMovieMaker.Plugin.Community](https://github.com/hazimeyou/YukkuriMovieMaker.Plugin.Community/tree/dde4279e2bbaadcbe7444cd694a8c13d7bd9def0)
- 上流の確認対象: [manju-summoner/YukkuriMovieMaker.Plugin.CommunityのLICENSE.txt](https://github.com/manju-summoner/YukkuriMovieMaker.Plugin.Community/blob/a6462c30568f333e16b770a4b56551fa3b294129/LICENSE.txt)（GNU LGPL version 3）

過去の比較調査では、API利用の定型以外の比較対象範囲で、特徴的な実装部分の直接コピーは特定していません。ただし、全コードの由来確認や法的審査が完了したという意味ではありません。実質的な取り込みが確認された場合は、その範囲の表示・ソース提供等の義務を確認する必要があります。この確認事項は一般公開前の残件です。
