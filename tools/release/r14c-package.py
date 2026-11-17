"""Build an internal .ymme candidate from the verified R14-A archive."""
import argparse
import hashlib
import json
from pathlib import Path
import zipfile

p = argparse.ArgumentParser()
p.add_argument("--source-zip", type=Path, required=True)
p.add_argument("--output-dir", type=Path, required=True)
a = p.parse_args()
root = Path(__file__).resolve().parents[2]
sha = lambda b: hashlib.sha256(b).hexdigest()
source = a.source_zip.read_bytes()
if sha(source) != "87ce3aa2d0d5488d8ce23b4b0978271d78319e512e88e95b25f381c9b362bdd4":
    raise SystemExit("R14-A source archive hash mismatch")
allowed = {"ShapePrototype.dll", "README.md", "LICENSE", "THIRD_PARTY_NOTICES.md"}
with zipfile.ZipFile(a.source_zip) as z:
    names = z.namelist()
    if len(names) != len(set(names)) or set(names) != allowed or z.testzip() is not None:
        raise SystemExit("unexpected source structure or CRC")
    data = {n: z.read(n) for n in names}
if sha(data["ShapePrototype.dll"]) != "601335d95e9079e5a4e8629981993bcd5497cd73e7d32df168b7e9ebbc32d7b1":
    raise SystemExit("R14-A DLL hash mismatch")
if data["LICENSE"] != (root / "LICENSE").read_bytes() or b"Copyright (c) 2026 hazimeyou" not in data["LICENSE"]:
    raise SystemExit("LICENSE mismatch")
data["README.md"] = (root / "docs/release/r14c-package-readme.md").read_bytes()
a.output_dir.mkdir(parents=True, exist_ok=False)
archive = a.output_dir / "YMM4-TextJustification.ymme"
with zipfile.ZipFile(archive, "x") as z:
    for name, contents in sorted(data.items()):
        info = zipfile.ZipInfo("YMM4TextJustification/" + name, (2020, 1, 1, 0, 0, 0))
        info.compress_type = zipfile.ZIP_DEFLATED
        z.writestr(info, contents)
with zipfile.ZipFile(archive) as z:
    names = z.namelist()
    expected = {"YMM4TextJustification/" + n for n in allowed}
    if set(names) != expected or len(names) != len(set(names)) or z.testzip() is not None:
        raise SystemExit("archive structure or CRC mismatch")
    for n in names:
        path = Path(n)
        if path.is_absolute() or ".." in path.parts or "\\" in n:
            raise SystemExit("unsafe entry")
        if z.read(n) != data[path.name]:
            raise SystemExit("archive content mismatch: " + n)
manifest = {n: {"size": len(b), "sha256": sha(b)} for n, b in sorted(data.items())}
(a.output_dir / "manifest.json").write_text(json.dumps({"purpose": "unverified-internal-test", "files": manifest, "ymme_sha256": sha(archive.read_bytes())}, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print("PASS archive CRC, allowlist, contents, source and DLL SHA256")
print("YMME_SHA256 " + sha(archive.read_bytes()))
