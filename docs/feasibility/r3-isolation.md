# R3 isolation preflight — BLOCKED

The existing YMM4 installation contains `user/backup`, `cache`, `log`, `plugin`, `project`, `resources`, `setting`, and `temp`. The official [manual update instructions](https://manjubox.net/ymm4/faq/startup_trouble/manualupdate/) also identify the user folder as important for settings. This does not establish a complete list of write locations.

| Boundary | Result |
| --- | --- |
| Installation and user directories | VERIFIED, directory names only |
| Production settings, projects, plugins, caches | UNVERIFIED |
| Registry, environment, Documents and other host paths | UNVERIFIED |
| Single instance and external process dependencies | UNVERIFIED; no YMM4 process observed during inspection |
| Network, mapped folders, host integration and rollback | UNVERIFIED |
| Disposable VM / Sandbox | BLOCKED: WindowsSandbox.exe and standard VirtualBox/VMware command paths not found. Hypervisor present does not prove an available VM. |
| Windows Sandbox optional feature | BLOCKED: both feature queries requested administrator privileges. |

[Microsoft's configuration documentation](https://learn.microsoft.com/en-us/windows/security/application-security/application-isolation/windows-sandbox/windows-sandbox-configure-using-wsb-file) describes disabling networking and read-only mappings; changes to writable mappings persist on the host. Actual boundaries and availability were not verified. YMM4 was not started, and no production plugin or settings were changed.
