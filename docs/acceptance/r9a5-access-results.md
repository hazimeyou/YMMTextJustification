# DACL 結果

今回 target token での実測は NOT_RUN。R9-A4 の A09 probe / Get-Item / Get-Acl の UnauthorizedAccessException はユーザーから提供された観測であり、原本ファイルは workspace に見つからず独立検証していない。READ_METADATA_DENIED_OBSERVED（USER_REPORTED）、保護境界 PARTIAL、write/modify/delete UNVERIFIED とする。同じ deny を再試行しない。

R9-A4 probe の synthetic config を再実行し、read、delete deny、親 DACL、存在しない path と未設定 path の期待を確認。これは現在の開発 user token・synthetic object に限定される。
