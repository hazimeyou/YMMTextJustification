# 専用領域

app/user/plugin、project、input、output、logs、evidence、rollback の候補は R9-A2 を参照。対象 user token / profile の親 owner・ACL・reparse・既存環境との非重複が未確認で、新規領域を作成しなかった。synthetic test は開発 task の work/r9a4-synthetic に限定し、専用試験 file にだけ delete deny ACE を設定した。本番・既存 profile ACL は変更していない。
