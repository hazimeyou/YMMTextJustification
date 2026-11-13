# 共有資源

Stage 2 NOT_RUN。ProgramData、HKLM、共有 temp、services、named pipes/mutexes/global objects、shared caches、common apps、machine config はすべて UNVERIFIED と出力する設計。YMM4 を起動しないため実際に利用／書込するか判定できない。以前の ProgramData Users ACE は target user の実効アクセスやアプリ動作の証拠ではない。再現できない情報は推測しない。
