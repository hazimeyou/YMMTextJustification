from pathlib import Path, PurePosixPath
import subprocess, zipfile, hashlib, json, os, re, shutil, datetime

root=Path(__file__).resolve().parent.parent
out=root/'artifacts/backups/r8-1'
if not out.is_dir(): raise SystemExit('Create and restrict backup directory ACL before running')
stage=out/'staging'; extracted=out/'verify-extracted'; restored=out/'verify-repository'
for path in (stage,extracted,restored,out/'YMM4-TextJustification-R8.1-PrivateRecovery.zip'):
 if path.exists(): raise SystemExit('Destination already exists; preserve existing files: '+path.name)
def git(*args, cwd=root): return subprocess.check_output(['git',*args],cwd=cwd)
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def run(*args,cwd=root): subprocess.run(args,cwd=cwd,check=True)
head=git('rev-parse','HEAD').decode().strip(); branch=git('branch','--show-current').decode().strip()
if git('status','--porcelain').strip(): raise SystemExit('Working tree must be clean')
refs=git('for-each-ref','--format=%(refname) %(objectname)','refs/heads','refs/tags','refs/remotes').decode().splitlines()
commit_count=int(git('rev-list','--all','--count'))
fsck=subprocess.run(['git','fsck','--full','--no-reflogs'],cwd=root,capture_output=True,text=True,check=True)
dangling=[]
for line in fsck.stdout.splitlines():
 parts=line.split()
 if len(parts)==3 and parts[0] in ('dangling','unreachable'):
  if parts[1]!='blob': raise SystemExit('Unsupported unreachable object type; review before backup')
  dangling.append(parts[2])
ids={x.split()[0] for x in git('rev-list','--objects','--all').decode().splitlines() if x}
ids.update(dangling)
# Scan reachable and identified dangling blobs without printing contents or matches.
patterns=[re.compile(rb'-----BEGIN (?:RSA |EC |OPENSSH )?PRIVATE KEY-----'),re.compile(rb'\bgh[pousr]_[A-Za-z0-9]{30,}\b'),re.compile(rb'\bsk-[A-Za-z0-9_-]{32,}\b'),re.compile(rb'\bAKIA[A-Z0-9]{16}\b'),re.compile(rb'(?i)(?:password|api[_-]?key|access[_-]?token)\s*[:=]\s*["\x27][^"\x27\s]{16,}["\x27]')]
import io
batch=subprocess.run(['git','cat-file','--batch'],cwd=root,input=''.join(oid+'\n' for oid in sorted(ids)).encode(),capture_output=True,check=True)
stream=io.BytesIO(batch.stdout); count=0; hits=0
for oid in sorted(ids):
 header=stream.readline().decode().split()
 if len(header)!=3: raise RuntimeError('Unable to inspect object '+oid)
 size=int(header[2]); data=stream.read(size); sep=stream.read(1)
 if len(data)!=size or sep!=b'\n': raise RuntimeError('Incomplete object read')
 if header[1]=='blob': count+=1; hits+=sum(bool(pattern.search(data)) for pattern in patterns)
if hits: raise SystemExit(f'Secret-pattern matches: {hits}. Review privately; no contents printed.')
# Also inspect the existing nested ZIP contents, not only compressed bytes.
for name in ('YMM4-TextJustification-R8-Test.zip','YMM4-TextJustification-R8-Evidence.zip'):
 with zipfile.ZipFile(root/'artifacts/packages/r8'/name) as z:
  if z.testzip(): raise SystemExit('R8 input ZIP corrupt')
  for n in z.namelist():
   if any(p.search(z.read(n)) for p in patterns): raise SystemExit('Secret-pattern match in R8 ZIP; review privately')
stage.mkdir(); (stage/'history/unreachable').mkdir(parents=True); (stage/'source').mkdir(); (stage/'packages').mkdir(); (stage/'evidence').mkdir(); (stage/'docs').mkdir()
bundle=stage/'history/repository.bundle'; run('git','bundle','create',str(bundle),'--all'); run('git','bundle','verify',str(bundle))
for oid in dangling: (stage/'history/unreachable'/f'{oid}.blob').write_bytes(git('cat-file','blob',oid))
# Preserve tracked source, projects, scripts and documentation exactly as committed, excluding generated artifacts.
paths=git('ls-tree','-r','--name-only',head).decode().splitlines(); paths=[p for p in paths if not p.startswith('artifacts/') and (p.endswith(('.cs','.csproj','.md','.py','.sln','.slnx')) or p=='.gitignore')]
with zipfile.ZipFile(stage/'source/SourceSnapshot.zip','x',zipfile.ZIP_DEFLATED) as z:
 for p in paths: z.writestr(p,git('show',head+':'+p))
