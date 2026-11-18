# Git 履歴保全

開始時の到達可能履歴は11 commits、9 local branches、tags と remote refs なし。git fsck --full は dangling blob 2件を報告（8aba1b50daab371e1e0a838695d461f4caba387d と 736d8a44561d39e6767fab3aff3abfecd9ab9009）。削除しない。bundle --all の到達可能 refs と別に、この2 blob を raw bytes と object ID で保存し、git hash-object で検証する。無関係な reflog-only objects や Git LFS 実体がある場合の完全性は別途確認する。Git LFS tracked files は開始時確認でなし。

プライベート bundle は全 local branch と tags / remote refs（存在する場合）を含む。private_recovery_r8_1.py は最終 commit 後の clean HEAD を取得し、bundle verify、異なる directory への clone、refs、commit count、tree、fsck と snapshot bytes を照合する。
