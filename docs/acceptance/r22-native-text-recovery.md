# R22 標準テキストの未適用修正

## 実機で確認された問題

ユーザーのスクリーンショットで、0.2.0-preview.1のエフェクトが「未適用：入れ子画像・先行エフェクト」となり、行幅が揃っていないことを確認した。文字設定はメイリオ34px、左揃え、折り返しなし、装飾なし、文字ごとに分割OFF。これは独立試験での成功とは別の、実機での未適用報告である。

R21は描画命令を直接持つcommand listのみ処理し、DrawImageを一律拒否していた。前の独立入力は標準テキストの入れ子構造を再現しておらず、不十分だった。

## 根拠と修正

固定SDKの読み取り専用メタデータ／IL確認では、TextHelper.ComposeOutputsはforeground/backgroundの出力をDrawImageで合成する。CustomTextForegroundRendererは元の文字列情報を渡さないRenderTarget.DrawGlyphRunの呼び出しを使用する。この調査で非公開状態の変更や内部クラスの実行は行っていない。

1. DrawImageの子がcommand listなら再帰的に調べる。深さ8、画像訪問4096、既存の文字数・run数制限を設け、循環も拒否する。
2. 各階層の移動・正の軸方向拡大縮小を測定に反映し、描画時は元の変換を保つ。子の透明クリアが先行する兄弟の描画を消さないようにする。
3. 元の文字列・cluster mapがない場合はfont faceの公開cmap APIを利用する。ASCII、日本語記号、かな、CJK漢字、全角文字等の範囲で確認できた字形だけを対象とする。再構成した識別文字は間隔計算用で、元の文章として保存・上書きしない。
4. ゼロadvance、変位した字形、未対応字形、異なる間隔分類に対応する曖昧な字形は推測で分割しない。入力全体を保持して未適用とする。複雑な文字体系の完全対応を意味しない。
5. 透明な境界矩形は見た目を変えないため再描画から除外する。可視の背景・下線・影・縁取りは引き続き未対応。
6. cropや特殊合成は拒否する。固定SDK callbackが未指定rectangleをゼロrectangleとして報告するケースを実測したため、入力全体が空のclipの場合は元入力を保持する。任意の複雑なクリップ構造への対応は保証しない。

描画状態、Target、借用資源、旧Outputの取り扱いを維持。callbackのGlyphRunが所有するfont face追加参照は解放する。出力字形のindex・元のfont face・FontEmSize・brushを維持し、間隔だけを変更する。

## アイテム取得について

TextItem.Text等のpublicプロパティから文字を取得することは可能。ただし「このエフェクトを持つTextItem」を選択状態に依存せず特定する入口は別の契約である。UIのinternal MainViewModelへの依存や非公開フィールドの探索を製品コードに追加していない。今回は公開描画APIだけで確認済みの失敗経路を修正した。YukkuriMovieMaker.dllの追加製品参照・同梱はない。

## 検証

ログ：`.ci/r22-validation/`。`scripts/validate.ps1 -SdkDirectory .ci/sdk/extracted -ResultsDirectory .ci/NEW_DIRECTORY -Version v0.2.0-preview.2`で再現する。

- エフェクト独立試験50項目：日本語・英数字のmetadataなし入力、入れ子・移動・正のscale、兄弟state、crop／空clip／深さ制限、不明字形の拒否を追加。
- ユーザーに近い条件：Meiryo 34px・複数行・最長行・装飾なし・透明境界矩形・空background＋foregroundを公開APIで構築し、画素が変化して均等配置されることを検証。
- 元の描画サイズ維持、ゼロ追加間隔での元画像との画素一致を検証。
- metadataあり／なし両方で100回更新のCOM参照数を測定。これは全リソースのリーク不存在の証明ではない。
- 計算器39件、既存図形・Animation・SharedDataStore・JSON・DirectWrite・Direct2D・Release/Test分離の回帰を継続する。

これらは標準テキストの入力形式を再現した独立テストである。**実YMM4のTextSourceを起動した試験ではない。** 修正版の実機適用・保存再読込・動画出力はNOT_RUNであり、候補を渡した後に確認する。影・縁取り・特殊文字の未対応を実機成功として扱わない。

## 候補

0.2.0-preview.2。状態表示は「適用済み」または「適用済み：字形ベース」。後者はcmapで確認した字形を対象にしたことを示す。「未適用」の場合は理由をそのまま報告する。既存の図形方式、句読点設定、非表示のグループ保存情報は維持する。

本番YMM4操作、プラグイン導入、既存プロジェクト変更、VM操作、ACL変更、push、タグ作成、公開は行わない。
