# 検証

T01 Git state PASS、T02 A02/A03 実 directory と version 候補 PASS、T03 A04 actual project/A11/A12 を未確認として除外 PASS、T04 R9-A3 template JSON schemaVersion と12 IDs 検査 PASS（既存 private config は未取得）、T05 user report の否定せず引継ぎ PASS_WITH_NOTES（原本証跡未受領）。T06 synthetic AccessCheck regression PASS、T07 wrong-user guard PASS、T08 elevated guard NOT_RUN、T09 missing PASS、T10 synthetic deny PASS（DACLのみ）、T11 parent DACL PASS、T12 reparse NOT_RUN、T13 実 dedicated 領域の重複判定 NOT_RUN、T14 user間 transfer NOT_RUN、T15 synthetic marker のみ PASS、T16 R9-A4 ZIP SHA256 と全 entry 読取り PASS（当時のCRC/展開検証は R9-A4）、T17 git diff --check は commit 前に実施。

ログ ../../artifacts/acceptance/r9a5/。target user での本番 DACL、既存 YMMPrint 調査・実 evidence・共有領域は NOT_RUN。個人情報を含む raw config は Git に含めない。
