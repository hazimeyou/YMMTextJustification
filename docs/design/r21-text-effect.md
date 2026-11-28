# 標準テキスト向け均等配置エフェクト

これはR21時点の記録です。入れ子描画と文字情報なしの入力への追加対応は[R22修正記録](../acceptance/r22-native-text-recovery.md)を参照してください。

## 実装範囲

`TextJustificationEffect`を既存ShapePrototype.dllへ追加。既存の図形登録・計算器・保存プロパティを維持する。追加のSDK DLL参照・NuGet依存はない。配置計算は既存`Prototype.Justification.Calculate`を直接使う。

入力を公開COM APIで`ID2D1CommandList`へ照会する。1回目のStreamで字形ラン・テキストとクラスタ対応・advance・ベースラインを収集し、2回目に新command listへ描画する。glyph index、font face、em size、offset、brushを維持し、クラスタ末尾のadvanceと次ランのbaseline Xだけを調整する。glyph clusterとgrapheme双方の境界を尊重する。

元アイテムの検索や選択中アイテムの参照、非公開のcustom-valueキーの推測は行わない。対応入力なら非選択アイテムも選択状態に依存せず処理できる設計。これは実YMM4での対応入力を確認できたという意味ではない。

## 入力制限

水平LTR・通常のglyph命令と状態設定のみ対応。画像、入れ子DrawImage、幾何図形化された文字、下線、影や縁取りの別描画、クリップ、レイヤー、回転・拡大された内部行列等は元入力へフォールバックする。最大100,000文字、10,000ラン。形状を推測するピクセル分割や非公開メモリへの書き込みは行わない。

ベースラインYで行を区分し、ラン間に不明な間隔や重なりがある入力は拒否する。左揃え・文字ごとに分割OFFで実機確認すること。行ごとの元の左端を維持して拡張する。中央・右揃えの行頭の再配置、空行からの段落末尾推定は未実装。

公開DLLで`Timeline.Items`、`TextItem.Text`等の存在は確認できるが、エフェクトから所有TextItemを安定取得する入口は未確定。`ISceneInfo`はItemsを公開していない。`EffectDescription`にも所有アイテムへの直接参照はない。UI用の具体型`EditorInfo.Item`だけに依存すると、非選択状態・再読込・動画出力を保証できないため採用しなかった。必要ならこの入口の確認を別途行う。

## 所有権と失敗

- 入力画像、DeviceContext、callbackのbrushは借用。Disposeしない。
- 固定SDKのGlyphRun.__MarshalFromはfont faceをAddRefし、CommandSinkShadow.DrawGlyphRun_はDisposeしないことを読み取り専用のメタデータ／IL確認で追跡した。callbackで受け取ったGlyphRunは終了時にDisposeしてその追加参照だけを解放する。再描画用に作ったGlyphRunは同じface wrapperを一時借用し、重複Disposeしない。SDK更新時にこの責務を再確認する。
- QueryInterfaceで得たcommand list wrapper、Target／TextRenderingParams getterで得たwrapper、新規出力command listは各参照の寿命を管理する。
- callbackのcluster-mapポインターを保持しない。有効なcallback内だけで公開APIの長さ分を読み取る。テキストと数値配列だけをコピーする。
- StreamのBeginDraw/EndDraw callbackは実セッションを開始・終了しない。processorが開始した1組だけを実行する。
- EndDraw、Close、Targetと描画状態の復元後に新Outputを公開する。失敗時は旧Outputを保持し、一次例外と復元・解放例外を保持する。
- 未対応入力は旧自作出力を解放して元入力を返す。未適用状態をLabelへ表示する。失敗を適用成功へ変換しない。
- Disposeは冪等、Dispose後UpdateはObjectDisposedException。既存ShapeSourceのDispose契約は変更しない。

## 句読点・フォント・画面

`SpacingPolicy`は句読点の前後のクラスタ境界をEligibleAfter=falseにする。図形の実描画・プレビューとエフェクトのadvance配分に同じ方針を適用する。フォント本来の句読点の余白は詰めない。既存結果を維持するため新設定の既定値はfalse。

フォント変更時に図形のFontSize設定を変更する処理は存在せず、独立テストでも48のまま。エフェクト版は入力のfont faceとFontEmSizeを使用し、3フォントで入力と出力の上下ink boundsが一致した。フォントごとの自然な字面の大小は残る。実機UIでの数値変化は未再現のため解決済みとはしない。

SegmentDataのDisplay／SegmentEditor属性を外し、プロパティ・保存・内部コードは維持する。最終行の表示名を短縮し説明をDescriptionへ移す。実機UIの見た目確認は未実施。

## 契約根拠

- [Microsoft ID2D1CommandList.Stream](https://learn.microsoft.com/en-us/windows/win32/api/d2d1_1/nf-d2d1_1-id2d1commandlist-stream)
- [Microsoft ID2D1CommandSink.DrawGlyphRun](https://learn.microsoft.com/en-us/windows/win32/api/d2d1_1/nf-d2d1_1-id2d1commandsink-drawglyphrun)：glyph descriptionはoptional、DrawTextLayoutの上位の意味は完全には保持されない。
- SDK 4.57.0.1の公開メタデータと独立WARP実測。実ホスト依存事項を公開メタデータだけで確定しない。

他者のプラグインはAPI利用方法の調査資料として参照したが、パッチ・Harmony・文字取得処理や製品コードを移植していない。新しい第三者ライブラリの同梱はない。
