# ZIP 検証

作成と検証は tools/private_recovery_r8_1.py による別工程。新規出力を使用し、entries、CRC、重複、相対 path、親 traversal、SHA256SUMS と manifest を検査して別ディレクトリに展開。検証結果は作成後 artifacts/feasibility/r8-1/ に保存。スクリプトは自身が作成した archive 向けであり、一般の不明 ZIP に対する完全な防御を主張しない。
