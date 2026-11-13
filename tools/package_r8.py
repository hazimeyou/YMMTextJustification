from pathlib import Path
from datetime import datetime, timezone
import hashlib, json, zipfile, shutil, sys

root=Path(__file__).resolve().parent.parent
out=root/'artifacts/packages/r8'
out.mkdir(parents=True,exist_ok=True)
stage=out/'staging'
if stage.exists(): raise SystemExit('staging already exists; preserve existing files')
(stage/'plugin').mkdir(parents=True)
(stage/'docs').mkdir()
dll=root/'ShapePrototype/bin/Release/net10.0-windows/ShapePrototype.dll'
shutil.copyfile(dll,stage/'plugin/ShapePrototype.dll')
texts={
'README.md': '# UNVERIFIED TEST BUILD\n\nYMM4 HOST ACCEPTANCE NOT COMPLETED. NOT FOR PUBLIC DISTRIBUTION.\n\nShapePrototype is an isolated research prototype. Do not use this package in production. Read all documents before testing.\n',
'INSTALL.md': '# Install in a verified isolated test environment only\n\nDo not install unless filesystem, registry, user-profile, plugin, project and rollback boundaries have been verified. Use a disposable test project. Official instructions describe a subfolder under YMM4 user/plugin: https://manjubox.net/ymm4/faq/plugin/how_to_use/ . The exact isolated installation and host loading are unverified. Never overwrite an existing plugin. Record and verify the original state and the test DLL hash.\n',
'REMOVE.md': '# Removal and rollback\n\nOnly remove the exact test DLL from the verified disposable installation after closing the owned test process. Check its hash and the path before removal. Restore only from a verified test-environment snapshot. Shared host data and registry effects are unknown: stop if rollback boundaries are not established. Do not touch production files.\n',
'COMPATIBILITY.md': '# Compatibility\n\nBuilt against local YukkuriMovieMaker.Plugin assembly 1.0.0.0, YMM4 4.57.0.1 and net10.0-windows. Windows Desktop runtime and host-provided YMM4/Vortice/SharpGen dependencies are required. Runtime resolution and exact supported versions remain unverified. This package does not redistribute YMM4 or third-party DLLs.\n',
'KNOWN_ISSUES.md': '# Known issues\n\nAll items are UNVERIFIED or unsupported; planned verification R9. H=high, M=medium.\n\n| Severity | Issue and impact | Workaround | Status |\n|---|---|---|---|\n| H | Host discovery/loading and actual rendering untested | Test only in verified isolated environment | UNVERIFIED |\n| H | Project save/reload and shape switching untested | Use disposable project | UNVERIFIED |\n| H | Animation context reconnection and three-animation multikeyframe restoration untested | Compare keys and frame values after switch/reload | UNVERIFIED |\n| M | DeepEquals comparison semantics unknown | Compare measured control values and evaluations | UNVERIFIED |\n| M | Actual font fallback face unknown | Inspect on host | UNVERIFIED |\n| M | Soft wrap and Japanese line-breaking rules unsupported | Manually insert line breaks | UNSUPPORTED |\n| M | Standard text styling is not fully compatible | Treat as separate shape | UNSUPPORTED |\n| H | Video export and real-host performance untested | Verify in R9 | UNVERIFIED |\n',
}
items=['Start YMM4','Discover plugin','Load plugin','Register shape','Create shape','Enter multiline text','Longest-line mode','Fixed-width mode','Exclude paragraph final','Change font','Change font size','Edit properties','Switch shapes','Edit animation','Multiple keyframes','Reconnect animation context','Timeline preview','Save disposable project','Reload project','Compare restored rendering','Export video','Remove plugin','Rollback']
accept='# R9 acceptance checklist — all NOT_RUN\n\nPrecondition for every case: verified isolated environment, disposable project, known safe rollback and the test DLL hash. Stop on unknown writes, load errors, value/render mismatches or inability to roll back. Capture only synthetic test data and redacted logs/screenshots.\n\n'
for i,item in enumerate(items,1): accept+=f'## K{i:02d} {item}\n- Steps: {item} in the disposable test environment.\n- Expected: operation succeeds and settings/rendering remain correct.\n- Evidence: record result, version, screenshot or sanitized log as applicable.\n- Failure: exception, unexpected state or mismatch.\n- Rollback: stop testing and follow REMOVE.md; do not touch production.\n\n'
texts['ACCEPTANCE.md']=accept
for name,body in texts.items(): (stage/'docs'/name).write_text(body,encoding='utf-8')
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
files=[]
for p in sorted(stage.rglob('*')):
 if p.is_file(): files.append({'path':p.relative_to(stage).as_posix(),'size':p.stat().st_size,'sha256':digest(p),'role':'plugin' if p.suffix=='.dll' else 'documentation'})
manifest={'name':'YMM4 Text Justification R8 Test','version':'R8','type':'UNVERIFIED TEST BUILD','build_timestamp_utc':datetime.fromtimestamp(dll.stat().st_mtime,timezone.utc).isoformat(),'repository':'local independent prototype; no remote','source_commit':'6e94f0f939c6fa3c1139a4dcafd2818882667e91','target_framework':'net10.0-windows','configuration':'Release','ymm_assembly_version':'4.57.0.1','plugin_sdk_version':'1.0.0.0','files':files,'dependencies':['YukkuriMovieMaker.Plugin 1.0.0.0','Vortice.Direct2D1 2.1.8.0','Vortice.Mathematics 1.4.0.0','SharpGen.Runtime 2.0.0.0','Windows Desktop .NET 10','Direct2D/DirectWrite Windows components'],'known_limitations':['host load, rendering, persistence and animation context unverified','license and redistribution review incomplete'],'acceptance_status':'YMM4 HOST ACCEPTANCE NOT COMPLETED'}
(stage/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
paths=sorted(p for p in stage.rglob('*') if p.is_file())
(stage/'SHA256SUMS.txt').write_text(''.join(f'{digest(p)}  {p.relative_to(stage).as_posix()}\n' for p in paths),encoding='utf-8')
zip_path=out/'YMM4-TextJustification-R8-Test.zip'
if zip_path.exists(): raise SystemExit('ZIP already exists; preserve existing file')
with zipfile.ZipFile(zip_path,'x',zipfile.ZIP_DEFLATED) as z:
 for p in sorted(p for p in stage.rglob('*') if p.is_file()):z.write(p,p.relative_to(stage).as_posix())
with zipfile.ZipFile(zip_path) as z:
 names=z.namelist(); assert len(names)==len(set(names)); assert all(not n.startswith('/') and '\\' not in n and '..' not in Path(n).parts and ':' not in n for n in names)
 assert set(names)=={p.relative_to(stage).as_posix() for p in stage.rglob('*') if p.is_file()}; assert z.testzip() is None
 extract=out/'verify-test'; extract.mkdir(exist_ok=False); z.extractall(extract)
 for line in (extract/'SHA256SUMS.txt').read_text(encoding='utf-8').splitlines():
  h,n=line.split('  ',1); assert digest(extract/n)==h
 for item in manifest['files']: assert digest(extract/item['path'])==item['sha256'] and (extract/item['path']).stat().st_size==item['size']
 assert set(n for n in names if n.endswith('.dll'))=={'plugin/ShapePrototype.dll'}
 assert {'manifest.json','SHA256SUMS.txt','docs/README.md','docs/KNOWN_ISSUES.md'} <= set(names)
print('PASS ZIP extraction, paths, uniqueness, file set, checksums, manifest and DLL',len(names),'sha256',digest(zip_path),'size',zip_path.stat().st_size)
