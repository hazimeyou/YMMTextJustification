# 証跡移送

Public Documents を介した開発→YMMPrintTest の R9-A3 ZIP 受渡しは user report。逆方向の synthetic file 作成・受領・hash 一致・ACL は target context がなく NOT_RUN。個人 path、SID、ACL とアクセス結果、private recovery は Public Documents に置かない。双方が合成値だけを取り扱える専用の一意な file を準備し、source/destination hash と所有者／権限を確認してから一件ずつ受渡す方法を将来検証する。既存 file を上書きせず、未確認の共有先には書かない。
