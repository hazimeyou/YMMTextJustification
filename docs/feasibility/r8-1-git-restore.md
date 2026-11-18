# Git 復元

展開した repository.bundle から別 directory に branch 指定 clone。元 HEAD、tree、branch/tag/remote refs（bundle list-heads）、全到達 commit count、git fsck を確認。dangling blobs は別に保存し hash-object で ID を検証。git hash-object -w で物理 object を戻せるが、参照先は自動的に作らない。結果は作成後の log に記録。YMM4 を起動しない。
