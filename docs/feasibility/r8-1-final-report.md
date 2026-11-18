# R8.1 報告・検証境界

R8 の trial package は本番に導入せず既存ファイルを保持する。最終 commit 後に clean HEAD から private bundle と exact source snapshot を生成し、private ZIP を構築、復元 clone と Release tests を実行する。結果と最終 HEAD の対応は生成後の artifacts/feasibility/r8-1/ に記録し、実行前の本書では成功と主張しない。

private ZIP は author と user paths を意図的に含む。限定パターン検査の成功は秘密情報の不存在を保証しない。ローカル上の暗号化なし、off-device 保管なし、YMM4 実機受入なし。bundle は reachable refs を保持し、観測された dangling blob は別途保存する。
