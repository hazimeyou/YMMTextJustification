# 共有資源

ProgramData、HKLM、services、shared temp/cache、named pipes/mutex/global objects、machine config、helper process は YMM4 の実利用と rollback が UNVERIFIED。OS AccessCheck の DACL-only 結果だけで共有書込の不存在を証明しない。YMMPrintTest session の存在を観測したが本番との競合評価・YMM4 起動は NOT_RUN。
