# 専用ユーザー方式

標準ローカルユーザーと別 profile は本番設定保護の候補であり、本試験方式として必要。ただし profile/HKCU/AppData/Documents/TEMP が独立することを対象アカウントで確認するまで VERIFIED ではない。Microsoft の [local profiles](https://learn.microsoft.com/en-us/windows/win32/shell/local-user-profiles)、[registry hives](https://learn.microsoft.com/en-us/windows/win32/sysinfo/registry-hives) はユーザー別 profile / hive の仕組みを説明するが、YMM4 の全保存先を保証しない。

HKLM、ProgramData、services、GPU、共有 device、global named objects、外部 process、event log は同一マシンで共有し得る。Microsoft は [global/session kernel namespaces](https://learn.microsoft.com/en-us/windows/win32/termserv/kernel-object-namespaces) の違いを説明するが、YMM4 の実際の mutex 等は未確認。アカウントを作っても自動で完全隔離とは判定しない。
