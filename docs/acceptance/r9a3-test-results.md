# Stage 1 検証結果

T01 syntax PASS、T02 identity guard PARTIAL（wrong user のみ）、T03 wrong user PASS（報告先生成前に拒否）、T04–T08 NOT_RUN、T09 PARTIAL（wrong user による出力抑止のみ）、T10 ZIP CRC・重複・path・展開・checksums PASS。config template の JSON parse PASS。target user 側での JSON schema / redaction、欠落 profile、access denied、欠落 path、出力先の reparse / race は NOT_RUN。合成 read-only / deny / 継承 ACL / Unicode / 長い path は NOT_RUN。既存 ACL の変更なし。

R1–R7 の独立回帰は今回は NOT_RUN（preflight 準備が対象）。実ログ artifacts/acceptance/r9a3/stage1-tests.log と package-test.log。PowerShell syntax と guard の手動実行を実施したが、target token を模擬して成功扱いしていない。
