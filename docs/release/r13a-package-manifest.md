# R13-A 内部 package manifest

内部監査のみ・正式配布禁止。`artifacts/release-audit/r13a/run-20261116/staging/` のallowlist:

| ファイル | size | SHA-256 |
|---|---:|---|
| ShapePrototype.dll | 31232 | 8755af97853cae3dc9574466e13d411782ed34a735d8b467c9f4d3c149d2062d |
| README.md | 1440 | 206baec2efe3bf2613669bb15ba68daf80bb0de4024cfe74927dce46cedcae9b |
| THIRD_PARTY_NOTICES.md | 430 | 9814aa7fda5b39672b369fd5785ecb882721d5a81f9bbfc4431578b908c4f91f |

ZIP SHA256 712adbb8bb55dff437b32e266d4bea2b0db6b54f21cfb8fdc280f95a6e9c3b90。stagingファイルを個別に指定し、CRC・重複・path traversal・絶対path・抽出後hashを検査。YMM SDK DLL、PDB、テストEXE、画像、font、実project/settings、logsは含めない。プラグイン本体LICENSEなし、依存runtime保証も未確認。releaseとしての完全性はBLOCKED。DLLにはinternal test hook/friend attributeが残る（security report参照）。
