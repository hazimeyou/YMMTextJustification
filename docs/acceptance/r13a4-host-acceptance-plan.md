# R13-A4 実機受入の候補

現状 R9-B NOT_READY。既存 YMMPrintTest の開発プロファイル FullControl と既存検証データへの影響は未解決。ACL調査や変更は行わない。各方式とも YMM4 起動前にファイル、レジストリ、共有資源、プロセス、ネットワーク、ロールバックの境界を確認する。

| 方式 | 準備時間 | 安全性と再現性 | GPU/保存/出力・復元 |
|---|---|---|---|
| A 専用 Windows VM | Windows・仮想化の利用可否と承認次第。未測定 | 独立ゲストとスナップショットにより分離を設計しやすい。共有フォルダー、clipboard、network、ホスト統合を事前確認 | GPU/D3D互換性と速度は未確認。保存・再読込・動画出力はゲスト内で試す必要がある。スナップショット等で復元可能か事前に検証 |
| B 既存環境の隔離 | 条件成立まで未定 | ACL問題と共有書込・既存環境保護が未解決。コピーや環境変数だけで隔離を証明できない | GPUは使える可能性があるが起動は禁止。ロールバック未実証 |
| C 専用の独立 Windows PC | 機材・準備状況に依存 | 本番PCと別の境界を設けやすい。物理アクセス、共有フォルダーやネットワークの制御が必要 | GPUは機器に依存。専用プロジェクトで保存/出力を試験可能、OS復元方法を事前に確認 |

推奨は、ユーザーが許可し必要な Windows/仮想化環境が利用可能なら A の専用VM。現時点ではVMを作成しておらず、この機器で利用可能か、GPUが使えるか、必要権限・ライセンス・準備時間は未確認。GPUが成立しなければ C を検討。B は既知の境界未確認のため起動不可。いずれも本提案は起動の許可ではない。

受入は専用の新規projectで plugin認識、Shape追加、設定、最長/固定/段落末尾、animation、保存・再読込、preview、動画出力、rollbackを記録。依存不足、アクセス境界未確認、既存データに触れる必要がある場合は停止。情報移送は専用領域とhashを使い既存ユーザーデータを含めない。

参照: [Windows Sandbox の分離と共有設定](https://learn.microsoft.com/en-us/windows/security/application-security/application-isolation/windows-sandbox/windows-sandbox-configure-using-wsb-file)、[Hyper-V GPU partitioning prerequisites](https://learn.microsoft.com/en-us/windows-server/virtualization/hyper-v/partition-assign-vm-gpu)。Sandboxは今回使用せず、サーバー向けGPU資料は本機で動く根拠ではない。
