import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch
import zipfile
import zlib

ROOT = Path(__file__).resolve().parents[1]
SCRIPT = ROOT / 'tools/release/package.py'
SOURCE = ROOT / 'tests/fixtures/r14a-source.zip'
SATELLITE = 'en/YMMTextJustification.resources.dll'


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

    def contents(self, artifact_name=None, expected_count=4):
        manifest = json.loads((self.output / 'manifest.json').read_text())
        archive = self.output / (artifact_name or manifest.get('artifact', 'YMM4-TextJustification.ymme'))
        self.assertEqual(hashlib.sha256(archive.read_bytes()).hexdigest(), manifest['ymme_sha256'])
        with zipfile.ZipFile(archive) as z:
            self.assertIsNone(z.testzip())
            self.assertEqual(len(z.namelist()), expected_count)
            folder = manifest.get('packageFolder', 'YMM4TextJustification')
            self.assertEqual(set(z.namelist()), {folder + '/' + n for n in manifest['files']})
            data = {n.removeprefix(folder + '/'): z.read(n) for n in z.namelist()}
        for name, value in data.items():
            self.assertEqual(hashlib.sha256(value).hexdigest(), manifest['files'][name]['sha256'])
            self.assertEqual(len(value), manifest['files'][name]['size'])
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

    def package_release(self, readme_version='0.3.1', success=True, head='a' * 40, readme=None):
        dll = self.folder / 'release.dll'
        dll.write_bytes(b'synthetic package input')
        readme = readme or ROOT / f'docs/release/v{readme_version}-package-readme.md'
        return self.run_package('--release-dll', dll, '--readme', readme, '--version', '0.3.1',
                                '--source-head', head, success=success)

    def test_older_package_readme_rejected_before_output(self):
        result = self.package_release('0.3.0', success=False)
        self.assertIn('Package README version', result.stderr)
        self.assertFalse(self.output.exists())

    def test_satellite_required_only_for_versioned_localized_builds(self):
        dll = self.folder / 'release.dll'
        dll.write_bytes(b'synthetic package input')
        args = ('--release-dll', dll, '--readme', ROOT / 'README.md')
        satellite = self.folder / SATELLITE
        satellite.parent.mkdir()
        for version, content, reason in [
            ('0.3.2-localization.1', None, 'Expected satellite'),
            ('0.3.2', b'', 'Empty satellite'),
            ('0.3.10', 'C:\\Users\\example'.encode('utf-16le'), 'known profile path'),
        ]:
            with self.subTest(version=version):
                if content is not None:
                    satellite.write_bytes(content)
                result = self.run_package(*args, '--version', version, '--source-head', 'a' * 40, success=False)
                self.assertIn(reason, result.stderr)
                self.assertFalse(self.output.exists())
        for version in ('0.3.1', None):
            self.output = self.folder / (version or 'unversioned')
            self.run_package(*args, *(('--version', version, '--source-head', 'a' * 40) if version else ()))
            self.assertNotIn(SATELLITE, self.contents())

    def test_localized_archive_uses_relative_satellite_path_and_verifies_digest(self):
        with patch.object(sys, 'path', [str(ROOT), *sys.path]):
            from tools.release import verify_package
        version, head = '0.3.2-localization.1', 'a' * 40
        dll = self.folder / 'release.dll'
        dll.write_bytes(b'synthetic package input')
        satellite = self.folder / SATELLITE
        satellite.parent.mkdir()
        satellite.write_bytes(b'synthetic English resource')
        (satellite.parent / 'extra.dll').write_bytes(b'unrelated')
        self.run_package('--release-dll', dll, '--readme', ROOT / 'README.md',
                         '--version', version, '--source-head', head)
        self.assertEqual(self.contents(expected_count=5)[SATELLITE], satellite.read_bytes())
        (self.output / 'RELEASE-NOTES.md').write_bytes(b'synthetic notes')
        path = self.output / 'manifest.json'
        manifest = json.loads(path.read_bytes())
        # Synthetic preview has no source commit. Git document checks are exercised separately.
        with patch.object(verify_package, 'check_document'):
            self.assertEqual(verify_package.verify(self.output, version, head), manifest['ymme_sha256'])
            manifest['files'][SATELLITE]['sha256'] = '0' * 64
            path.write_text(json.dumps(manifest), encoding='utf-8')
            with self.assertRaisesRegex(SystemExit, 'Package file SHA-256 or size mismatch: en/'):
                verify_package.verify(self.output, version, head)
            manifest['files'][Path(SATELLITE).name] = manifest['files'].pop(SATELLITE)
            path.write_text(json.dumps(manifest), encoding='utf-8')
            with self.assertRaisesRegex(SystemExit, 'Unexpected package files'):
                verify_package.verify(self.output, version, head)

    def test_release_docs_and_checksum_match_archive(self):
        self.package_release()
        data = self.contents()
        readme = ROOT / 'docs/release/v0.3.1-package-readme.md'
        self.assertEqual(data['README.md'], readme.read_bytes().replace(b'\r\n', b'\n'))
        for name in ('LICENSE', 'THIRD_PARTY_NOTICES.md'):
            self.assertEqual(data[name], (ROOT / name).read_bytes())
        artifact = self.output / 'YMMTextJustification.ymme'
        digest = hashlib.sha256(artifact.read_bytes()).hexdigest()
        self.assertEqual((self.output / 'SHA256SUMS.txt').read_text('ascii'), f'{digest}  {artifact.name}\n')

    @unittest.skipUnless(shutil.which('pwsh'), 'PowerShell release workflow requires pwsh')
    def test_validate_checks_docs_and_preserves_existing_logs_before_build(self):
        scripts = self.folder / 'scripts'
        docs = self.folder / 'docs/release'
        scripts.mkdir()
        docs.mkdir(parents=True)
        shutil.copyfile(ROOT / 'scripts/validate.ps1', scripts / 'validate.ps1')
        notes = 'v0.3.1-release-notes.md'
        shutil.copyfile(ROOT / 'docs/release' / notes, docs / notes)
        readme = docs / 'v0.3.1-package-readme.md'
        readme.write_text('# YMMTextJustification v0.3.0\n', encoding='utf-8')
        cmd = ['pwsh', '-NoProfile', '-File', scripts / 'validate.ps1', '-Version', 'v0.3.1',
               '-SdkDirectory', self.folder, '-ResultsDirectory', self.output]
        result = subprocess.run(cmd, cwd=self.folder, capture_output=True)
        self.assertNotEqual(result.returncode, 0)
        self.assertIn(b'Package README version', result.stderr)
        self.assertFalse(self.output.exists())
        shutil.copyfile(ROOT / 'docs/release' / readme.name, readme)
        (self.folder / 'YukkuriMovieMaker.Plugin.dll').touch()
        self.output.mkdir()
        log = self.output / 'test-results.json'
        log.write_bytes(b'previous results')
        result = subprocess.run(cmd, cwd=self.folder, capture_output=True)
        self.assertNotEqual(result.returncode, 0)
        self.assertIn(b'Results directory already exists', result.stderr)
        self.assertEqual(list(self.output.iterdir()), [log])
        self.assertEqual(log.read_bytes(), b'previous results')

    @unittest.skipUnless(shutil.which('pwsh'), 'PowerShell release workflow requires pwsh')
    def test_localized_build_cannot_replace_v031(self):
        (self.folder / 'YukkuriMovieMaker.Plugin.dll').touch()
        result = subprocess.run(['pwsh', '-NoProfile', '-File', ROOT / 'scripts/validate.ps1',
                                 '-Version', 'v0.3.1', '-SdkDirectory', self.folder,
                                 '-ResultsDirectory', self.output], cwd=self.folder, capture_output=True)
        self.assertNotEqual(result.returncode, 0)
        self.assertIn(b'Localized builds require version', result.stderr)
        self.assertFalse(self.output.exists())

    def prepare_release_check(self, extra_readme=b''):
        head = subprocess.check_output(['git', '-C', ROOT, 'rev-parse', 'HEAD'], text=True).strip()

        def document(name):
            return subprocess.check_output(['git', '-C', ROOT, 'show', f'{head}:docs/release/v0.3.1-{name}.md'])

        readme = self.folder / 'original.md'
        readme.write_bytes(document('package-readme') + extra_readme)
        self.package_release(head=head, readme=readme)
        (self.output / 'RELEASE-NOTES.md').write_bytes(document('release-notes'))
        return [sys.executable, ROOT / 'tools/release/verify_package.py', self.output,
                '--version', '0.3.1', '--source-head', head]

    def test_consistent_archive_hashes_do_not_mask_wrong_readme_body(self):
        cmd = self.prepare_release_check(extra_readme=b'Other candidate, same version\n')
        self.contents()
        result = subprocess.run(cmd, capture_output=True)
        self.assertNotEqual(result.returncode, 0)
        self.assertIn(b'Document differs from source commit: docs/release/v0.3.1-package-readme.md', result.stderr)

    def test_read_only_release_check_detects_mixed_files(self):
        cmd = self.prepare_release_check()
        notes = self.output / 'RELEASE-NOTES.md'
        original = {p: p.read_bytes() for p in self.output.iterdir()}
        result = subprocess.run(cmd, capture_output=True)
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertEqual(result.stdout.strip(), original[self.output / 'SHA256SUMS.txt'].split()[0])
        self.assertEqual({p: p.read_bytes() for p in self.output.iterdir()}, original)
        manifest = self.output / 'manifest.json'
        stale = json.loads(original[manifest])
        stale['files']['THIRD_PARTY_NOTICES.md']['sha256'] = '0' * 64
        sums = self.output / 'SHA256SUMS.txt'
        for path, content, reason in [
            (sums, original[sums].replace(b'.ymme', b'-other.ymme'), b'YMMe SHA-256'),
            (manifest, json.dumps(stale).encode(), b'Package file SHA-256'),
            (manifest, original[manifest].replace(cmd[-1].encode(), b'0' * 40), b'sourceHead'),
            (notes, b'# YMMTextJustification 0.3.0\n', b'Wrong version heading'),
            (notes, original[notes] + b'other candidate', b'Document differs'),
            (self.output / 'YMMTextJustification.ymme', b'wrong archive', b'YMMe SHA-256'),
        ]:
            with self.subTest(file=path.name):
                path.write_bytes(content)
                result = subprocess.run(cmd, capture_output=True)
                self.assertNotEqual(result.returncode, 0)
                self.assertIn(reason, result.stderr)
                self.assertEqual(path.read_bytes(), content)
                path.write_bytes(original[path])


if __name__ == '__main__':
    unittest.main()
