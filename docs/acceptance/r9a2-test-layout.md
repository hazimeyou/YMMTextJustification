# 専用領域の構想

app/、app/user/plugin/、project/、input/、output/、logs/、screenshots/、evidence/、rollback/ を専用領域とする案。YMMPrintTest のアクセス権・所有者・既存 project と重複しないことを未確認のため、実体は作成していない。R9-A の現ユーザー用空レイアウトは対象 user の検証環境ではない。

別 app copy と profile 分離は候補だがコピー自体は全書込先の隔離を保証しない。利用条件・配置・host 依存を確認後に新規 path に配置する。公式 [plugin 手順](https://manjubox.net/ymm4/faq/plugin/how_to_use/) は user/plugin のサブフォルダーを案内するが、本番や既存 YMMPrint plugin へ追加しない。
