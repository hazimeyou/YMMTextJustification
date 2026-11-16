from pathlib import Path
import hashlib
import json
import os
import zipfile

root = Path("artifacts/release-audit/r13a/run-20261116")
staging = root / "staging"
allowed = {"README.md", "ShapePrototype.dll", "THIRD_PARTY_NOTICES.md"}
files = {p.name for p in staging.iterdir() if p.is_file()}
if files != allowed or any(not p.is_file() for p in staging.iterdir()):
    raise SystemExit("unexpected staging contents")
checks = {}
for name in sorted(allowed):
    data = (staging / name).read_bytes()
    username = os.environ.get("USERNAME", "")
    if not username:
        raise SystemExit("USERNAME is required for known-path scan")
    markers = (username.lower(), "c:\\users\\")
    for pattern in tuple(x.encode(encoding) for x in markers for encoding in ("utf-8", "utf-16le")):
        if pattern in data.lower():
            raise SystemExit("known user path found in " + name)
    checks[name] = {"sha256": hashlib.sha256(data).hexdigest(), "size": len(data)}
(root / "package-manifest.json").write_text(json.dumps({"purpose": "internal-audit-only", "files": checks}, indent=2) + "\n", encoding="utf-8")
(root / "SHA256SUMS.txt").write_text("".join(f"{v['sha256']}  {k}\n" for k, v in checks.items()), encoding="utf-8")
zip_path = root / "release-candidate.zip"
with zipfile.ZipFile(zip_path, "w", compression=zipfile.ZIP_DEFLATED) as z:
    for name in sorted(allowed):
        item = zipfile.ZipInfo(name, (2020, 1, 1, 0, 0, 0))
        item.compress_type = zipfile.ZIP_DEFLATED
        z.writestr(item, (staging / name).read_bytes())
with zipfile.ZipFile(zip_path) as z:
    names = z.namelist()
    if len(names) != len(set(names)) or set(names) != allowed or z.testzip() is not None:
        raise SystemExit("zip list or CRC mismatch")
    for name in names:
        if Path(name).is_absolute() or ".." in Path(name).parts or "/" in name or "\\" in name:
            raise SystemExit("unsafe archive path")
        if hashlib.sha256(z.read(name)).hexdigest() != checks[name]["sha256"]:
            raise SystemExit("zip hash mismatch: " + name)
print("PASS internal ZIP: exact allowlist, CRC, paths, SHA-256, known-path scan")
print("ZIP sha256=" + hashlib.sha256(zip_path.read_bytes()).hexdigest())
for name, info in checks.items():
    print(name, info["size"], info["sha256"])
