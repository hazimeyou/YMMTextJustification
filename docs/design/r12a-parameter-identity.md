# R12-A parameter identity

CLR public型 `JustificationShape.JustificationParameter`、ShapePrototype 1.0.0.0。プロパティと現在の合成SDK JSON名: Text/string、Font/string、FontSize/Animation、Mode/Prototype.Mode、Width/Animation、MaxSpacing/Animation、JustifyLast/bool。Mode Normal=0、LongestLine=1、FixedWidth=2。初期値・UI属性とR12からの差分はR12の設定テスト・source diffを参照。7項目すべてShape独自のSharedDataに保存し、3 AnimationをCopyFromする。DeepEqualsは個別AnimationのAPIで、parameter全体を比較した意味ではない。

実測した具体型JSONでは Modeは文字列 FixedWidth、CLR property名が含まれる。Displayの「配置基準」「指定幅」は今回の具体型JSONのキーでない。ただしhostの保存識別子・実projectの型名やdisplay利用の有無はUNKNOWN。GetJsonText<IShapeParameter>/LoadFromText<IShapeParameter>の既定条件では型情報なしで読戻し失敗。設定識別・旧project互換をこれから保証するものではない。
