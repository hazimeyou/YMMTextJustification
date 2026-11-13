# 公開 API

YukkuriMovieMaker.Plugin assembly 1.0.0.0、YMM 4.57.0.1、SDK 10.0.404。public metadata は ../../artifacts/feasibility/r6/api.txt。Animation は CopyFrom(Animation)、DeepEquals(Animation)、SetKeyFrames(KeyFrames)、SetAnimationParameters(int,int)、GetValue(long,long,int)、Values、KeyFrames、Length、DefaultValue、MinValue、MaxValue、Loop、Span、AnimationType、Bezier を公開する。KeyFrames は Frames、Insert、SetFrame、CopyFrom 等。AnimationValue.Value は公開 set、Values 自体は ImmutableList getter。Bezier の各 control point は公開。

公開資料は CopyFrom を設定のコピー、DeepEquals を等価判定と説明するが比較対象の完全な仕様は記載していない: https://ikoma-reunion.github.io/ymm4-plugin-document/html/class_yukkuri_movie_maker_1_1_commons_1_1_animation.html 。これは非公式の API 資料。非公開実装の解析や変更は行っていない。
