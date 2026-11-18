# 専用ユーザーの準備案（未実行）

新規 standard local account、Administrators へ追加しない。管理者による明示承認と管理者操作が必要。新規 user の profile/HKCU/AppData/Documents/TEMP、グループ、test 領域と本番・backup への effective access を実ログオン下で確認。ユーザーのパスワードは管理者または本人が Windows の安全な対話式 UI で設定し、スクリプト・コマンド履歴・ログへ含めない。作成・実ログオン・環境検証はいずれも R9-A では禁止し未実行。

正式利用条件を確認した別の YMM4 と synthetic test project を test profile に用意。必要に応じた ACL 変更や削除は、別途対象・差分・rollback を提示し追加の明示承認を得る。既存アカウントの権限を変更しない。
