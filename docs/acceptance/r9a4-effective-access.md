# 実効アクセス

YMMPrintTest の対話ログオンと R9-A3 実行成功はユーザー申告として受領したが、R9-A3 の証跡6件は本タスクの workspace に提供されていない。本 task の現在 token は YMMPrintTest ではなく、対象 session は観測された。別セッションから token を取得せず、proxy / runas / elevation はしない。

A01–A12 の Read/Write/Modify/Delete/DeleteChild/ChangePermissions/TakeOwnership の対象 user 実測は NOT_RUN。R9-A3 wrapper 成功後にのみ probe が実行され、DACL-only 値を dacl-access.json に保存する。ユーザー context の実行・結果受領はまだない。試験を本番領域の変更で行わない。
