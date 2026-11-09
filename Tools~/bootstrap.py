"""Explicit first installation of the verified independent Core and BigBang Git sources."""
from __future__ import annotations
import argparse
from datetime import datetime, timezone
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import urllib.request

OWNERS = {
    'com.geurts.gameforge.compatibility': ('https://github.com/Geurtsy/com.geurts.gameforge.compatibility.git', '0.1.0', 'Geurts.GameForge.Compatibility.Editor'),
    'com.geurts.gameforge.bigbang': ('https://github.com/Geurtsy/GeurtsGameForgeBigBang.git', '0.9.0', 'Geurts.GameForge.BigBang.Editor'),
}
VALIDATION_MARKER = 'GeurtsBigBangBootstrapValidation.marker'


def digest(data):
    return hashlib.sha256(data).hexdigest()


def regular_path(path):
    path = Path(os.path.abspath(path))
    for part in [path, *path.parents]:
        if part.exists() and (part.is_symlink() or getattr(part.lstat(), 'st_file_attributes', 0) & 0x400):
            raise ValueError('Use a physical regular project path; reparse points are preserved: ' + str(part))
    if len(str(path)) >= 260:
        raise ValueError('Selected path must remain below 260 characters: ' + str(path))
    return path


def git(*args):
    env = dict(os.environ, GIT_TERMINAL_PROMPT='0', GCM_INTERACTIVE='Never')
    result = subprocess.run(['git', '-c', 'credential.interactive=false', '-c', 'gc.auto=0', '-c', 'maintenance.auto=false', *args], capture_output=True,
                            env=env, timeout=120, creationflags=subprocess.CREATE_NO_WINDOW if os.name == 'nt' else 0)
    if result.returncode:
        raise ValueError('Git source verification failed. Authenticate the named private repository through your Git credential manager; no project change was made. ' + result.stderr.decode('utf8', errors='replace').strip())
    return result.stdout.decode('utf8')


def validate_owner(identity, package, assembly):
    repository, version, assembly_name = OWNERS[identity]
    if package.get('name') != identity or package.get('version') != version:
        raise ValueError('Source package identity/version differs from this installation cohort: ' + identity)
    if assembly.get('name') != assembly_name or assembly.get('includePlatforms') != ['Editor'] or not assembly.get('overrideReferences') or assembly.get('precompiledReferences') != []:
        raise ValueError('Source must retain its independent Editor assembly boundary: ' + identity)
    dependencies = package.get('dependencies', {})
    expected = [] if identity.endswith('.compatibility') else ['Geurts.GameForge.Compatibility.Editor']
    if assembly.get('references', []) != expected or 'com.geurts.gameforge.god' in dependencies:
        raise ValueError('A bootstrap owner acquired a God/vendor assembly dependency: ' + identity)
    if identity.endswith('.compatibility') and any(key.startswith('com.geurts.') for key in dependencies):
        raise ValueError('Compatibility must remain independent of other Forge packages')
    if identity.endswith('.bigbang') and dependencies.get('com.geurts.gameforge.compatibility') != '0.1.0':
        raise ValueError('BigBang must require the verified independent Core cohort')


def validate_release(release, version):
    if release.get('tag_name') != 'v' + version or release.get('draft') is not False or release.get('prerelease') is not False or release.get('immutable') is not True or not release.get('published_at'):
        raise ValueError('Select the actually published immutable stable owner release; draft/candidate/tag-only sources are not first-install releases')
    return dict(id=release['id'], tag=release['tag_name'], immutable=True, publishedAt=release['published_at'])


def published_release(repository, version):
    env = dict(os.environ, GIT_TERMINAL_PROMPT='0', GCM_INTERACTIVE='Never')
    owner_path = repository.removeprefix('https://github.com/').removesuffix('.git')
    credential = subprocess.run(['git', '-c', 'credential.interactive=false', 'credential', 'fill'],
                                input=('protocol=https\nhost=github.com\npath=' + owner_path + '.git\n\n').encode(),
                                capture_output=True, env=env, timeout=30,
                                creationflags=subprocess.CREATE_NO_WINDOW if os.name == 'nt' else 0)
    fields = dict(line.split('=', 1) for line in credential.stdout.decode('utf8').splitlines() if '=' in line)
    if credential.returncode or not fields.get('password'):
        raise ValueError('Authenticate the private owner repository through your Git credential manager before verifying its published release')
    request = urllib.request.Request('https://api.github.com/repos/' + owner_path + '/releases/tags/v' + version)
    request.add_header('Accept', 'application/vnd.github+json')
    request.add_header('Authorization', 'Bearer ' + fields['password'])
    request.add_header('User-Agent', 'Geurts-Game-Forge-BigBang-Bootstrap')
    with urllib.request.urlopen(request, timeout=45) as response:
        release = json.load(response)
    return validate_release(release, version)


