"""Check a validation package against its local Git commit, without rebuilding or extracting files."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import zipfile

ROOT = Path(__file__).resolve().parents[2]
PRODUCT = 'YMMTextJustification'
ARTIFACT = PRODUCT + '.ymme'
FILES = {PRODUCT + '.dll', 'README.md', 'LICENSE', 'THIRD_PARTY_NOTICES.md'}


def check_document(content, head, path, title=None):
    # Git stores LF. Windows checkouts can have CRLF, and the packager normalizes the README.
    original = subprocess.check_output(['git', '-C', ROOT, 'cat-file', 'blob', f'{head}:{path}'],
                                       env={**os.environ, 'GIT_NO_LAZY_FETCH': '1'})
    if title and content.decode('utf-8-sig').partition('\n')[0].strip() != title:
        raise SystemExit(f'Wrong version heading: {path}')
    if content.replace(b'\r\n', b'\n') != original.replace(b'\r\n', b'\n'):
        raise SystemExit(f'Document differs from source commit: {path}')


def verify(directory, version, head):
    if not re.fullmatch(r'[0-9a-f]{40}', head) or not re.fullmatch(
            r'[0-9]+\.[0-9]+\.[0-9]+(?:-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?', version):
        raise SystemExit('Expected a version and a full source commit')
    manifest = json.loads((directory / 'manifest.json').read_bytes())
    expected = dict(schemaVersion=2, artifact=ARTIFACT, version=version, sourceHead=head,
                    packageFolder=PRODUCT, assemblyName=PRODUCT)
    for key, value in expected.items():
        if manifest.get(key) != value:
            raise SystemExit(f'Package manifest mismatch: {key}')
    archive = directory / ARTIFACT
    digest = hashlib.sha256(archive.read_bytes()).hexdigest()
    sums = (directory / 'SHA256SUMS.txt').read_text(encoding='utf-8-sig').splitlines()
    if manifest['ymme_sha256'] != digest or sums != [f'{digest}  {ARTIFACT}']:
        raise SystemExit('YMMe SHA-256 mismatch between archive, manifest and SHA256SUMS.txt')
    prefix = f'docs/release/v{version}'
    check_document((directory / 'RELEASE-NOTES.md').read_bytes(), head,
                   prefix + '-release-notes.md', f'# {PRODUCT} {version}')
    with zipfile.ZipFile(archive) as z:
        names = z.namelist()
        if (len(names) != len(FILES) or set(names) != {PRODUCT + '/' + n for n in FILES}
                or set(manifest['files']) != FILES):
            raise SystemExit('Unexpected package files')
        for name in names:
            key = Path(name).name
            content = z.read(name)  # Includes CRC verification.
            if manifest['files'][key] != dict(size=len(content), sha256=hashlib.sha256(content).hexdigest()):
                raise SystemExit(f'Package file SHA-256 or size mismatch: {key}')
            if key == 'README.md':
                check_document(content, head, prefix + '-package-readme.md', f'# {PRODUCT} v{version}')
            elif key in ('LICENSE', 'THIRD_PARTY_NOTICES.md'):
                check_document(content, head, key)
    return digest


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('directory', type=Path)
    parser.add_argument('--version', required=True)
    parser.add_argument('--source-head', required=True)
    args = parser.parse_args()
    try:
        print(verify(args.directory, args.version, args.source_head))
    except (OSError, KeyError, ValueError, zipfile.BadZipFile, subprocess.CalledProcessError) as exc:
        parser.exit(1, f'Package verification failed: {exc}\n')
