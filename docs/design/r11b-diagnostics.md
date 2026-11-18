# R11-B 診断

既存の例外と AggregateException を使用。複合時は発生順を維持する。R11-Aは3件の入れ子 aggregate を Flatten すると復元→描画→EndDrawの順になったため、順序付き配列へ集約するよう変更。テストは例外型・fault label・HRESULT・TargetとOutput状態を記録。

内部 hookは afterBegin と before-target-restore / before-close / after-next-dispose / before-output-commit。公開設定・環境変数から利用できず、通常のホスト生成では null。after-next-dispose はDispose後の模擬throwであり、COM Disposeが失敗したとの主張ではない。診断UI・永続log基盤は追加しない。Close/EndDraw HRESULT は実エラー、それ以外の記載した故障は境界注入。
