# 対象 user での次の手順（未実行）

R9-A4 ZIP の中身と hash を安全な場所で検証し、本人が YMMPrintTest に未昇格でログオンする。既存 config-private.json を絶対に上書きせず、本人の private directory に一意な別名でコピーし、SID / expectedProfile は保持。元 config の A09 も保持する。新しい「今回の targeted copy」だけ A02 と A03 を path-inventory の本番 INSTALL_ROOT/user/setting と INSTALL_ROOT/user/plugin に設定し、A11 と他の未確認対象は空欄。A09 は再度拒否を試す必要がないため targeted copy では空欄にし、元の private config の A09 は保持。既存対象 path に書き込まない。

実際の INSTALL_ROOT は R3 の r3-isolation.md または開発側でローカル確認した値を本人が private config に入力し、public 共有場所や chat に貼らない。対象 context で既存 YMMPrint の実際の場所を read-only metadata で確定できた場合だけ別の targeted copy の A11 に設定。未確認なら空欄。R9-A4 README の wrapper を使い、本人確認を経た DACL-only observation を取得する。移送先は未検証であり証跡を無条件に Public Documents に置かない。設定を手動で保存する場合は新規ファイルが存在しないことを確認し、自身の private profile 内だけで行う。

この操作は対象 token と security evidence を必要とし、現在の開発コンテキストでは代理実行しない。R9-B は shared writes、正確な effective access、専用環境、rollback、証跡移送の実証までは NOT_READY。
