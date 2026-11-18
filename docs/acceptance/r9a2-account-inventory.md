# YMMPrintTest 調査

2026-11-14 読み取り結果: YMMPrintTest は存在する enabled local user。Users へ直接所属、Administrators への直接所属なし。他の local group 23件を照会し、直接所属は1件。ネスト、ユーザー権利、トークンや実効権限まで標準ユーザーであることは UNVERIFIED。既存 user の権限・パスワード・設定は変更せず、SID の値は記録しない。

該当 SID の user profile record と directory 存在を確認、Loaded=false。quser は成功し対象の interactive session は観測されなかった（点時観測で他のログオン形式の不在は証明しない）。profile root、Desktop/Documents/AppData と ACL の読み取りは現ユーザーに拒否され、初期化内容・格納先の実状態・ログオン方式は UNVERIFIED。対象ユーザーの資格情報や token は取得していない。OS Windows 11 Pro 10.0.26300 x64、実行 token は管理者昇格なし。
