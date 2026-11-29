# 第三者の権利と依存関係

プラグイン本体はMIT Licenseです。Copyright (c) 2026 hazimeyou。既存LICENSEにある同一権利者の別名表記も維持しています。この指定は第三者の権利を変更しません。

## 同梱物

YMMeの内容はYMMTextJustification.dll、README.md、LICENSE、本書のみです。YMM4本体、SDK、Vortice/SharpGenのDLL、.NETランタイム、フォント、画像、音声、テストEXEは同梱しません。第三者DLLを将来同梱する場合は、対応するライセンス本文・著作権表示等を改めて確認します。

## ホスト提供の参照DLL

固定SDKはYMM4 Lite 4.57.0.1です。公開プラグイン開発手順に従い参照し、Private=falseとしています。[公式開発手順](https://manjubox.net/ymm4/faq/plugin/how_to_make/)を参照してください。実ホストによる依存解決の最終受入は未完了です。

SDK DLLのInformationalVersionと対応する公開リビジョンのライセンスを2026-11-29に確認しました。これは宣言リビジョンの対応確認であり、第三者バイナリをソースから再現した証明ではありません。

|依存|SDK内の宣言版・リビジョン|公開ライセンス本文|
|---|---|---|
|Vortice.Windows|2.1.8-beta / 7adb7e8b5cfb849737a93491122cce68af35c760|[MIT](https://github.com/amerkoleci/Vortice.Windows/blob/7adb7e8b5cfb849737a93491122cce68af35c760/LICENSE)|
|SharpGen.Runtime / Runtime.COM|2.0.0-beta.10 / 795f04e87a8915f56ce540214b308731c3a52e5d|[MIT](https://github.com/SharpGenTools/SharpGenTools/blob/795f04e87a8915f56ce540214b308731c3a52e5d/LICENSE.txt)|
|Vortice.Mathematics|1.4.12 / 407974e503|[MIT](https://github.com/amerkoleci/Vortice.Mathematics/blob/407974e503/LICENSE)|

## Community参照の経緯と残件

NumberTextの公開実装を参考にした経緯があります。ユーザー指定によりCommunityはユーザーの開発資産として扱いますが、forkの所有は元の著作権やライセンスを消しません。

R1の参照forkはhazimeyou/YukkuriMovieMaker.Plugin.Communityのdde4279e2bbaadcbe7444cd694a8c13d7bd9def0です。公開上流の固定版[LICENSE](https://github.com/manju-summoner/YukkuriMovieMaker.Plugin.Community/blob/a6462c30568f333e16b770a4b56551fa3b294129/LICENSE.txt)はLGPL-3.0です。R13-A2/A3およびR20の比較で、API利用の定型以外の比較対象の範囲で特徴的な実装部分の直接コピーは特定していません。ただし、独立した法的審査や、全コードの由来を確定するものではありません。

参考にした範囲と独自実装の由来は公開前の確認事項として残します。実質的なコードの取り込みが確認された場合は、その範囲のライセンス義務・権利処理を確認するまで公開を停止します。プラグイン全体がLGPLであるとも、第三者義務が一切ないとも断定しません。
