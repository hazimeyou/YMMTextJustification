"""Create an internal audit archive from an explicitly selected Release DLL."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import zipfile

parser = argparse.ArgumentParser()
parser.add_argument("--dll", required=True, type=Path)
parser.add_argument("--output", required=True, type=Path)
args = parser.parse_args()
root = Path(__file__).resolve().parents[2]
files = {
    "ShapePrototype.dll": args.dll.read_bytes(),
    "README.md": (root / "README.md").read_bytes(),
    "LICENSE": (root / "LICENSE").read_bytes(),
    "THIRD_PARTY_NOTICES.md": (root / "THIRD_PARTY_NOTICES.md").read_bytes(),
}
username = os.environ.get("USERNAME", "")
if not username:
    raise SystemExit("USERNAME required for limited known-path scan")
for name, data in files.items():
    for marker in ("c:\\users\\", "/users/" + username.lower() + "/"):
        for encoding in ("utf-8", "utf-16le"):
            if marker.encode(encoding) in data.lower():
                raise SystemExit("known user path found in " + name)
args.output.mkdir(parents=True, exist_ok=False)
manifest = {name: {"size": len(data), "sha256": hashlib.sha256(data).hexdigest()} for name, data in sorted(files.items())}
(args.output / "package-manifest.json").write_text(json.dumps({"purpose": "internal-audit-only", "files": manifest}, indent=2) + "\n", encoding="utf-8")
(args.output / "SHA256SUMS.txt").write_text("".join(info["sha256"] + "  " + name + "\n" for name, info in manifest.items()), encoding="utf-8")
archive = args.output / "release-candidate.zip"
with zipfile.ZipFile(archive, "w") as z:
    for name, data in sorted(files.items()):
        info = zipfile.ZipInfo(name, (2020, 1, 1, 0, 0, 0))
        info.compress_type = zipfile.ZIP_DEFLATED
        z.writestr(info, data)
with zipfile.ZipFile(archive) as z:
    names = z.namelist()
    if len(names) != len(set(names)) or set(names) != set(files) or z.testzip() is not None:
        raise SystemExit("archive list, duplicate, or CRC mismatch")
    for name in names:
        if "/" in name or "\\" in name or name in (".", ".."):
            raise SystemExit("unsafe archive entry")
        if hashlib.sha256(z.read(name)).hexdigest() != manifest[name]["sha256"]:
            raise SystemExit("archive hash mismatch: " + name)
print("PASS internal ZIP: allowlist, uniqueness, CRC and manifest hashes")
print("Known-path scan is limited; it is not a complete privacy or secret scan.")
print("ZIP SHA256 " + hashlib.sha256(archive.read_bytes()).hexdigest())
