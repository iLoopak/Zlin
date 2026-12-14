"""Positive and negative controls for the same validator used by Actions."""
import json
from pathlib import Path
import tempfile
import unittest

import check as gate


class ArchitectureTest(unittest.TestCase):
    def setUp(self):
        fixture = tempfile.TemporaryDirectory()
        self.addCleanup(fixture.cleanup)
        self.root = Path(fixture.name)
        self.git('init', '-q')
        self.git('config', 'user.name', 'Architecture Test')
        self.git('config', 'user.email', 'architecture-test@example.invalid')
        self.git('config', 'commit.gpgsign', 'false')
        self.asset = gate.ASSETS + '/Scripts/TestCase.cs'
        self.meta = self.asset + '.meta'
        self.record = gate.MANIFESTS + '/test-case.json'
        self.survey = 'Data/Survey/Test.md'
        self.hook_host = gate.HOOK_HOSTS[0]
        self.hook_source = '// ARCHITECTURE:BEGIN test-hook\nInstallModel();\n// ARCHITECTURE:END test-hook\n'
        self.meta_source = 'fileFormatVersion: 2\nguid: ' + 'a' * 32 + '\n'
        self.put(self.survey, 'Fixture proof.\n')
        self.put(self.asset, 'class TestCase {}\n')
        self.put(self.meta, self.meta_source)
        self.put(self.hook_host, 'RegisterRoads();\n' + self.hook_source)
        self.put(gate.HOOK_HOSTS[1], 'Legacy factory bay.\n')
        self.data = {
            'schema': 1, 'revision': 1, 'id': 'test-case', 'title': 'Fixture',
            'scope': 'A test building.', 'era': 'Contemporary.', 'interpretation': 'Own geometry.',
            'parcel': {'osm_way': 123, 'survey': self.survey, 'anchor': 'North bay.', 'preserves': 'All routes.'},
            'sources': {role: [{'url': 'https://example.org/ref', 'use': 'Reference.'}] for role in gate.ROLES},
            'triangles': {'near': 32, 'far': 12, 'why': 'Two meshes.'},
            'files': {path: gate.file_digest(self.root / path) for path in (self.asset, self.meta)},
            'hooks': gate.section_hashes(self.root),
            'proof': [{'kind': 'unity', 'status': 'pending', 'label': 'Native test pending.', 'record': self.survey}],
        }
        self.data['sources']['footprint'][0]['url'] = 'https://www.openstreetmap.org/way/123'
        self.write()
        self.git('add', '--all')
        self.git('commit', '-qm', 'Fixture baseline')

    def git(self, *args):
        return gate.git(self.root, *args)

    def put(self, name, data):
        path = self.root / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(data.encode('utf-8'))

    def write(self):
        self.put(self.record, json.dumps(self.data))

    def fails(self, message, base=None):
        with self.assertRaisesRegex(gate.Invalid, message):
            gate.validate_registry(self.root, base)

    def test_baseline_and_unrelated_traffic_or_map_changes(self):
        self.assertEqual(gate.validate_registry(self.root, 'HEAD'), (1, 2, 1))
        self.put(gate.ASSETS + '/Scripts/AnotherCar.cs', 'class Car {}\n')
        self.put(gate.ASSETS + '/Resources/Map.bytes', 'test case, not architecture art')
        self.put(self.hook_host, 'RegisterOtherRoads();\n' + self.hook_source)
        self.git('add', '--all')
        self.assertEqual(gate.validate_registry(self.root, 'HEAD'), (1, 2, 1))

    def test_bad_json(self):
        self.put(self.record, '{oops')
        self.fails('Expecting property name')

    def test_duplicate_json_key(self):
        self.put(self.record, '{"schema": 1, "schema": 2}')
        self.fails('duplicate JSON key')

    def test_missing_manifest(self):
        (self.root / self.record).unlink()
        self.fails('no architecture manifests')

    def test_missing_source_role(self):
        del self.data['sources']['current']
        self.write()
        self.fails('expected design/current/footprint/grade')

    def test_footprint_identifies_wrong_building(self):
        self.data['sources']['footprint'][0]['url'] = 'https://www.openstreetmap.org/way/456'
        self.write()
        self.fails('source must identify the recorded OSM way')

    def test_unsafe_path_and_symlink(self):
        self.data['parcel']['survey'] = 'Data/../../etc/passwd'
        self.write()
        self.fails('unsafe path')
        self.data['parcel']['survey'] = 'Data/link.md'
        (self.root / 'Data/link.md').symlink_to(self.root / self.survey)
        self.write()
        self.fails('symlink')

    def test_missing_asset_file(self):
        (self.root / self.asset).unlink()
        self.fails('missing file')

    def test_fingerprint_mismatch(self):
        self.put(self.asset, 'class AReplacement {}')
        self.fails('digest mismatch')

    def test_missing_metadata(self):
        del self.data['files'][self.meta]
        self.write()
        self.fails(r'missing \.meta record')

    def test_invalid_guid(self):
        for tag in ('a' * 31, 'g' * 32, '0' * 32, 'a' * 33):
            with self.subTest(tag=tag):
                self.put(self.meta, 'fileFormatVersion: 2\nguid: ' + tag + '\n')
                self.data['files'][self.meta] = gate.file_digest(self.root / self.meta)
                self.write()
                self.fails('invalid Unity GUID')

    def test_duplicate_guid_with_nonarchitecture_asset(self):
        self.put(gate.ASSETS + '/Scripts/UnknownCar.cs.meta', self.meta_source)
        self.git('add', '--all')
        self.fails('duplicate Unity GUID')

    def test_unknown_asset_in_both_architecture_namespaces(self):
        for directory in gate.NAMESPACES:
            with self.subTest(directory=directory):
                artifact = directory + '/Unreviewed.bytes'
                self.put(artifact, 'unregistered')
                self.git('add', '--', artifact)
                self.fails('unregistered architecture asset')
                self.git('rm', '-qf', '--', artifact)

    def test_new_package_requires_folder_meta_and_can_pass_with_one(self):
        directory = gate.NAMESPACES[1]
        new = directory + '/Model.bytes'
        self.put(new, 'A new model.')
        self.put(new + '.meta', self.meta_source.replace('a' * 32, 'b' * 32))
        for path in (new, new + '.meta'):
            self.data['files'][path] = gate.file_digest(self.root / path)
        self.write()
        self.git('add', '--all')
        self.fails(r'missing folder \.meta')
        self.put(directory + '.meta', self.meta_source.replace('a' * 32, 'c' * 32))
        self.data['files'][directory + '.meta'] = gate.file_digest(self.root / (directory + '.meta'))
        self.data['revision'] += 1
        self.data['proof'][0]['label'] = 'Native playback of imported model pending.'
        self.write()
        self.git('add', '--all')
        self.assertEqual(gate.validate_registry(self.root, 'HEAD'), (1, 5, 1))

    def test_marked_hook_change_is_detected(self):
        self.put(self.hook_host, self.hook_source.replace('InstallModel();', 'InstallOther();'))
        self.fails('hook absent or digest mismatch')

    def test_marker_removal_detected(self):
        self.put(self.hook_host, 'InstallModel();\n')
        self.fails('hook absent or digest mismatch')

    def test_unregistered_new_hook_is_detected(self):
        self.put(self.hook_host, self.hook_source + self.hook_source.replace('test-hook', 'unregistered'))
        self.fails('unregistered architecture hook')

    def test_revision_and_proof_for_asset_change(self):
        self.put(self.asset, 'class FixtureAssetChanged {}')
        self.data['files'][self.asset] = gate.file_digest(self.root / self.asset)
        self.write()
        self.fails('increase revision', 'HEAD')
        self.data['revision'] += 1
        self.write()
        self.fails('update proof', 'HEAD')
        self.data['proof'][0]['label'] = 'Inspect the replacement class in a native build.'
        self.write()
        self.assertEqual(gate.validate_registry(self.root, 'HEAD'), (1, 2, 1))

    def test_guid_cannot_silently_change_on_existing_asset(self):
        self.put(self.meta, self.meta_source.replace('a' * 32, 'b' * 32))
        self.data['files'][self.meta] = gate.file_digest(self.root / self.meta)
        self.data['revision'] += 1
        self.data['proof'][0]['label'] = 'Refreshed check.'
        self.write()
        self.fails('preserve existing Unity GUID', 'HEAD')

    def test_text_fingerprint_accepts_windows_checkout(self):
        path = self.root / self.asset
        path.write_bytes(path.read_bytes().replace(b'\n', b'\r\n'))
        self.assertEqual(gate.validate_registry(self.root, 'HEAD'), (1, 2, 1))


if __name__ == '__main__':
    unittest.main()
