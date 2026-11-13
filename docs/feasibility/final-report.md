# 最終報告 — PARTIAL
独立計算器と自動検証は動作。A の標準テキスト行単位拡張、C の YMM4 描画・reload は未実証で、実文字幅を使った完成要求は未達。B は画像入力の契約から文字配置用途に非推奨。現時点の次の候補は C（条件付き）。各根拠は他の feasibility 文書を参照。

実施: 環境・API、A/B/C の調査、計算器、テスト、計算ベンチ。未実施: 画像比較、実フォント測定、Unicode space 精度、YMM4 effect/shape の試作、YMM4 実行・保存再読込、描画性能。これらは未検証であり環境上不可能と断定しない。API 調査では通常 .NET console の WindowsBase 不足 1回、WPF ターゲット修正時の using 不足 1回を修正し成功。同一失敗の無変更再試行なし。

次: 読み取り専用の YMM4 SDK を参照する隔離 shape 試作で DirectWrite の shaped cluster metrics と行情報、段落末尾制御を実測し、実機で描画・保存再読込を検証する。同時に A の正式な text layout 拡張契約を確認して比較する。製品組込み・配布・既存プロジェクト変更は未実施。
