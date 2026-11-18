# R11 リソース所有

| 対象 | 現在の実装上の寿命 | 不確実性 |
|---|---|---|
| DirectWrite factory / format | Update の using で終了時解放 | host 呼出し契約は別 |
| TextLayout | Update の finally で全件解放、TextLayout1 は using | 中途例外も finally |
| DeviceContext | host から借用、Dispose しない | 以前の Target 復元契約は未確認、現状 null を設定 |
| brush | Update の using | COM 参照の host 契約未確認 |
| command list | 次出力は失敗時 Dispose、成功時に前出力を Dispose、Source.Dispose で解放 | host が以前の Output を保持する期間は未確認 |
| harness factory、WIC bitmap、target、brush | using、反復毎に bitmap/target を再生成 | 独立 harness のみ |

BeginDraw 後、EndDraw 前の例外で EndDraw を必ず呼ぶ構造ではない。EndDraw 自体が失敗した場合は再度 EndDraw を呼ばない。ホスト共有 context の例外回復と後続再描画は未検証。成功後の Dispose 二重呼出しはコード上 output=null だが実行試験ではない。Dispose 後 Update を禁じるフラグはない。
