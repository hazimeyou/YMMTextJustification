# 限定 rollback

開発 task 専用の synthetic directory に新規 marker 1件を作成し、一覧が1件のみ、絶対 path と SHA256 の一致を確認後、その file のみ削除し消失を確認。対象 test user の専用領域、既存 YMMPrint、本番、共有 registry、サービスの rollback は NOT_RUN。unknown file があれば停止し、対象 user account を削除しない。ロールバックスクリプトは実装せず、専用環境の実証前に追加設計する。
