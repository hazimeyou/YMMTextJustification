# ロールバック設計（未実証）

試験を停止し、自分が起動した test process のみ終了。作成と hash が確認された test plugin のみ除去し、test app・test project は証跡保全後に対象の絶対 path と所有者を検証して処理。ユーザー・profile の削除や ACL 復元は別途管理者承認を得る。既存アカウントや本番 project、plugin、設定は削除しない。

共有 registry・service・ProgramData・OS ログを一括消去しない。書込が発生した資源と以前の状態を確認できなければ停止し、復旧方法を決める。現状は YMM4 未実行で、共有状態の rollback は UNVERIFIED。