def resolve_owner(identity, candidate_commit=None):
    repository, version, assembly_name = OWNERS[identity]
    publication = None if candidate_commit is not None else published_release(repository, version)
    tag = 'refs/tags/v' + version
    if candidate_commit is not None:
        if not re.fullmatch('[0-9a-f]{40}', candidate_commit):
            raise ValueError('Candidate validation needs an exact immutable commit')
        commit = candidate_commit
    else:
        refs = {}
        for line in git('ls-remote', '--exit-code', repository, tag, tag + '^{}').splitlines():
            sha, ref = line.split()
            if ref in (tag, tag + '^{}') and re.fullmatch('[0-9a-f]{40}', sha):
                refs[ref] = sha
        commit = refs.get(tag + '^{}', refs.get(tag))
        if commit is None:
            raise ValueError('The required published source tag is unavailable: ' + repository + '#' + tag)
    with tempfile.TemporaryDirectory(prefix='ggf-bigbang-source-') as temporary:
        cache = regular_path(temporary)
        git('init', '--bare', str(cache))
        git('-C', str(cache), 'fetch', '--depth=1', repository, commit)
        resolved = git('-C', str(cache), 'rev-parse', 'FETCH_HEAD^{commit}').strip()
        if resolved != commit:
            raise ValueError('Fetched source differs from the reviewed immutable commit')
        package_text = git('-C', str(cache), 'show', commit + ':package.json')
        assembly_text = git('-C', str(cache), 'show', commit + ':Editor/' + assembly_name + '.asmdef')
        validate_owner(identity, json.loads(package_text), json.loads(assembly_text))
    return dict(id=identity, repository=repository, version=version, commit=commit,
                source=repository + '#' + commit, packageManifestSha256=digest(package_text.encode('utf8')),
                assemblyDefinitionSha256=digest(assembly_text.encode('utf8')), publication=publication)


def inspect_project(project_root, candidate=False):
    project = regular_path(project_root)
    manifest = regular_path(project / 'Packages/manifest.json')
    if not (project / 'Assets').is_dir() or not (project / 'ProjectSettings/ProjectVersion.txt').is_file() or not manifest.is_file():
        raise ValueError('Select an existing Unity project with Assets, ProjectSettings/ProjectVersion.txt and Packages/manifest.json')
    if (project / 'Temp/UnityLockfile').exists():
        raise ValueError('Close this project in Unity before first installation. Existing lock files are preserved.')
    if candidate and not (project / VALIDATION_MARKER).is_file():
        raise ValueError('Candidate sources are permitted only in an explicitly marked disposable validation fixture')
    version = re.search(r'^m_EditorVersion: (\d+)\.(\d+)\.(\d+)([abcfp])(\d+)\s*$', (project / 'ProjectSettings/ProjectVersion.txt').read_text(encoding='utf-8-sig'), re.M)
    if version is None or tuple(map(int, version.group(1, 2, 3))) < (6000, 6, 3) or (tuple(map(int, version.group(1, 2, 3))) == (6000, 6, 3) and version.group(4) in 'abc'):
        raise ValueError('This source cohort requires a project using Unity6000.6.3f1 or newer; no Editor is installed or migrated')
    raw = manifest.read_bytes()
    data = json.loads(raw.decode('utf-8-sig'))
    if not isinstance(data.get('dependencies'), dict) or any(not isinstance(k, str) or not isinstance(v, str) for k, v in data['dependencies'].items()):
        raise ValueError('The existing project dependency map is malformed; preserved without changes')
    for identity in OWNERS:
        if (project / 'Packages' / identity).exists():
            raise ValueError('An embedded bootstrap owner already exists. Reconcile through its supported owner workflow: ' + identity)
    return project, manifest, raw, data


