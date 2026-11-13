# 共有資源

ProgramData、HKLM、service、shared temp/cache、named pipes/mutex/global kernel objects、外部 helper の存在と YMM4 の実利用は区別する。ProgramData の Users ACE は過去に観察、対象 user の実効権限・実際の YMM4 使用・rollback は未確認。YMM4 を起動せず、未知の共有書込が残る。YMMPrintTest の session は調査時観測、YMM4 process は同じ時点で0件（再測定必須）。安全ゲートは NOT_READY。
