# R8 最終報告 — PARTIAL

R7 の clean HEAD から R8 branch を作成。Release build と R1–R7 独立回帰、Shape public 型反射、試験 plugin ZIP の manifest/hash・展開検証を実施。YMM4 host load、描画、保存、復元、video export は NOT_RUN。第三者と試作の再配布条件、native / transitive closure は UNVERIFIED。

元 Git 履歴には作者情報と user path が含まれ、個人情報を含めない ZIP に完全履歴を同梱できない。既存履歴はそのまま維持し、個人情報を除いたソース ZIP と履歴検証を分離。完全な履歴を含むユーザー向け source backup は未達。Evidence ZIP ではログのローカルユーザー名を除去する。全成果物は試験用で公開配布しない。

次: 原本履歴に個人情報を含めたまま適切な保管先へ保全できる条件を確定し、R9 の隔離済み YMM4 host で依存・load・描画・animation・保存再読込を検証する。R9 の checklist は試験 ZIP docs/ACCEPTANCE.md。