def plan(project_root, sources, candidate=False):
    project, manifest, raw, data = inspect_project(project_root, candidate)
    if [item['id'] for item in sources] != list(OWNERS):
        raise ValueError('Core must be selected before BigBang in this fixed installation cohort')
    changes = []
    for item in sources:
        if (item['repository'], item['version']) != OWNERS[item['id']][:2] or item['source'] != item['repository'] + '#' + item['commit'] or not re.fullmatch('[0-9a-f]{40}', item['commit']):
            raise ValueError('Unverified bootstrap source')
        installed = data['dependencies'].get(item['id'])
        if installed is not None and installed != item['source']:
            raise ValueError('An existing bootstrap source differs. This first-install action never updates or replaces it: ' + item['id'])
        if installed is None:
            changes.append(dict(id=item['id'], source=item['source']))
    result = dict(formatVersion=1, project=str(project), manifest=str(manifest), manifestSha256=digest(raw),
                  sources=sources, changes=changes, candidateValidation=candidate,
                  action='Add independent Compatibility then BigBang Git entries; Unity resolves their required dependency graph. No God, vendor sources or project API settings are changed.')
    result['planSha256'] = digest(json.dumps(result, sort_keys=True, separators=(',', ':')).encode('utf8'))
    return result


def apply(reviewed, approval):
    if approval != reviewed['planSha256']:
        raise ValueError('Installation is cancelled by default. Review the complete preview, then supply its exact --approve-plan hash with --apply')
    current = plan(reviewed['project'], reviewed['sources'], reviewed['candidateValidation'])
    if current['planSha256'] != approval:
        raise ValueError('The project changed after review. Create a fresh preview before applying')
    if not current['changes']:
        return dict(status='already_selected', plan=current, projectWrites=False)
    project, manifest, raw, data = inspect_project(current['project'], current['candidateValidation'])
    for item in current['changes']:
        data['dependencies'][item['id']] = item['source']
    newline = '\r\n' if b'\r\n' in raw else '\n'
    content = (json.dumps(data, ensure_ascii=False, indent=2) + '\n').replace('\n', newline).encode('utf8')
    if raw.startswith(b'\xef\xbb\xbf'):
        content = b'\xef\xbb\xbf' + content
    backup_root = regular_path(project / 'Library/GeurtsGameForgeBigBang/BootstrapBackups')
    backup_root.mkdir(parents=True, exist_ok=True)
    backup = backup_root / (datetime.now(timezone.utc).strftime('%Y%m%dT%H%M%S%fZ') + '-manifest.json')
    with backup.open('xb') as stream:
        stream.write(raw)
    temporary = None
    try:
        descriptor, temporary = tempfile.mkstemp(prefix='.ggf-bootstrap-', suffix='.json', dir=manifest.parent)
        with os.fdopen(descriptor, 'wb') as stream:
            stream.write(content); stream.flush(); os.fsync(stream.fileno())
        inspect_project(project, current['candidateValidation'])
        if digest(manifest.read_bytes()) != current['manifestSha256']:
            raise ValueError('Project manifest changed before promotion; original and backup preserved')
        os.replace(temporary, manifest); temporary = None
    finally:
        if temporary is not None:
            owned = regular_path(temporary)
            if owned.parent != manifest.parent:
                raise ValueError('Owned temporary path escaped its selected package directory')
            owned.unlink(missing_ok=True)
    return dict(status='selected_for_first_install', plan=current, backup=str(backup), projectWrites=True,
                next='Open the project in Unity. In BigBang choose Set up Compatibility before importing licensed libraries or installing God. Preparation and project-profile Apply remain separate explicit actions.')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--project', required=True)
    parser.add_argument('--apply', action='store_true')
    parser.add_argument('--approve-plan')
    parser.add_argument('--validation-core-commit')
    parser.add_argument('--validation-bigbang-commit')
    args = parser.parse_args()
    try:
        candidates = [args.validation_core_commit, args.validation_bigbang_commit]
        candidate = any(candidates)
        if candidate and not all(candidates):
            raise ValueError('Disposable candidate validation requires both exact commits')
        inspect_project(args.project, candidate)
        sources = [resolve_owner(identity, candidates[index] if candidate else None) for index, identity in enumerate(OWNERS)]
        reviewed = plan(args.project, sources, candidate)
        result = apply(reviewed, args.approve_plan) if args.apply else dict(status='preview', plan=reviewed, projectWrites=False)
        print(json.dumps(result, ensure_ascii=False, indent=2))
        return 0
    except Exception as error:
        print(json.dumps(dict(status='not_applied', error=type(error).__name__ + ': ' + str(error)), ensure_ascii=False), file=sys.stderr)
        return 1


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf8'); sys.stderr.reconfigure(encoding='utf8')
    sys.exit(main())