for folder,name in [('packages','YMM4-TextJustification-R8-Test.zip'),('evidence','YMM4-TextJustification-R8-Evidence.zip')]: shutil.copyfile(root/'artifacts/packages/r8'/name,stage/folder/name)
(stage/'docs/README.md').write_text('# PRIVATE RECOVERY\n\nContains original Git history and personal metadata. Never publish. The ZIP is not encrypted. No off-device backup was performed. See SECURITY and RESTORE.\n',encoding='utf-8')
(stage/'docs/SECURITY.md').write_text('# Security\n\nPrivate local recovery artifact; original history contains author identifiers and user paths. Store in access-restricted storage. Encrypt using a user-managed encryption solution before moving off-device; do not record passwords in the archive or logs. Pattern scans are incomplete and do not prove absence of secrets. Do not publish or upload without user direction.\n',encoding='utf-8')
(stage/'docs/RESTORE.md').write_text('# Restore\n\n1. Verify external SHA-256 and extract to a new private directory after checking archive paths.\n2. Run git bundle verify from a Git repository, then git clone --branch '+branch+' history/repository.bundle NEW_DIRECTORY.\n3. Confirm HEAD '+head+' and branch refs. The bundle contains reachable refs; restore any listed unreachable blobs with git hash-object -w history/unreachable/<oid>.blob and confirm matching OID. These remain unreachable unless intentionally referenced.\n4. Install .NET SDK 10 and obtain compatible YMM4 plugin SDK DLLs lawfully. Set YMM4_DIR to their location; do not install the plugin in production.\n5. Run dotnet build ShapePrototype -c Release; dotnet run --project StateTests -c Release; dotnet run --project Prototype -c Release. Optional independent DirectWrite and RenderHarness require Windows graphics and SDK dependencies.\n6. This backup does not prove host loading or YMM4 project persistence. If bundle/ZIP verification or build fails, stop and preserve the archive and logs.\n',encoding='utf-8')
entries=[]
for p in sorted(x for x in stage.rglob('*') if x.is_file()): entries.append({'path':p.relative_to(stage).as_posix(),'size':p.stat().st_size,'sha256':sha(p),'purpose':p.relative_to(stage).parts[0]})
manifest={'name':'YMM4 Text Justification Private Recovery','version':'R8.1','type':'PRIVATE UNENCRYPTED','created_utc':datetime.datetime.now(datetime.timezone.utc).isoformat(),'source_repository':'local Git repository, no remote','source_branch':branch,'source_head':head,'git_version':git('--version').decode().strip(),'dotnet_sdk':subprocess.check_output(['dotnet','--version'],text=True).strip(),'privacy':'private; original author metadata and paths retained','files':entries,'secret_scan':'limited pattern scan; no guarantee','verification':'creation completed; independently verify ZIP and restoration'}
(stage/'manifest.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf-8')
(stage/'SHA256SUMS.txt').write_text(''.join(f'{sha(p)}  {p.relative_to(stage).as_posix()}\n' for p in sorted(x for x in stage.rglob('*') if x.is_file())),encoding='utf-8')
archive=out/'YMM4-TextJustification-R8.1-PrivateRecovery.zip'
with zipfile.ZipFile(archive,'x',zipfile.ZIP_DEFLATED) as z:
 for p in sorted(x for x in stage.rglob('*') if x.is_file()): z.write(p,p.relative_to(stage).as_posix())
with zipfile.ZipFile(archive) as z:
 names=z.namelist(); assert len(names)==len(set(names)) and z.testzip() is None
 assert all(not n.startswith('/') and '\\' not in n and ':' not in n and '..' not in PurePosixPath(n).parts for n in names)
 assert set(names)=={p.relative_to(stage).as_posix() for p in stage.rglob('*') if p.is_file()}
 extracted.mkdir();z.extractall(extracted)
for line in (extracted/'SHA256SUMS.txt').read_text().splitlines():
 h,p=line.split('  ',1); assert sha(extracted/p)==h
loaded=json.loads((extracted/'manifest.json').read_text())
for e in loaded['files']: assert (extracted/e['path']).stat().st_size==e['size'] and sha(extracted/e['path'])==e['sha256']
run('git','clone','--branch',branch,str(extracted/'history/repository.bundle'),str(restored))
assert git('rev-parse','HEAD',cwd=restored).decode().strip()==head
assert git('rev-parse','HEAD^{tree}',cwd=restored)==git('rev-parse','HEAD^{tree}')
run('git','fsck','--full',cwd=restored)
heads=git('bundle','list-heads',str(extracted/'history/repository.bundle')).decode().splitlines()
for ref in refs:
 name,oid=ref.split(' ',1); assert f'{oid} {name}' in heads
assert int(git('rev-list','--all','--count',cwd=restored))==commit_count
with zipfile.ZipFile(extracted/'source/SourceSnapshot.zip') as z:
 assert set(z.namelist())==set(paths) and z.testzip() is None
 for p in paths: assert z.read(p)==git('show',head+':'+p)
for oid in dangling:
 blob=extracted/'history/unreachable'/f'{oid}.blob'
 assert git('hash-object',str(blob)).decode().strip()==oid
print(f'PASS private ZIP entries={len(names)} bytes={archive.stat().st_size} sha256={sha(archive)}')
print(f'PASS source_head={head} branches_tags_remotes={len(refs)} commits={commit_count} source_files={len(paths)} unreachable_blobs={len(dangling)}')
print(f'PASS ZIP CRC, paths, checksum, manifest, clone, refs, tree, fsck, commit count, snapshot and blob OIDs; scanned_blobs={count}, pattern_matches={hits}')
