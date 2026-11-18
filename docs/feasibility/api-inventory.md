# 公開 API インベントリ
実アセンブリの public 型・宣言メンバーをリフレクションで列挙した結果は ../../artifacts/feasibility/api-signatures.txt。実行可能な契約であることやサポート方針は public であるだけでは保証されない。継承メンバーの一覧は含まない。

| Assembly/version | namespace/type | public signature / 用途 | 判定・根拠 |
|---|---|---|---|
| YukkuriMovieMaker 4.57.0.1 | YukkuriMovieMaker.Project.Items.TextItem | string Text {get;set;}, string Font {get;set;}, Animation FontSize {get;}, Animation LetterSpacing2 {get;} | 内容・フォント等は公開。対象 item の取得・編集の正式な拡張契約は未検証 |
| 同上 | 同上 | WordWrap WordWrap {get;set;}, Animation MaxWidth {get;}, BasePoint BasePoint {get;set;}, Decorations, Style, IsTrimEndSpace | 折返し設定・装飾は公開。BasePoint の配置意味や soft wrap 行情報は未検証 |
| Plugin 1.0.0.0 | YukkuriMovieMaker.Player.Video.IVideoEffectProcessor | void SetInput(ID2D1Image), DrawDescription Update(EffectDescription), void ClearInput() | 入力は画像。文字情報や座標はこの宣言にない。追加コンテキストは未検証 |
| Plugin 1.0.0.0 | YukkuriMovieMaker.Player.Video.EffectDescription | DrawDescription, InputIndex/Count, GroupIndex/Count, GetCustomValue<T>(string), TryGetCustomValue<T>(out T,string) | 時間等は基底型。custom value の内容は未調査 |
| Plugin 1.0.0.0 | YukkuriMovieMaker.Plugin.Shape.IShapePlugin | IShapeParameter CreateShapeParameter(SharedDataStore) | 図形作成の公開拡張点 |
| Plugin 1.0.0.0 | YukkuriMovieMaker.Plugin.Shape.IShapeParameter | IShapeSource CreateShapeSource(IGraphicsDevicesAndContext) | 描画 source 作成 |
| Plugin 1.0.0.0 | YukkuriMovieMaker.Player.Video.IShapeSource | void Update(TimelineItemSourceDescription) | 描画更新。継承インターフェースは一覧外 |
| Plugin 1.0.0.0 | YukkuriMovieMaker.Player.Video.TimelineItemSourceDescription | FrameTime ItemPosition, ItemDuration; int Layer; float RenderScale | 時間・スケール情報 |

サンプル: https://github.com/manju-summoner/YukkuriMovieMaker4PluginSamples 、既存 Community の Shape/NumberText/NumberTextSource.cs は DirectWrite CreateTextLayout、Metrics.Width、DrawTextLayout の実装例。API シグネチャの完全性・全拡張点の網羅は未確認。
