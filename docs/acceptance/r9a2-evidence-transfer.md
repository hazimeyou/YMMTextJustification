# 証跡移送案

新規試験専用 output から synthetic screenshots / sanitized logs / test results / disposable project / video のみ選別。source と destination の一覧・SHA256 を記録、機密・個人情報の混入を点検し、読み取り元を変更せず新規受渡し先へコピー。crash dump は secret や本番 metadata を含み得るため内容確認と個別判断前に移送しない。

既存 YMMPrint と本番 project、private backup を共有しない。専用受渡し先の owner、双方の最小権限、ACL・親 traverse、復旧方法、実効アクセスと cleanup は未確定。既存 ACL の変更も共有先の作成も未実施。方式実証まで UNVERIFIED。
