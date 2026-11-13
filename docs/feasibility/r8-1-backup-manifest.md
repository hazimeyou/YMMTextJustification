# Manifest 契約

private ZIP は source snapshot、history bundle と dangling blob、R8 test ZIP、R8 evidence ZIP、README/RESTORE/SECURITY、manifest と SHA256SUMS を含む。manifest は相対 path・size・SHA256、source branch/HEAD、timestamp、SDK と Git version、private classification を記録。manifest 自身を循環記録せず外部 SHA256SUMS で検証。ZIP 全体の hash と検証結果は生成後の r8-1 logs に記録し、manifest の作成時点の記述と独立検証を区別する。
