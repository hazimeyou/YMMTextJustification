# 診断

R1 計算器は overflow、境界なし、間隔制限の診断を返すが ShapeSource は表示・保存しない。unsupported RTL や不正 cluster は例外で停止する。大量ログや原文ログは追加しない。

将来は measurement、layout、resource、render、invalid setting、unsupported text、persistence を別カテゴリにして UI に安全な説明を返し、詳細例外は任意の secret-safe metadata のみとする。text 内容は既定保存しない。host がどの例外をどう表示・復旧するかは未検証。診断 UI・structured log と resource lifecycle count は未実装。
