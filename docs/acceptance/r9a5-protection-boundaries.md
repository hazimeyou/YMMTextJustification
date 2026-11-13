# 保護境界

A02/A03 の正確な位置は本番 app 配置を基準とする候補であり、実際の host load / すべての settings を実証していない。A09 は metadata deny のユーザー報告を引き継ぐが、write/modify/delete、親 delete-child、privilege、integrity は未確認。A11 は未知。Private Recovery ZIP と設定、plugin、project への書込・ACL変更を行わず。

現在 token と YMMPrintTest token は異なる。開発 user の DACL 観察は対象 user の effective rights として扱わない。対象 user での AccessCheck も DACL 部分評価であり、share、integrity、親、race と host の実使用を別途確認する。
