import copy
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
spec = importlib.util.spec_from_file_location('preparation', ROOT / 'tools/acceptance/r19/verify_preparation.py')
preparation = importlib.util.module_from_spec(spec)
spec.loader.exec_module(preparation)


class PreparationTests(unittest.TestCase):
    def setUp(self):
        self.plan = json.loads(preparation.PLAN.read_text(encoding='utf-8'))

    def test_committed_plan_and_inputs(self):
        preparation.validate_plan(self.plan)
        preparation.verify_inputs()

    def test_no_authorization_or_command_fields(self):
        for field, value in [('authorized', True), ('approvedRuns', 1), ('command', 'not executable')]:
            changed = copy.deepcopy(self.plan)
            changed[field] = value
            with self.subTest(field=field), self.assertRaises(ValueError):
                preparation.validate_plan(changed)

    def test_budget_evidence_and_dependency_fail_closed(self):
        for field, value in [('maxSeconds', 128), ('finalizationReserveSeconds', 0),
                             ('evidence', []), ('dependsOn', ['S17']), ('status', 'PASS')]:
            changed = copy.deepcopy(self.plan)
            changed['scenarios'][0][field] = value
            with self.subTest(field=field), self.assertRaises(ValueError):
                preparation.validate_plan(changed)

    def test_packet_tampering_and_missing_files_rejected(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            sample = root / 'synthetic-evidence.txt'
            sample.write_bytes(b'synthetic evidence; not a VM receipt')
            manifest = {'scope': 'offline-review-only', 'authorized': False,
                        'files': [{'path': sample.name, 'sha256': preparation.digest(sample)}]}
            path = root / 'manifest.json'
            path.write_text(json.dumps(manifest))
            pin = preparation.digest(path)
            preparation.verify_packet(root, pin)
            sample.write_bytes(b'tampered')
            with self.assertRaises(ValueError):
                preparation.verify_packet(root, pin)
            sample.unlink()
            with self.assertRaises(ValueError):
                preparation.verify_packet(root, pin)
            path.write_text('{}')
            with self.assertRaises(ValueError):
                preparation.verify_packet(root, pin)

    def test_unsafe_and_case_duplicate_paths_rejected(self):
        for name in ['../outside', '/absolute', 'C:/absolute', 'nested\\file']:
            with self.subTest(name=name), self.assertRaises(ValueError):
                preparation.verify_files(ROOT, [{'path': name, 'sha256': '0' * 64}])
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / 'sample.txt'
            path.write_bytes(b'synthetic')
            records = [{'path': name, 'sha256': preparation.digest(path)} for name in ('sample.txt', 'SAMPLE.txt')]
            with self.assertRaises(ValueError):
                preparation.verify_files(folder, records)


if __name__ == '__main__':
    unittest.main()
