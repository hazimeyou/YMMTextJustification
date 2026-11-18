# R12-A 公開保存契約

判定 CONTRACT_PARTIAL。公式ShapePluginサンプルはSharedDataStoreを図形種類切替時の一時的設定引継ぎに利用する（https://github.com/manju-summoner/YukkuriMovieMaker4PluginSamples/blob/master/YMM4SamplePlugin/Shape/SampleShape/SampleShapePlugin.cs および https://github.com/manju-summoner/YukkuriMovieMaker4PluginSamples/blob/master/YMM4SamplePlugin/Shape/SampleShape/SampleShapeParameter.cs）。Community NumberTextも参照: https://github.com/manju-summoner/YukkuriMovieMaker.Plugin.Community/blob/master/YukkuriMovieMaker.Plugin.Community/Shape/NumberText/NumberTextParameter.cs 。これらはproject保存方式を規定していない。

DLL公開メタデータ（YukkuriMovieMaker.Plugin 1.0.0.0）: `YukkuriMovieMaker.Json.Json.GetJsonText<T>(T, JsonSerializerSettings)`、`LoadFromText<T>(string)`、`GetClone<T>(T)`、`Save<T>(T,string,JsonSerializerSettings)`、`Load<T>(string)` はpublic。AnimationJsonConverterもpublic。公開シグネチャの存在と独立呼出しの実績を確認したが、これらがYMM4 project保存に使われること、既定設定、型識別、バージョン互換の保証は未確認。ファイル保存APIは使用せず合成文字列のみ。

SDK公開Json APIを具体型に対し同一環境で使うと全7設定の往復を実測。`IShapeParameter` を型引数にし既定設定で保存した合成テキストは `$type` がなく、読み込みでJsonSerializationException（interfaceを生成できない）。これは特定のテスト条件の実測で、hostの設定や型識別方法とは限らない。正式project保存互換性はHOST_ONLY/UNVERIFIED。
