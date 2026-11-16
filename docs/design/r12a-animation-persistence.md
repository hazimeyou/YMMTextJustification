# R12-A Animation 保存

DLL metadata: public Animation.Values は JsonProperty、KeyFramesとLengthはJsonIgnore、AnimationType/Span/Bezierはpublic property、旧From/Toはobsoleteと表記。metadataはシリアライズ候補を示すがhost利用の証明ではない。public AnimationJsonConverter は存在するがhostがいつ適用するかは未確認。

具体型parameterにSDK公開 GetJsonText/LoadFromText を既定(null)settingsで呼び、合成の3-keyframes設定から生じた5 control valuesと直線移動modeを復元。復元直後の KeyFrames=null、Length=0。公開 SetKeyFramesとSetAnimationParametersを明示し frame 0/20/40/60/80/100/120 の値を比較、誤差1e-9以内。frame contextは同じテスト用オブジェクトを使用。自動再接続やprojectのkeyframeの永続化は未検証。先頭値例のDeepEqualsはfalse、同値性の完全証明ではない。
