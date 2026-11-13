# 共有リソース

ProgramData は machine shared、Users allow ACE を観測したが effective permission と YMM4 の実利用は未確認。HKLM、services、shared temp/cache、named pipes/mutex/global objects、external helper、event logs、device、common data と machine config の実動作・書込先は UNVERIFIED。共有や書込可能性だけで実際の YMM4 書込を断定しない。Microsoft の [object namespaces](https://learn.microsoft.com/en-us/windows/win32/termserv/kernel-object-namespaces) は global/session の区別を説明するが YMM 固有の名前・競合契約は未確認。

環境調査時 YukkuriMovieMaker process 1件を観測。所有者や project 内容は取得せず既存 process を操作・終了しない。共有経路の実際の影響、変更前状態の証跡と限定 rollback が確定するまで R9-B NOT_READY。
