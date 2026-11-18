# YMMPrintTest 実行への引き継ぎ

ZIP README の手順で開発側で expected SID / profile を取得し、非公開 config をローカルで設定する。専用の安全な転送先と ACL は未決定であり、YMMPrintTest に本人が対話ログオン後、既存 execution policy を変更せず script を実行する。パスワードや SID をチャットに送らない。実行されれば6つの report は target user の LocalAppData 配下に生成する。

報告を受領する前に transfer method と権限を検証し、個人情報を確認し必要最小限に編集する。Stage 2 未実施では取り込む結果はない。R9-B は effective access、shared resource、host dependencies、rollback 等が独立に検証されるまで NOT_READY。
