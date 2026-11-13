# ローカル起動方式

| 方式 | 評価 |
|---|---|
| A 別フォルダーで通常起動 | 同一ユーザーの権限で可能性はあるが、registry、profile、外部 process、単一起動の共有が不明。コピー削除のみでは共有状態の rollback を保証できない。UNVERIFIED |
| B 公式 portable | ZIP 展開と user フォルダーの文書はあるが、全書き込み先の隔離を保証する公式起動オプションは今回確認できず。UNVERIFIED |
| C 専用 Windows ユーザー | profile 分離の可能性はあるが ProgramData、HKLM、共有資源とアクセス権は別途検証が必要。ユーザー作成・権限変更は実施せず、自動実行不可。UNVERIFIED |
| D その他の正式な隔離方式 | VM/Sandbox は今回使用しない。これ以外に要件を満たす正式方式は確認できず。UNVERIFIED |

いずれも安全な本番保護と rollback は実証されていないため、選定・起動していない。
