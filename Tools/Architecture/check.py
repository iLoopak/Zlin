"""Check architecture records and their exact covered inputs; no Unity or network required."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys
from urllib.parse import urlsplit

ROOT = Path(__file__).resolve().parents[2]
MANIFESTS = 'Data/Architecture/manifests'
ASSETS = 'District/Assets'
NAMESPACES = (f'{ASSETS}/Architecture', f'{ASSETS}/Resources/Architecture')
HOOK_HOSTS = tuple(f'{ASSETS}/Scripts/{name}.cs' for name in ('TownBuildings', 'SurveyBlock'))
SLUG = r'[a-z0-9]+(?:-[a-z0-9]+)*'
SHA = r'[0-9a-f]{64}'
MARK = re.compile(r'\s*// ARCHITECTURE:(BEGIN|END) (' + SLUG + r')')
TEXT = {'.cs', '.md', '.meta', '.py', '.json', '.shader', '.hlsl'}
ROLES = {'design', 'current', 'footprint', 'grade'}


class Invalid(ValueError):
    pass


def require(ok, message):
    if not ok:
        raise Invalid(message)


def words(value):
    return isinstance(value, str) and bool(value.strip())


def positive(value):
    return type(value) is int and value > 0


def valid(value, pattern):
    return isinstance(value, str) and re.fullmatch(pattern, value) is not None


def file_at(root, value, prefixes):
    require(isinstance(value, str) and not re.search(r'[\\:\x00-\x1f]', value),
            f'unsafe path: {value!r}')
    parts = value.split('/')
    require(not any(p in ('', '.', '..') for p in parts)
            and any(value.startswith(p + '/') for p in prefixes), f'unsafe path: {value!r}')
    path = root
    for part in parts:
        path /= part
        require(not path.is_symlink(), f'symlink is not a recorded file: {value}')
    require(path.is_file(), f'missing file: {value}')
    return path


def digest(data):
    return hashlib.sha256(data).hexdigest()


def file_digest(path):
    data = path.read_bytes()
    return digest(data.replace(b'\r\n', b'\n') if path.suffix in TEXT else data)


def git(root, *args):
    return subprocess.check_output(['git', *args], cwd=root)


def git_paths(root, *args):
    return [p.decode('utf-8') for p in git(root, *args).split(b'\0') if p]


def section_hashes(root):
    sections = {}
    for host in HOOK_HOSTS:
        path = file_at(root, host, (ASSETS,))
        active = None
        for line_no, line in enumerate(path.read_text(encoding='utf-8').splitlines(keepends=True), 1):
            mark = MARK.fullmatch(line.rstrip())
            where = f'{host}:{line_no}'
            if mark:
                direction, name = mark.groups()
                if direction == 'BEGIN':
                    require(active is None and name not in sections, f'{where}: nested/duplicate section {name}')
                    active, lines = name, []
                else:
                    require(active == name and lines and ''.join(lines).strip(), f'{where}: wrong/empty END {name}')
                    sections[name] = digest(''.join(lines).encode('utf-8'))
                    active = None
            elif line.lstrip().startswith('// ARCHITECTURE:'):
                raise Invalid(f'{where}: malformed architecture section marker')
            elif active:
                lines.append(line)
        require(active is None, f'{host}: missing END {active}')
    return sections


def unique_object(pairs):
    result = {}
    for key, value in pairs:
        require(key not in result, f'duplicate JSON key: {key}')
        result[key] = value
    return result


def read_record(raw, name):
    record = json.loads(raw, object_pairs_hook=unique_object)
    require(isinstance(record, dict) and record.get('id') == name and valid(name, SLUG),
            f'invalid id or manifest name: {name}')
    require(type(record.get('schema')) is int and record['schema'] == 1
            and positive(record.get('revision')), 'expected schema 1 and positive integer revision')
    return record


def source_url(value):
    require(words(value) and not any(c.isspace() for c in value), f'invalid source URL: {value!r}')
    url = urlsplit(value)
    require(url.scheme == 'https' and url.hostname and url.username is None
            and url.password is None, f'expected public HTTPS source: {value}')
    return url


def validate_case(root, record, sections):
    for key in ('title', 'scope', 'era', 'interpretation'):
        require(words(record.get(key)), f'{key}: expected a short description')
    parcel = record.get('parcel')
    require(isinstance(parcel, dict) and positive(parcel.get('osm_way'))
            and all(words(parcel.get(k)) for k in ('anchor', 'preserves')), 'missing parcel anchor/preservation')
    file_at(root, parcel.get('survey'), ('Data',))
    sources = record.get('sources')
    require(isinstance(sources, dict) and sources.keys() == ROLES, 'expected design/current/footprint/grade sources')
    for role, refs in sources.items():
        require(isinstance(refs, list) and refs, f'{role}: missing source')
        urls = []
        for ref in refs:
            require(isinstance(ref, dict) and words(ref.get('use')), f'{role}: missing source description')
            urls.append(source_url(ref.get('url')))
        if role == 'footprint':
            require(any(u.hostname in ('openstreetmap.org', 'www.openstreetmap.org')
                        and u.path.rstrip('/') == f"/way/{parcel['osm_way']}" for u in urls),
                    'footprint: source must identify the recorded OSM way')
    tri = record.get('triangles')
    require(isinstance(tri, dict) and positive(tri.get('near')) and 'far' in tri and words(tri.get('why')),
            'triangles: expected near, far and rationale')
    far = tri['far']
    require(far is None or positive(far) and far <= tri['near'], 'triangles: far must be null or <= near')
    proof = record.get('proof')
    require(isinstance(proof, list) and proof, 'missing verification record')
    for item in proof:
        require(isinstance(item, dict) and item.get('kind') in ('data', 'blender', 'unity')
                and item.get('status') in ('passed', 'pending') and words(item.get('label')), 'invalid proof label')
        file_at(root, item.get('record'), ('Data', 'Checks'))
    require(any(p['kind'] == 'unity' for p in proof), 'missing native Unity status')
    files = record.get('files')
    require(isinstance(files, dict) and files and any(p.startswith(ASSETS + '/') and not p.endswith('.meta')
                                                     for p in files), 'missing Unity asset or code')
    for path, sha in files.items():
        actual = file_at(root, path, (ASSETS, 'Data'))
        require(valid(sha, SHA) and file_digest(actual) == sha, f'digest mismatch: {path}')
        if path.startswith(ASSETS + '/') and not path.endswith('.meta'):
            require(path + '.meta' in files, f'missing .meta record for {path}')
        if path.startswith(ASSETS + '/') and path.endswith('.meta'):
            target = root / path[:-5]
            require(path[:-5] in files or target.is_dir() and not target.is_symlink(),
                    f'orphan .meta: {path}')
    hooks = record.get('hooks')
    require(isinstance(hooks, dict), 'hooks must be an object')
    for name, sha in hooks.items():
        require(valid(name, SLUG) and valid(sha, SHA) and sections.get(name) == sha,
                f'hook absent or digest mismatch: {name}')


def guid(meta, path):
    lines = re.findall(rb'^guid:[ \t]*([^\r\n]+)', meta, re.M)
    require(len(lines) == 1 and re.fullmatch(rb'[0-9a-f]{32}', lines[0]) and lines[0] != b'0' * 32,
            f'invalid Unity GUID: {path}')
    return lines[0]


def validate_registry(root=ROOT, base=None):
    sections = section_hashes(root)
    records, owners, hook_owners = {}, {}, {}
    manifests = sorted((root / MANIFESTS).glob('*.json'))
    require(manifests, f'no architecture manifests in {MANIFESTS}')
    for file in manifests:
        name = file.relative_to(root).as_posix()
        try:
            path = file_at(root, name, (MANIFESTS,))
            case = read_record(path.read_bytes(), path.stem)
            validate_case(root, case, sections)
            records[case['id']] = case
            for values, labels in ((case['files'], owners), (case['hooks'], hook_owners)):
                for value in values:
                    require(value not in labels, f'{value} is already registered by {labels.get(value)}')
                    labels[value] = case['id']
        except (ValueError, OSError) as exc:
            raise Invalid(f'{name}: {exc}') from exc
    for name in sections.keys() - hook_owners.keys():
        raise Invalid(f'unregistered architecture hook: {name}')

    tracked = set(git_paths(root, 'ls-files', '-z', '--', ASSETS))
    for path in sorted(tracked | owners.keys()):
        if any(path.startswith(prefix + '/') or path == prefix + '.meta' for prefix in NAMESPACES):
            require(path in owners, f'unregistered architecture asset: {path}')
    for path in owners:
        for directory in NAMESPACES:
            if path.startswith(directory + '/'):
                for parent in Path(path).parents:
                    folder = parent.as_posix()
                    require(folder + '.meta' in owners, f'missing folder .meta: {folder}')
                    if folder == directory:
                        break
    # Only new/registered importers must be well-formed; don't migrate every legacy importer.
    guids = {}
    for path in sorted(owners):
        if path.startswith(ASSETS + '/') and path.endswith('.meta'):
            tag = guid((root / path).read_bytes(), path)
            require(tag not in guids, f'duplicate Unity GUID: {path} and {guids.get(tag)}')
            guids[tag] = path
    for path in sorted(tracked - owners.keys()):
        meta = root / path
        if not path.endswith('.meta') or not meta.is_file() or meta.is_symlink():
            continue
        for tag in re.findall(rb'^guid:[ \t]*([0-9a-f]{32})\r?$', meta.read_bytes(), re.M):
            require(tag not in guids, f'duplicate Unity GUID: {path} and {guids.get(tag)}')

    if base is not None:
        base = git(root, 'rev-parse', '--verify', '--end-of-options', base + '^{commit}').decode().strip()
        for path in git_paths(root, 'ls-tree', '-r', '-z', '--name-only', base, '--', MANIFESTS):
            if not path.endswith('.json'):
                continue
            before = read_record(git(root, 'show', base + ':' + path), Path(path).stem)
            name = before['id']
            require(name in records, f'cannot silently remove architecture record: {name}')
            after = records[name]
            if before == after:
                continue
            require(after['revision'] > before['revision'], f'{name}: increase revision after changing the record')
            if any(before[k] != after[k] for k in ('files', 'hooks')):
                require(after['proof'] != before['proof'], f'{name}: update proof after asset or hook changes')
                for file in before['files'].keys() - owners.keys():
                    require(not (root / file).exists(), f'{name}: unregistered previously recorded file: {file}')
                for file in before['files'].keys() & after['files'].keys():
                    if file.startswith(ASSETS + '/') and file.endswith('.meta'):
                        prior = guid(git(root, 'show', base + ':' + file), file)
                        require(prior == guid((root / file).read_bytes(), file), f'{file}: preserve existing Unity GUID')
    return len(records), len(owners), len(hook_owners)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    args = parser.add_mutually_exclusive_group()
    args.add_argument('--base', help='base Git commit for the change check')
    args.add_argument('--hash', metavar='PATH', help='print a normalized file SHA-256')
    args.add_argument('--hook', metavar='SECTION', help='print a marked section SHA-256')
    options = parser.parse_args()
    try:
        if options.hash:
            print(file_digest(file_at(ROOT, options.hash, (ASSETS, 'Data'))))
        elif options.hook:
            sections = section_hashes(ROOT)
            require(options.hook in sections, f'no such hook: {options.hook}')
            print(sections[options.hook])
        else:
            cases, files, hooks = validate_registry(ROOT, options.base)
            print(f'Architecture: {cases} cases, {files} files, {hooks} hooks OK (registry only)')
    except (ValueError, OSError, subprocess.CalledProcessError) as exc:
        print(f'Architecture: {exc}', file=sys.stderr)
        return 1
    return 0


if __name__ == '__main__':
    sys.exit(main())
