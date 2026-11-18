# R9-A — PARTIAL / R9-B BLOCKED

専用標準ユーザー方式、production / test / backup の保護方針、共有境界、preflight、rollback、R9-B の手順を整理し、独立回帰と package integrity を確認。対象 user 未作成のため effective access と別 profile を検証できず、ProgramData / registry / services / process / dump 等の実際の共有影響と rollback が未確定。YMM4 process 1件を調査時に観測したため競合なしと判定できない。test user による実証なしで R9-B 起動を認めない。

R9-A では account 作成、ACL変更、管理者操作、YMM 起動、本番変更は未実施。次の操作は、別タスクで専用 standard local account の作成について明示承認を得ること。アカウント作成後も共有境界と rollback の確認が必要で、作成だけでは R9-B 起動を許可しない。
