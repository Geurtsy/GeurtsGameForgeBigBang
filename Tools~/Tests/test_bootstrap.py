import importlib.util
import json
from pathlib import Path
import tempfile
import unittest

SPEC = importlib.util.spec_from_file_location('bootstrap', Path(__file__).parents[1] / 'bootstrap.py')
b = importlib.util.module_from_spec(SPEC); SPEC.loader.exec_module(b)


class BootstrapTests(unittest.TestCase):
    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory(prefix='ggf-bootstrap-unit-')
        self.root = Path(self.temporary.name)
        for name in ['Assets', 'Packages', 'ProjectSettings']:
            (self.root / name).mkdir()
        (self.root / 'ProjectSettings/ProjectVersion.txt').write_text('m_EditorVersion: 6000.6.3f1\n')
        self.manifest = self.root / 'Packages/manifest.json'
        self.original = b'\xef\xbb\xbf' + json.dumps({'dependencies': {'other.package': '1.2.3'}, 'scopedRegistries': [{'name': 'retained', 'url': 'https://example.invalid', 'scopes': ['other']}], 'testables': ['other.package']}, indent=2).replace('\n', '\r\n').encode()
        self.manifest.write_bytes(self.original)
        self.sources = [dict(id=identity, repository=details[0], version=details[1], commit=str(index + 1)*40, source=details[0] + '#' + str(index + 1)*40) for index, (identity, details) in enumerate(b.OWNERS.items())]

    def tearDown(self):
        self.temporary.cleanup()

    def test_preview_selects_core_first_without_project_writes(self):
        result = b.plan(self.root, self.sources)
        self.assertEqual([x['id'] for x in result['changes']], list(b.OWNERS))
        self.assertEqual(self.manifest.read_bytes(), self.original)
        self.assertFalse((self.root/'Library').exists())

    def test_apply_binds_review_preserves_metadata_and_exact_backup(self):
        preview = b.plan(self.root, self.sources)
        with self.assertRaises(ValueError): b.apply(preview, None)
        self.assertEqual(self.manifest.read_bytes(), self.original)
        result = b.apply(preview, preview['planSha256'])
        data = json.loads(self.manifest.read_bytes().decode('utf-8-sig'))
        self.assertEqual(data['dependencies']['other.package'], '1.2.3')
        self.assertEqual(data['testables'], ['other.package'])
        self.assertEqual(data['scopedRegistries'][0]['name'], 'retained')
        self.assertEqual(Path(result['backup']).read_bytes(), self.original)
        self.assertTrue(self.manifest.read_bytes().startswith(b'\xef\xbb\xbf'))
        self.assertIn(b'\r\n', self.manifest.read_bytes())

    def test_manifest_drift_after_review_prevents_apply(self):
        preview = b.plan(self.root, self.sources)
        changed = self.original.replace(b'1.2.3', b'1.2.4'); self.manifest.write_bytes(changed)
        with self.assertRaises(ValueError): b.apply(preview, preview['planSha256'])
        self.assertEqual(self.manifest.read_bytes(), changed)
        self.assertFalse((self.root/'Library').exists())

    def test_existing_sources_are_not_updated_and_same_sources_are_idempotent(self):
        preview = b.plan(self.root, self.sources); b.apply(preview, preview['planSha256'])
        current = b.plan(self.root, self.sources)
        self.assertEqual(current['changes'], [])
        self.assertFalse(b.apply(current, current['planSha256'])['projectWrites'])
        changed = [dict(x) for x in self.sources]; changed[0]['commit'] = 'c'*40; changed[0]['source'] = changed[0]['repository']+'#'+'c'*40
        with self.assertRaises(ValueError): b.plan(self.root, changed)

    def test_embedded_owner_and_open_editor_are_preserved(self):
        (self.root/'Packages/com.geurts.gameforge.compatibility').mkdir()
        with self.assertRaises(ValueError): b.plan(self.root, self.sources)
        (self.root/'Packages/com.geurts.gameforge.compatibility').rmdir()
        (self.root/'Temp').mkdir(); (self.root/'Temp/UnityLockfile').write_bytes(b'')
        with self.assertRaises(ValueError): b.plan(self.root, self.sources)
        self.assertEqual(self.manifest.read_bytes(), self.original)

    def test_candidates_require_explicit_disposable_marker(self):
        with self.assertRaises(ValueError): b.plan(self.root, self.sources, True)
        (self.root/b.VALIDATION_MARKER).write_text('Explicitly disposable bootstrap validation fixture\n')
        self.assertTrue(b.plan(self.root, self.sources, True)['candidateValidation'])
        self.assertEqual(self.manifest.read_bytes(), self.original)

    def test_wrong_project_old_editor_and_malformed_dependencies_are_rejected(self):
        (self.root/'ProjectSettings/ProjectVersion.txt').write_text('m_EditorVersion: 6000.6.2f1\n')
        with self.assertRaises(ValueError): b.plan(self.root, self.sources)
        (self.root/'ProjectSettings/ProjectVersion.txt').write_text('m_EditorVersion: 6000.6.3f1\n')
        self.manifest.write_text('{"dependencies":[]}')
        with self.assertRaises(ValueError): b.plan(self.root, self.sources)

    def test_draft_mutable_prerelease_and_tag_only_sources_are_not_releases(self):
        release = dict(tag_name='v0.1.0',draft=False,prerelease=False,immutable=True,published_at='2026-11-09T00:00:00Z',id=1)
        self.assertEqual(b.validate_release(release, '0.1.0')['id'], 1)
        for key, value in [('draft',True),('prerelease',True),('immutable',False),('published_at',None),('tag_name','v0.2.0')]:
            changed = dict(release); changed[key]=value
            with self.assertRaises(ValueError): b.validate_release(changed, '0.1.0')

    def test_core_cycle_and_vendor_references_are_rejected(self):
        identity = 'com.geurts.gameforge.compatibility'
        package = dict(name=identity, version='0.1.0', dependencies={})
        assembly = dict(name=b.OWNERS[identity][2], includePlatforms=['Editor'], overrideReferences=True, precompiledReferences=[], references=[])
        b.validate_owner(identity, package, assembly)
        package['dependencies']['com.geurts.gameforge.god']='0.44.0'
        with self.assertRaises(ValueError): b.validate_owner(identity, package, assembly)
        package['dependencies']={}; assembly['precompiledReferences']=['QFSW.QC.dll']
        with self.assertRaises(ValueError): b.validate_owner(identity, package, assembly)


if __name__ == '__main__': unittest.main()
