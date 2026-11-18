# R14-A 実行環境（読み取り専用）

2026-11-17、Windows 11 Pro 10.0.26300 64bit、.NET SDK 10.0.404、net10.0-windows。CPU Intel i7-12700F、16論理processor、物理memory 68,523,835,392 bytes、C:空き 59,408,855,040 bytes。GPU NVIDIA GeForce RTX 2060 と Parsec Virtual Display Adapter。AdapterRAMはWMI表示値の限界があるためVRAM容量として確定しない。

Win32_ComputerSystem.HypervisorPresent=True、Win32_Processor.VirtualizationFirmwareEnabled=False の報告。両値は取得元やハイパーバイザー状態に左右され、VM利用可否の確定根拠ではない。Get-VM/Hyper-V PowerShell moduleは利用可能一覧に見つからず、vmmsサービス照会はサービスなし、Hyper-V CIM root/virtualization/v2 は invalid namespace。オンラインのHyper-VとSandbox optional feature状態照会はいずれも管理者権限が必要とのエラー。昇格しない。既存VM一覧、状態、OS、復元点は UNVERIFIED（VMなしと断定しない）。

VBoxManageとvmrunはPATHと代表既定パスで検出せず、WindowsSandbox.exeも代表パスで検出せず。別場所の製品・VMの不存在を意味しない。ネットワーク/共有フォルダー/clipboard/ホスト連携/guest OS/GPU/ディスク/YMM4/.NET10は対象VMを特定できず未検証。別Windows PCの存在も未確認。YMMPrintTestの既知ACL問題は再調査せず。VM・Sandbox・YMM4は起動しない。
