from pathlib import Path
import hashlib
import sys

if len(sys.argv) != 3:
    raise SystemExit('Usage: python compare_renders.py BASELINE_DIR CURRENT_DIR')
baseline, current = map(Path, sys.argv[1:])
old = {p.name: p for p in baseline.glob('*.png')}
new = {p.name: p for p in current.glob('*.png')}
if not old or old.keys() != new.keys():
    raise SystemExit('FAIL image sets differ or are empty')
failed = 0
for name in sorted(old):
    same = hashlib.sha256(old[name].read_bytes()).digest() == hashlib.sha256(new[name].read_bytes()).digest()
    print(('PASS' if same else 'FAIL') + ' byte-identical ' + name)
    failed += not same
print(f'TOTAL {len(old)-failed} passed {failed} failed')
raise SystemExit(1 if failed else 0)
