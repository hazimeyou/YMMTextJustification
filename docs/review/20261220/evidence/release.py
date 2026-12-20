"""From checkout root, compare official release / CI / local validate output."""
from pathlib import Path
import hashlib, json, zipfile, re


base = Path(".ci")
name = "YMMTextJustification.ymme"
def sha(b):
    return hashlib.sha256(b).hexdigest()
def inspect(path):
    with zipfile.ZipFile(path) as z:
        assert not z.testzip()
        assert sorted(z.namelist()) == sorted("YMMTextJustification/"+x for x in
            ("LICENSE","THIRD_PARTY_NOTICES.md","README.md","YMMTextJustification.dll"))
        files={}
        for i in z.infolist():
            data=z.read(i)
            flagged = any(re.search(r"(?<![A-Za-z])[A-Za-z]:[\\/]|\\\\[^\\\s]+\\|-----BEGIN [A-Z ]*PRIVATE KEY|gh[pousr]_[\w]{20,}|github_pat_|\bAKIA[0-9A-Z]{16}",s)
                          for s in (data.decode('latin1'), data.decode('utf-16le','ignore'), data[1:].decode('utf-16le','ignore')))
            files[i.filename]=dict(sha256=sha(data),size=i.file_size,method=i.compress_type,
                crc32=f'{i.CRC:08x}',compressed=i.compress_size,time=i.date_time,scanFlag=flagged)
        return dict(sha256=sha(path.read_bytes()),files=files)
allfiles={k:inspect(base / k / ("" if k=="download" else "package")/name)
          for k in ("download","ci-tag","results")}
public=allfiles['download']
assert public==allfiles['ci-tag']
assert public['sha256']==(base/"download/SHA256SUMS.txt").read_text().split()[0]
for key, f in public['files'].items():
    assert allfiles['results']['files'][key]['sha256']==f['sha256']
if (base/"results313/package"/name).is_file():
    allfiles["results313"]=inspect(base/"results313/package"/name)
    assert public==allfiles["results313"]
print(json.dumps(allfiles,indent=2))
