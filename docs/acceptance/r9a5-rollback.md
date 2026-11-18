# 限定 rollback

本タスクの新規 work/r9a5-rollback に synthetic marker 1件を作成し、一覧がその1件のみであること、絶対 path と SHA256 が一致することを確認してその marker のみ削除、directory は保持。開発 user の限定試験であり対象 user や共有先の rollback とは別。未知 file があれば削除しない。test app/project 等と shared registry/service の rollback は NOT_RUN。
