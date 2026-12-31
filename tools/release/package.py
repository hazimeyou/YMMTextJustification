"""Build a verified .ymme candidate; historical reproduction is reserved for tests."""
import argparse
import hashlib
import json
import re
from pathlib import Path
import zipfile

if __package__:
    from .verify_package import SATELLITE, check_profile_path, package_files
else:
    from verify_package import SATELLITE, check_profile_path, package_files

p = argparse.ArgumentParser()
p.add_argument("--source-zip", type=Path)
p.add_argument("--output-dir", type=Path, required=True)
p.add_argument("--release-dll", type=Path, help="Use a newly inspected Release DLL instead of the R14-A DLL.")
p.add_argument("--readme", type=Path, help="Instructions for the newly inspected Release DLL.")
p.add_argument("--version", help="Version of a new candidate; legacy reproduction keeps its original name.")
p.add_argument("--source-head", help="Full source commit SHA for a new candidate.")
a = p.parse_args()
if a.version is not None and (a.release_dll is None or not re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+(?:-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?", a.version)):
    p.error("--version requires a new Release DLL and a valid release version")
if a.source_head is not None and (a.version is None or not re.fullmatch(r"[0-9a-f]{40}", a.source_head)):
    p.error("--source-head requires --version and a full lowercase commit SHA")
if a.version is not None and a.source_head is None:
    p.error("A versioned candidate requires --source-head")
if (a.release_dll is None) != (a.readme is None):
    p.error("--release-dll and --readme must be supplied together")
root = Path(__file__).resolve().parents[2]
sha = lambda b: hashlib.sha256(b).hexdigest()
current = a.release_dll is not None
dll_name = "YMMTextJustification.dll" if current else "ShapePrototype.dll"
package_folder = "YMMTextJustification" if current else "YMM4TextJustification"
if not current and a.source_zip is None:
    p.error("Fresh CI packaging requires --release-dll and --readme")
if a.source_zip is not None:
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
    # Historical reproduction must retain the authenticated archive's license,
    # independently of later copyright notices added to the current repository.
    if sha(data["LICENSE"]) != "29a3e0969ed420cf801ba9ed016e5a4f83193e183b7ba6c9a8f042aaed17bd48":
        raise SystemExit("LICENSE mismatch")
if current:
    # A historical source can be authenticated above, but none of its files ship with a new DLL.
    data = {name: (root / name).read_bytes() for name in ("LICENSE", "THIRD_PARTY_NOTICES.md")}
    if "Copyright (c) 2026 はじめよう".encode("utf-8") not in data["LICENSE"]:
        raise SystemExit("MIT copyright missing")
    data[dll_name] = a.release_dll.read_bytes()
    allowed = package_files(a.version)
    if SATELLITE in allowed:
        directory = a.release_dll.parent.resolve()
        satellite = directory / SATELLITE
        if not satellite.is_file() or satellite.resolve() != satellite:
            p.error(f"Expected satellite assembly beside the Release DLL: {SATELLITE}")
        data[SATELLITE] = satellite.read_bytes()
        if not data[SATELLITE]:
            p.error(f"Empty satellite assembly: {SATELLITE}")
readme = (a.readme or root / "tests/fixtures/r14c-readme.md").read_bytes().replace(b"\r\n", b"\n")
if a.version:
    # The repository overview is also used for internal packaging. Release validation requires the versioned title.
    title = readme.decode("utf-8-sig").partition("\n")[0].strip()
    overview = a.readme.resolve() == root / "README.md" and title == "# YMMTextJustification"
    if not overview and title != f"# YMMTextJustification v{a.version}":
        p.error("Package README version does not match the requested version")
# R14-C shipped with a single trailing CRLF. Keep the original archive reproducible.
data["README.md"] = readme.rstrip(b"\n") + b"\r\n" if a.readme is None else readme
for name, contents in data.items():
    check_profile_path(name, contents)
a.output_dir.mkdir(parents=True, exist_ok=False)
archive_name = "YMMTextJustification.ymme" if current else "YMM4-TextJustification.ymme"
archive = a.output_dir / archive_name
with zipfile.ZipFile(archive, "x") as z:
    for name, contents in sorted(data.items()):
        info = zipfile.ZipInfo(package_folder + "/" + name, (2020, 1, 1, 0, 0, 0))
        info.compress_type = zipfile.ZIP_DEFLATED
        z.writestr(info, contents)
with zipfile.ZipFile(archive) as z:
    names = z.namelist()
    expected = {package_folder + "/" + n for n in allowed}
    if set(names) != expected or len(names) != len(set(names)) or z.testzip() is not None:
        raise SystemExit("archive structure or CRC mismatch")
    for n in names:
        path = Path(n)
        if path.is_absolute() or ".." in path.parts or "\\" in n:
            raise SystemExit("unsafe entry")
        if z.read(n) != data[n.removeprefix(package_folder + "/")]:
            raise SystemExit("archive content mismatch: " + n)
manifest = {n: {"size": len(b), "sha256": sha(b)} for n, b in sorted(data.items())}
digest = sha(archive.read_bytes())
report = {"purpose": "initial-public-candidate-not-published" if a.version == "0.1.0" else "unverified-internal-test", "files": manifest, "ymme_sha256": digest}
if current:
    report.update({"artifact": archive_name, "packageFolder": package_folder, "assemblyName": "YMMTextJustification"})
if a.version:
    report.update({"schemaVersion": 2, "version": a.version, "sourceHead": a.source_head})
    (a.output_dir / "SHA256SUMS.txt").write_text(f"{digest}  {archive_name}\n", encoding="ascii")
(a.output_dir / "manifest.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print("PASS archive CRC, allowlist, contents, source and DLL SHA256, known profile path scan")
print("YMME_SHA256 " + digest)
