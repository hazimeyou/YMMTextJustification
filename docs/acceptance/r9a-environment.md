# Windows 環境 — 2026-11-14

R8.1 branch / HEAD 769eb3bef22fb3ee8aef9c0bb519535fbec01bda、開始時 clean、remote なし。Windows 11 Pro 10.0.26300 x64、実行 token は elevated administrator ではない。Git 2.55.0.windows.5、.NET SDK 10.0.404、YMM4 assembly 4.57.0.1、Plugin 1.0.0.0。ローカルアカウント8（有効4）、profile 5 を件数のみ確認。専用の検証アカウントは作成・認証していない。

YukkuriMovieMaker process 1件を観測（時点依存）。既存 process に操作・終了を行わず、どの project を使用中か取得しない。単一起動や複数 session の挙動は UNVERIFIED。インストール先 user に backup/cache/log/plugin/project/resources/setting/temp の存在を R4 と読み取り確認を根拠にする。現行 process の競合は R9-B の起動前に再確認する。
