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
SCRIPT = ROOT / 'tools/release/package.py'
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

    def contents(self, artifact_name=None):
        manifest = json.loads((self.output / 'manifest.json').read_text())
        archive = self.output / (artifact_name or manifest.get('artifact', 'YMM4-TextJustification.ymme'))
        self.assertEqual(hashlib.sha256(archive.read_bytes()).hexdigest(), manifest['ymme_sha256'])
        with zipfile.ZipFile(archive) as z:
            self.assertIsNone(z.testzip())
            self.assertEqual(len(z.namelist()), 4)
            folder = manifest.get('packageFolder', 'YMM4TextJustification')
            self.assertEqual(set(z.namelist()), {folder + '/' + n for n in manifest['files']})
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
        self.run_package('--release-dll', dll, '--readme', ROOT / 'docs/release/v0.1.0-package-readme.md')
        data = self.contents()
        self.assertEqual(data['LICENSE'], (ROOT / 'LICENSE').read_bytes())
        self.assertEqual(data['YMMTextJustification.dll'], dll.read_bytes())
        self.assertNotIn('ShapePrototype.dll', data)
        self.run_package('--release-dll', dll, '--readme', ROOT / 'README.md', success=False)
        self.assertEqual(self.contents(), data)  # Re-running must not overwrite the candidate.

    def test_new_dll_with_legacy_source_uses_current_notices(self):
        dll = self.folder / 'release.dll'
        dll.write_bytes(b'synthetic package input')
        self.run_package('--source-zip', SOURCE, '--release-dll', dll, '--readme', ROOT / 'README.md')
        data = self.contents()
        self.assertEqual(data['LICENSE'], (ROOT / 'LICENSE').read_bytes())
        self.assertEqual(data['THIRD_PARTY_NOTICES.md'], (ROOT / 'THIRD_PARTY_NOTICES.md').read_bytes())
        self.assertEqual(data['YMMTextJustification.dll'], dll.read_bytes())
        self.assertNotIn('ShapePrototype.dll', data)

    def test_incomplete_current_arguments_rejected(self):
        self.run_package('--readme', ROOT / 'README.md', success=False)
        self.assertFalse(self.output.exists())

    def test_fixed_filename_candidate_records_version_and_commit(self):
        dll = self.folder / 'release.dll'
        dll.write_bytes(b'synthetic package input')
        head = 'a' * 40
        self.run_package('--release-dll', dll, '--readme', ROOT / 'README.md',
                         '--version', '0.1.0', '--source-head', head)
        artifact = 'YMMTextJustification.ymme'
        self.assertEqual(self.contents(artifact)['YMMTextJustification.dll'], dll.read_bytes())
        manifest = json.loads((self.output / 'manifest.json').read_text())
        self.assertEqual(manifest['version'], '0.1.0')
        self.assertEqual(manifest['artifact'], artifact)
        self.assertEqual(manifest['sourceHead'], head)
        self.assertEqual(manifest['packageFolder'], 'YMMTextJustification')
        self.assertEqual(manifest['assemblyName'], 'YMMTextJustification')
        self.assertEqual(manifest['purpose'], 'initial-public-candidate-not-published')

    def test_filename_stays_fixed_across_versions(self):
        dll = self.folder / 'release.dll'
        dll.write_bytes(b'synthetic package input')
        for version in ('0.1.0', '0.1.1', '0.2.0-preview.1'):
            with self.subTest(version=version):
                self.output = self.folder / version
                self.run_package('--release-dll', dll, '--readme', ROOT / 'README.md',
                                 '--version', version, '--source-head', 'a' * 40)
                self.contents('YMMTextJustification.ymme')
                manifest = json.loads((self.output / 'manifest.json').read_text())
                self.assertEqual(manifest['version'], version)
                self.assertEqual(manifest['artifact'], 'YMMTextJustification.ymme')

    def test_invalid_version_or_commit_rejected_before_output(self):
        dll = self.folder / 'release.dll'
        dll.write_bytes(b'synthetic package input')
        for version, head in [('../escape', 'a' * 40), ('0.1.0', 'short'), ('v0.1.0', 'a' * 40)]:
            with self.subTest(version=version, head=head):
                self.run_package('--release-dll', dll, '--readme', ROOT / 'README.md',
                                 '--version', version, '--source-head', head, success=False)
                self.assertFalse(self.output.exists())

    def test_legacy_archive_cannot_be_relabeled_as_new_release(self):
        self.run_package('--source-zip', SOURCE, '--version', '0.1.0', success=False)
        self.assertFalse(self.output.exists())

    def test_versioned_candidate_requires_source_commit(self):
        dll = self.folder / 'release.dll'
        dll.write_bytes(b'synthetic package input')
        self.run_package('--release-dll', dll, '--readme', ROOT / 'README.md',
                         '--version', '0.1.0', success=False)
        self.assertFalse(self.output.exists())


if __name__ == '__main__':
    unittest.main()
