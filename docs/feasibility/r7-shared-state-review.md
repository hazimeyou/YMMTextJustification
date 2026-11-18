# Shape 状態復元の再評価

Text、Font、Mode、JustifyLast と FontSize、Width、MaxSpacing の snapshot を R5 実装により copy。R5 の instance/store 分離、10回の first value 復元、および R7 の多点値と context 再接続後の評価を確認。3 animation の同時多点、更新通知、host の自動接続、project reload は未検証。KeyFrames を無条件に複製すると host が管理する可能性のある共有 context を壊すおそれがあるため、契約がない現状では production code の変更を行わない。
