# SharedDataStore

F01/F02 単一 instance、F03/F04 別 instance/store、F06–F08 元と復元先の文字列・先頭値の独立性は R5/R6 で PASS。F10/F11 空 store と無関係な string 項目の追加時の既定値は PASS。F14 3 animation の先頭値、F15 10回 first-value 復元は PASS（全状態ではない）。F05 同一 store の再保存、F09 復元中の通知、F12 型不一致、F13 null は NOT_RUN。共有 store の正式なデータ所有契約は未確認。

調査したキー時刻・評価長は復元 instance に付かない。R5 の CopyFrom による values/type のコピー自体と、host 所有の animation context 再接続は分けて判断する。ホストの振る舞いは YMM4 を起動しておらず NOT_RUN。
