# Stage 1 スクリプト設計

tools/acceptance/r9a3 は Invoke-Preflight.ps1、config-template.json、README.md。小規模の単一スクリプトにまとめた。config に Stage 1 で得る対象 local SID と登録 profile、および A01–A12 の任意の確認済み path をユーザーが非公開で設定。テンプレートに個人 path と SID は含めない。

現在 token の SID と account name、Administrators group、elevated state、whoami の medium integrity、登録 profile と環境値の一致を判定し、失敗時は出力 directory 作成前に停止。正規コンテキストだけで LocalAppData の専用新規 run directory に JSON / summary を出力する。親の既存 reparse point は拒否するが、並行置換に対する race 防止は未実証。ACL変更・registry変更・本番書込・YMM4 起動はしない。

対象の metadata と directory enumeration を確認する限定実装で、Write/Modify/Delete の Windows AccessCheck は実装せず UNVERIFIED。誤って DENY と確定しない。未設定 path・不明エラー・アクセス拒否は保守的に分類し、file content、名前、SID、configured path を report に記録しない。ユーザー context の実行と output redaction の実証は未実施。
