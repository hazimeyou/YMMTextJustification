# R9 handoff

試験 ZIP の docs/ACCEPTANCE.md に K01〜K23。すべて NOT_RUN。検証前提は隔離された非本番 YMM4、test DLL の hash、使い捨て project、書込・registry・profile・rollback 境界の確認。未知の書込先、DLL/依存の不足、実行例外、描画・保存値の不一致、rollback 未確定は停止。VMなしの方針を維持し、隔離が確認できない場合は YMM4 を起動しない。導入・削除手順は host 実行済み手順ではない。

試験順: plugin の発見/登録、multiline と mode、font・spacing、Shape 切替、3 animation の多点と context 再接続、preview、保存・再読込、再描画、video export、test DLL の削除と rollback。個人情報を含まない synthetic data のみを使用する。
