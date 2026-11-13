# Manifest

試験 ZIP の manifest.json は release DLL の source commit 6e94f0f939c6fa3c1139a4dcafd2818882667e91、build timestamp、バージョン、依存、制限、ファイルの相対 path/size/SHA256 を記載。manifest 自身は自己参照しない。SHA256SUMS.txt が manifest を含む8ファイルを検証し、SUMS 自身は対象外。ZIP 全体の hash は package-verification.log に記録。絶対 path と実データは plugin ZIP へ含めない。
