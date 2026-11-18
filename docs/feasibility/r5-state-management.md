# 状態管理

従来 SaveSharedData / LoadSharedData は空で、共有 store 経由で切替前の値を復元できなかった。公式 Community NumberText / PdfPage の例に倣い、Text、Font、Mode、JustifyLast と FontSize、Width、MaxSpacing の Animation を CopyFrom で独立 snapshot に保存・復元する。新しい設定は追加せず、段落 policy は R1 固定、alignment は左固定。

SDK の public GetSharedData と constructor を使った独立試験で、2 instance / store 分離、4 setter の通知、原文と設定の復元、Animation first value の復元と変更後の分離を確認。YMM4 host の切替通知・描画更新は NOT_RUN。多点・全 animation 情報の復元は UNVERIFIED。

Animation.DeepEquals は first value が一致した場合も false を返した。原因は未特定で、全 animation の同値性を主張しない。最初のテストの失敗と obsolete setter 警告は state-tests-initial-failure.log に保全。以後 first value の観測に限定し 9 PASS、失敗 0 となった。
