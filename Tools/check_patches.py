"""Check the game patch files in every combination the launcher can relink.

The launcher (Source/launcher/DlssProfiles.cs, Executable) joins PPSA01325.toml with at most one PPSA01325-dlss-*.toml
and one PPSA01325-aspect-*.toml, and leaves the timestep_* entries out for "Game timing: Like PS5". The relinker stops
with code 2 when two entries overlap, so a conflict between two files only shows up for the players who use that
combination (v0.3.14-preview: gatcha_count_cave over camera_fov_cave, every 16:10 game). This finds it before a release.

  python -I Tools/check_patches.py [patch folder] [--eboot Build/elf-input/eboot.elf]

--eboot also compares every entry's expected bytes with the player's own prepared eboot.elf. Needs Python 3.11 or newer.
"""
import argparse
import itertools
import pathlib
import struct
import sys
import tomllib

BASE = 'PPSA01325.toml'
TAIL = range(0x1F36B00, 0x1F38000)   # zero tail of the text segment, made file-backed by prepare_eboot.py


def load(path):
    entries = []
    for p in tomllib.loads(path.read_text(encoding='utf-8')).get('patch', []):
        value, expected = bytes.fromhex(p['value']), bytes.fromhex(p['expected'])
        where = f"{path.name} [{p['name']}]"
        if not value or len(value) != len(expected):
            sys.exit(f'{where}: value has {len(value)} bytes, expected has {len(expected)}')
        start, end = p['va'], p['va'] + len(value)
        if start < TAIL.stop and end > TAIL.start and (start < TAIL.start or end > TAIL.stop):
            sys.exit(f'{where}: {start:#x}..{end:#x} leaves the code cave area {TAIL.start:#x}..{TAIL.stop:#x}')
        entries.append((p['target'], start, end, where, p['name'], expected))
    return entries


def check_expected(entries, eboot):
    data = eboot.read_bytes()
    phoff, phnum = struct.unpack_from('<Q', data, 0x20)[0], struct.unpack_from('<H', data, 0x38)[0]
    loads = [s for s in (struct.unpack_from('<IIQQQQQQ', data, phoff + 56 * i) for i in range(phnum)) if s[0] == 1]
    wrong = []
    for _, start, end, where, _, expected in entries:
        offset = next((s[2] + start - s[3] for s in loads if s[3] <= start and end <= s[3] + s[5]), None)
        if offset is None:
            wrong.append(f'{where}: {start:#x} is not file-backed')
        elif data[offset:offset + len(expected)] != expected:
            wrong.append(f'{where}: expected bytes differ at {start:#x}')
    return wrong


def main():
    parser = argparse.ArgumentParser(description='Check the game patches in every combination the launcher can relink.')
    parser.add_argument('folder', nargs='?', type=pathlib.Path,
                        default=pathlib.Path(__file__).resolve().parent.parent / 'Source' / 'patches')
    parser.add_argument('--eboot', type=pathlib.Path)
    args = parser.parse_args()

    files = {path.name: load(path) for path in sorted(args.folder.glob('PPSA01325*.toml'))}
    if BASE not in files:
        sys.exit(f'{args.folder}: no {BASE}')
    scenes = [None] + [name for name in files if name.startswith('PPSA01325-dlss-')]
    aspects = [None] + [name for name in files if name.startswith('PPSA01325-aspect-')]
    unknown = set(files) - {BASE} - set(scenes) - set(aspects)
    if unknown:
        sys.exit(f'not covered by this check: {", ".join(sorted(unknown))}')
    if len(scenes) == 1 or len(aspects) == 1:
        sys.exit(f'{args.folder}: the DLSS or aspect ratio patch files are missing')

    errors, count = [], 0
    for scene, aspect, fixed in itertools.product(scenes, aspects, (False, True)):
        count += 1
        entries = [e for e in files[BASE] if not (fixed and e[4].startswith('timestep_'))]
        entries += files[scene] if scene else []
        entries += files[aspect] if aspect else []
        combination = ' + '.join(filter(None, [BASE, scene, aspect, 'fixed60' if fixed else None]))
        names = [e[4] for e in entries]
        for name in sorted({n for n in names if names.count(n) > 1}):   # the relinker refuses these too
            errors.append(f'{combination}: two entries are named {name}')
        for a, b in itertools.combinations(sorted(entries), 2):
            if a[0] == b[0] and a[1] < b[2] and b[1] < a[2]:
                errors.append(f'{combination}: {a[3]} {a[1]:#x}..{a[2]:#x} overlaps {b[3]} {b[1]:#x}..{b[2]:#x}')
    if args.eboot:
        errors += check_expected([e for entries in files.values() for e in entries], args.eboot)
    for error in errors:
        print('FAIL:', error)
    if errors:
        sys.exit(1)
    print(f'patches: {count} combinations of {len(files)} files, no conflicts'
          + (', expected bytes match' if args.eboot else ''))


if __name__ == '__main__':
    main()
