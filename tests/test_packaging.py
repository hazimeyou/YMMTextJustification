import hashlib
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
import zipfile
import zlib

ROOT = Path(__file__).resolve().parents[1]
SCRIPT = ROOT / 'tools/release/r14c-package.py'
SOURCE = ROOT / 'tests/fixtures/r14a-source.zip'


class PackagingTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.folder = Path(self.temp.name)
        self.output = self.folder / 'candidate'

    def run_package(self, *args, success=True):
        result = subprocess.run([sys.executable, str(SCRIPT), '--output-dir', str(self.output), *map(str, args)],
                                capture_output=True, text=True)
        self.assertEqual(result.returncode == 0, success, result.stdout + result.stderr)
        return result

    def contents(self):
        archive = self.output / 'YMM4-TextJustification.ymme'
        manifest = json.loads((self.output / 'manifest.json').read_text())
        self.assertEqual(hashlib.sha256(archive.read_bytes()).hexdigest(), manifest['ymme_sha256'])
        with zipfile.ZipFile(archive) as z:
            self.assertIsNone(z.testzip())
            self.assertEqual(len(z.namelist()), 4)
            self.assertEqual(set(z.namelist()), {'YMM4TextJustification/' + n for n in manifest['files']})
            data = {Path(n).name: z.read(n) for n in z.namelist()}
        for name, value in data.items():
            self.assertEqual(hashlib.sha256(value).hexdigest(), manifest['files'][name]['sha256'])
        return data

    def test_historical_license_and_original_archive_reproduction(self):
        self.run_package('--source-zip', SOURCE)
        with zipfile.ZipFile(SOURCE) as z:
            old_license = z.read('LICENSE')
        self.assertNotEqual(old_license, (ROOT / 'LICENSE').read_bytes())
        self.assertEqual(self.contents()['LICENSE'], old_license)
        # Authenticate every original entry; DEFLATE bytes can differ across Python/zlib versions.
        expected = json.loads((ROOT / 'tests/fixtures/r14c-content-sha256.json').read_text())
        with zipfile.ZipFile(self.output / 'YMM4-TextJustification.ymme') as z:
            self.assertEqual({n: hashlib.sha256(z.read(n)).hexdigest() for n in z.namelist()}, expected)
            print('Historical ZIP metadata:', [(i.filename, i.compress_size, i.flag_bits, i.create_system,
                                                i.create_version, i.extract_version) for i in z.infolist()])
        print('Compression runtime:', sys.version.split()[0], zlib.ZLIB_RUNTIME_VERSION)

    def test_modified_license_and_extra_file_rejected(self):
        for name, extra in [('bad-license', False), ('extra-file', True)]:
            with self.subTest(name=name):
                bad = self.folder / (name + '.zip')
                with zipfile.ZipFile(SOURCE) as old, zipfile.ZipFile(bad, 'w') as new:
                    for entry in old.namelist():
                        new.writestr(entry, b'invalid license' if entry == 'LICENSE' and not extra else old.read(entry))
                    if extra:
                        new.writestr('../extra.dll', b'not a DLL')
                result = self.run_package('--source-zip', bad, success=False)
                self.assertIn('source archive hash mismatch', result.stderr)
                self.assertFalse(self.output.exists())

    def test_corrupt_archive_hash_rejected(self):
        bad = self.folder / 'broken.zip'
        bad.write_bytes(b'not a ZIP')
        self.run_package('--source-zip', bad, success=False)
        self.assertFalse(self.output.exists())

    def test_current_candidate_uses_current_license(self):
        # Synthetic bytes test packaging only; actual Release inspection is a separate CI step.
        dll = self.folder / 'release.dll'
        dll.write_bytes(b'synthetic package input')
        self.run_package('--release-dll', dll, '--readme', ROOT / 'docs/release/r15-advanced-layout.md')
        data = self.contents()
        self.assertEqual(data['LICENSE'], (ROOT / 'LICENSE').read_bytes())
        self.assertEqual(data['ShapePrototype.dll'], dll.read_bytes())
        self.run_package('--release-dll', dll, '--readme', ROOT / 'README.md', success=False)
        self.assertEqual(self.contents(), data)  # Re-running must not overwrite the candidate.

    def test_new_dll_with_legacy_source_uses_current_notices(self):
        dll = self.folder / 'release.dll'
        dll.write_bytes(b'synthetic package input')
        self.run_package('--source-zip', SOURCE, '--release-dll', dll, '--readme', ROOT / 'README.md')
        data = self.contents()
        self.assertEqual(data['LICENSE'], (ROOT / 'LICENSE').read_bytes())
        self.assertEqual(data['THIRD_PARTY_NOTICES.md'], (ROOT / 'THIRD_PARTY_NOTICES.md').read_bytes())

    def test_incomplete_current_arguments_rejected(self):
        self.run_package('--readme', ROOT / 'README.md', success=False)
        self.assertFalse(self.output.exists())


if __name__ == '__main__':
    unittest.main()
