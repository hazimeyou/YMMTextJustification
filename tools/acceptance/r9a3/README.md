# R9-A3 — read-only preflight

This package does not launch YMM4, install a plugin, change accounts, ACLs, registry or services. It does not perform write/modify/delete access checks. Effective access and R9-B safety remain UNVERIFIED.

1. On the development account, use Windows account/profile tools to determine the SID and registered profile path for the existing local account YMMPrintTest. Do not share credentials. Prepare a private local copy of config-template.json and replace expectedSid and expectedProfile with those observed values. Populate A01–A12 only with explicitly verified paths. Empty paths stay UNVERIFIED. Protect this configuration because it contains personal paths and a SID; do not commit it or send it to others.
2. Transfer the ZIP and private configuration using a method that does not alter existing ACLs or expose production data. No transfer location has yet been verified; stop if it cannot be done safely. Verify SHA256SUMS after extraction. Do not transfer the private recovery ZIP.
3. Sign in interactively as YMMPrintTest without elevation. Never send a password to Codex. In that user's PowerShell, review the script and configuration, then run: `& .\Invoke-Preflight.ps1 -ConfigPath <private-config-path>`. Do not bypass execution policy; if local policy prevents execution, stop.
4. The script refuses nonmatching SID/account, admin membership, non-medium integrity, or profile mismatch before producing reports. Reports are created only in a fresh directory under that user's LocalAppData/YMMJustificationPreflight. Review the path shown on screen and inspect/redact reports before transfer. Names, raw group list, SID and configured paths are not written to report files.
5. Return the six report files through a separately verified transfer route. Current route is UNVERIFIED. Stage 2 cannot prove write/delete/modify rights, YMM4 shared resource behavior or rollback. R9-B remains NOT_READY pending independent access and isolation verification.

Target map: A01 installation, A02 settings, A03 plugin, A04 production project, A05 cache, A06 Documents, A07 AppData, A08 LocalAppData, A09 private recovery backup, A10 development repository, A11 existing YMMPrint environment, A12 dedicated acceptance folder. Do not configure unverified paths as facts. Do not read project or backup contents.

JSON schemaVersion 1: timestampUtc and checks array with id, status, evidenceType, method, timestampUtc and limitations; identity.json additionally contains redacted identity guard facts and authentication type. Each report is partial evidence. No claim that ACL enumeration establishes effective permissions is made.

Development account commands to inspect locally (do not paste their output into chat):

```powershell
$testUser = Get-LocalUser -Name 'YMMPrintTest'
$testUser.SID.Value
(Get-CimInstance Win32_UserProfile | Where-Object SID -eq $testUser.SID.Value).LocalPath
```

Use these values for expectedSid / expectedProfile in the private config copy. Check paths locally against R9-A2 documentation; placeholders must be replaced before execution. The template is deliberately not preconfigured. A01–A12 may remain blank; the script will report UNVERIFIED. It does not print configured target paths into evidence. A read-only or access-denied observation does not prove that writing is impossible. The current script does not implement Windows AccessCheck, ACL owner assessment, identity group enumeration in reports, or a verified evidence transfer route.
