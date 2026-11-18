# ZIP 検証

tools/package_r8.py は作成後別領域に展開し、名前の重複、絶対 path、ドライブ区切り、逆スラッシュ、親 traversal の拒否、ファイル集合、ZIP CRC、SHA256SUMS、manifest の個別 hash / size、必須文書・DLL の存在と DLL が1件のみを確認。9ファイル、zip SHA256 b6fe6b3ef2f67c41b9891be50a892ead5ff4ff3809b9ac1d5b8a9fdaa9259d30。生成元が通常のファイルのみで、検証用フォルダーを新規作成する。symlink 等の未信頼 ZIP 一般の検証器ではない。
