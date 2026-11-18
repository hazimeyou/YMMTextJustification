# R14-A 隔離境界と方式比較

| 方式 | 現状・準備時間 | 評価 |
|---|---|---|
| A 既存Windows VM | 存在・所有者・設定を取得できず。時間未測定 | 共有フォルダー、clipboard、drive、network、復元点が確認されるまでは使用不可 |
| B 新規専用Windows VM | 現在の仮想化可否・ライセンス・GPU対応未確認。準備時間未測定 | 条件成立後の推奨候補。承認が必要で作成していない。VMだけでは隔離を証明しない |
| C 別Windows PC | 利用可能な機材未確認 | 独立可能だが共有ネットワーク・復元・所有権の確認が必要 |
| D YMMPrintTest | 既知の開発profile FullControl問題 | 使用不可。ACL変更は行わない |

VMのネットワーク、フォルダー、clipboard、drive、host integrationの境界、production profile/settings/plugin/projectへのアクセス、snapshotや証跡取り出しは全てUNVERIFIED。安全な受入環境の存在は確認できていない。別Windows PC/既存VM情報や、専用VM作成・必要な権限が別途許可された後に安全なpreflightを行う。Windows Sandboxも有効状態を確認できず、使用しない。Microsoftは Sandbox のネットワークとclipboardが既定で有効と説明しており、設定確認なしに独立とみなせない: https://learn.microsoft.com/en-us/windows/security/application-security/application-isolation/windows-sandbox/windows-sandbox-configure-using-wsb-file 。

R14-B BLOCKED: 必要な環境情報と境界を確認できない。VM作成/起動、YMM4導入・起動、既存環境設定変更に許可を与える判定ではない。R9-B NOT_READY。
