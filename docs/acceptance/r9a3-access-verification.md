# 実効アクセス検証

Stage 2 NOT_RUN。YMMPrintTest の実 token がなく、production settings/project/plugin、existing YMMPrint、private backup に関する Read / Write / Modify / Delete の実効判定は全て UNVERIFIED。存在確認はアクセス拒否と不在を区別できない場合がある。

準備した script の対象 A01–A12 と path 欄は README と config template を参照。結果の PARTIAL は metadata / enumeration の限定観察であり、read contents・ACL owner・effective security access の証明ではない。ACL・対象 token・integrity・share・deny 等を網羅した OS access check は別途必要。実ファイルの変更・新規作成・削除による試験は禁止。
