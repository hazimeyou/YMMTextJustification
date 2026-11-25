"""Offline preparation checks only. No VM, process, queue or GUI operations."""
import argparse
import hashlib
import json
from pathlib import Path, PurePosixPath
import re

ROOT = Path(__file__).resolve().parents[3]
PLAN = ROOT / 'docs/acceptance/r19/plan.json'
DATA = ROOT / 'tests/fixtures/r19'


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def validate_plan(plan):
    allowed = {'schemaVersion', 'scope', 'projectId', 'authorized', 'executionStatus', 'sourceRevision',
               'candidate', 'minimumSet', 'requestedRuns', 'approvedRuns', 'scenarios'}
    if set(plan) != allowed or plan['schemaVersion'] != 1 or plan['projectId'] != 'YMMTJ' or \
            plan['scope'] != 'YMMTJ-planning-only-not-TestLab-job' or plan['authorized'] is not False or \
            plan['approvedRuns'] != 0 or plan['executionStatus'] != 'WAITING_FOR_SHARED_VM':
        raise ValueError('This plan must remain offline and unauthorized.')
    if not re.fullmatch('[0-9a-f]{40}', plan['sourceRevision']):
        raise ValueError('Full source revision required.')
    if set(plan['candidate']) != {'ciRun', 'artifactId', 'ymmeSha256', 'dllSha256'} or any(
            not re.fullmatch('[0-9a-f]{64}', plan['candidate'][key]) for key in ('ymmeSha256', 'dllSha256')):
        raise ValueError('Candidate pins required.')
    expected_ids = [f'S{i:02d}' for i in range(1, 18)]
    if [s['id'] for s in plan['scenarios']] != expected_ids or plan['requestedRuns'] != 17:
        raise ValueError('Exactly 17 individually bounded proposed runs required.')
    fields = {'id', 'title', 'dependsOn', 'target', 'operation', 'expected', 'failure', 'evidence',
              'preconditions', 'maxSeconds', 'actionDeadlineSeconds', 'finalizationReserveSeconds',
              'retry', 'recovery', 'status'}
    prior = set()
    for scenario in plan['scenarios']:
        if set(scenario) != fields or scenario['status'] != 'NOT_RUN' or \
                not set(scenario['dependsOn']) <= prior:
            raise ValueError('Unknown scenario fields, dependency or claimed execution.')
        if any(type(scenario[key]) is not int for key in
               ('maxSeconds', 'actionDeadlineSeconds', 'finalizationReserveSeconds')) or \
                scenario['maxSeconds'] != 120 or scenario['actionDeadlineSeconds'] != 112 or \
                scenario['finalizationReserveSeconds'] != 8:
            raise ValueError('120-second deadline must reserve 8 seconds for finalization.')
        for key in ('title', 'target', 'operation', 'expected', 'failure', 'retry', 'recovery'):
            if not isinstance(scenario[key], str) or not scenario[key].strip():
                raise ValueError('Scenario description missing: ' + key)
        if not scenario['evidence'] or not scenario['preconditions']:
            raise ValueError('Evidence and preconditions required.')
        prior.add(scenario['id'])
    if not set(plan['minimumSet']) <= prior:
        raise ValueError('Unknown minimum scenario.')


def verify_files(root, records):
    root = Path(root).resolve()
    names = set()
    for record in records:
        name = record['path']
        parts = PurePosixPath(name).parts
        if not parts or PurePosixPath(name).is_absolute() or '\\' in name or ':' in name or \
                '..' in parts or name.casefold() in names or not re.fullmatch('[0-9a-f]{64}', record['sha256']):
            raise ValueError('Unsafe path, duplicate or missing hash.')
        names.add(name.casefold())
        path = root.joinpath(*parts)
        if any(p.is_symlink() or p.is_junction() for p in [path, *path.parents] if p != root.parent):
            raise ValueError('Linked path rejected.')
        if not path.resolve().is_relative_to(root) or not path.is_file() or digest(path) != record['sha256']:
            raise ValueError('Missing or changed file: ' + name)


def verify_inputs():
    manifest = json.loads((DATA / 'manifest.json').read_text(encoding='utf-8'))
    verify_files(DATA, manifest['files'])
    names = {r['path'] for r in manifest['files']}
    if {p.name for p in DATA.iterdir()} != names | {'manifest.json'}:
        raise ValueError('Unexpected input file.')
    for record in manifest['files']:
        (DATA / record['path']).read_text(encoding='utf-8')


def verify_packet(directory, expected_manifest_hash):
    directory = Path(directory)
    if digest(directory / 'manifest.json') != expected_manifest_hash:
        raise ValueError('Packet manifest changed; compare against an independent recorded digest.')
    manifest = json.loads((directory / 'manifest.json').read_text(encoding='utf-8'))
    if manifest['scope'] != 'offline-review-only' or manifest['authorized'] is not False:
        raise ValueError('Packet is not an authorization.')
    verify_files(directory, manifest['files'])
    actual = {p.relative_to(directory).as_posix() for p in directory.rglob('*') if p.is_file()}
    if actual != {r['path'] for r in manifest['files']} | {'manifest.json'}:
        raise ValueError('Unexpected packet file.')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--packet', type=Path)
    parser.add_argument('--manifest-sha256', help='Digest recorded outside the packet, e.g. reviewed request/PR.')
    args = parser.parse_args()
    validate_plan(json.loads(PLAN.read_text(encoding='utf-8')))
    verify_inputs()
    if args.packet:
        if not args.manifest_sha256:
            parser.error('--packet requires --manifest-sha256')
        verify_packet(args.packet, args.manifest_sha256)
    print('PASS offline plan, synthetic inputs and requested packet integrity; live acceptance NOT_RUN')
