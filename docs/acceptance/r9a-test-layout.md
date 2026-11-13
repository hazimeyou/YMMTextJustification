# テスト環境レイアウト

現 task の work/r9a-layout に空 app、projects、input、output、logs、screenshots、reports、rollback を作成。現ユーザー所有の構造見本であり test user の isolated environment ではない。YMM4、既存 user 設定、plugin、project をコピーしていない。

将来は test user の profile 下に app/ と app/user/plugin/、別 projects/input/output/logs を作成する案。実配置は公式 [plugin 手順](https://manjubox.net/ymm4/faq/plugin/how_to_use/) に照らし、正式利用条件と SDK/依存の整合を確認後に決定。バックアップを共有せず source から test ZIP を管理された専用受渡し領域に移す具体的方法は未確定。
