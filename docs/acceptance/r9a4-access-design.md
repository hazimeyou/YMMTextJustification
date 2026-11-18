# Windows AccessCheck 設計

R9-A3 identity guard を wrapper から再利用し、成功後だけ .NET 10 の AccessProbe を実行する。probe は GetFileSecurity で OWNER/GROUP/DACL を読み、現在 process token の impersonation token を複製して AccessCheck を実行。generic file rights は Win32 の FILE_GENERIC_* に対応する具体 mask にし、read、write、modify、delete、directory の delete-child、WRITE_DAC、WRITE_OWNER を別々にチェック。親 directory も同じ方法で観察する。path と権限の詳細な生 ACL、SID、ファイル内容は出力しない。

AccessCheck は security descriptor と token のアクセスチェックであり、mandatory integrity、share access、親による delete、全 privilege、traverse、TOCTOU、YMM4 の共有サービス経由の挙動をここでは網羅しない。したがって結果は DACL-only の bool と PARTIAL / UNVERIFIED であり最終実効アクセス判定ではない。UNC / relative / reparse 先は UNVERIFIED、取得失敗も安全側。親や対象がアクセス不可なら全体 UNVERIFIED。既存対象の変更・書込・削除はしない。参考: https://learn.microsoft.com/windows/win32/api/securitybaseapi/nf-securitybaseapi-accesscheck と https://learn.microsoft.com/en-us/windows/win32/fileio/file-security-and-access-rights 。
