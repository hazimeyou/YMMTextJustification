# R9-A4 — PARTIAL / R9-B NOT_READY

公開 Windows AccessCheck を使う小さな DACL-only probe、R9-A3 identity guard wrapper、合成試験、ZIP を作成。合成環境で許可・delete deny・親 ACL・Unicode・missing を観察し、限定 marker rollback を試験。target token は取得せず YMMPrintTest 実行・証跡移送・本番境界・専用領域は NOT_RUN。

user 申告の R9-A3 実行成功は記録するが証跡未受領につき独立検証しない。DACL-only 結果は Windows effective access 全体ではなく、共有書込の不存在や R9-B の安全性を証明しない。YMM4、本番、既存 YMMPrint、private recovery を変更せず。次は安全な移送先を確認した上で target user が wrapper を実行し、独立した effective access と共有境界を評価する。
