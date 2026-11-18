# ロールバック案

自分が将来起動した test process のみ停止。test DLL/app/project/cache/temp/settings は専用に作成されたものだけを絶対 path・owner・hash を確認して扱う。ログ・screenshots を先に保全。YMMPrintTest 自体、既存 YMMPrint project や settings、production、private backup は削除・初期化しない。

registry や ProgramData の機械共有物を一括削除しない。差分と既存値が不明なら停止し、個別の復旧案と必要な承認を求める。専用環境はまだ作られておらず、限定的な実ファイル作成・削除の rollback 試験も NOT_RUN。
