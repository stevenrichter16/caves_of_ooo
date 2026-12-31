"""List actual NUnit cases. Compare each later file independently to the first."""
import argparse
from collections import Counter, defaultdict
from pathlib import Path
import sys
import xml.etree.ElementTree as ET

OUTCOMES = ('Passed', 'Failed', 'Skipped', 'Inconclusive')
BLOCKING = {'regression', 'new-failure', 'missing', 'skipped', 'inconclusive', 'ambiguous'}


def read(path):
    root = ET.parse(path).getroot()
    cases = list(root.iter('test-case'))
    if not cases:
        raise ValueError(f'No test cases in {path}')
    results = Counter()
    totals = Counter()
    for c in cases:
        name, outcome = c.get('fullname'), c.get('result')
        if not name or outcome not in OUTCOMES:
            raise ValueError(f'Unrecognized test case in {path}: {name!r} {outcome!r}')
        results[name, outcome] += 1
        totals[outcome] += 1
    # Unity's test-run may report a suite error or a truncated export.
    # Never count those files as evidence of a repair.
    declared = {'total': len(cases), **{key.lower(): totals[key] for key in OUTCOMES}}
    for key, value in declared.items():
        if root.get(key) is not None and int(root.get(key)) != value:
            raise ValueError(f'{path} declares {key}={root.get(key)} but contains {value}')
    # A fixture can fail in teardown even when all of its cases pass.
    # Only a failure explained by a child belongs in a case comparison.
    for suite in (root, *root.iter('test-suite')):
        if suite.get('result', '').split('(')[0] != 'Failed':
            continue
        if suite.get('site') in ('SetUp', 'TearDown') or not any(
                c.get('result') == 'Failed' for c in suite.iter('test-case')):
            raise ValueError(f"Unresolved suite failure in {path}: {suite.get('fullname', suite.tag)}")
    if root.get('result') == 'Passed' and totals['Failed']:
        raise ValueError(f'{path} reports a pass but contains failing cases')
    print(path, len(cases), ' '.join(f'{key}={totals[key]}' for key in OUTCOMES))
    for c in cases:
        if c.get('result') == 'Passed':
            continue
        body = c.findtext('failure/message') or c.findtext('reason/message') or ''
        print(c.get('result'), c.get('fullname'), ' '.join(body.split())[:160], sep='\t')
    return results


def classify(old, new):
    if new is None:
        return 'missing'
    if new == 'Failed':
        return 'new-failure' if old is None else 'regression'
    if new in ('Skipped', 'Inconclusive'):
        return new.lower()
    if old is None:
        return 'new-pass'
    return 'improvement' if old == 'Failed' else 'restored'


def changes(original, candidate):
    # A repeated fullname has no stable row order. Cancel exact matches
    # first, retain multiplicity and avoid inventing ambiguous pairings.
    before, after = defaultdict(list), defaultdict(list)
    for name, outcome in (original-candidate).elements():
        before[name].append(outcome)
    for name, outcome in (candidate-original).elements():
        after[name].append(outcome)
    for name in sorted(before.keys() | after.keys()):
        old, new = before[name], after[name]
        if old and new and max(len(old), len(new)) > 1 and (len(set(old)) > 1 or len(set(new)) > 1):
            yield 'ambiguous', name, str(dict(Counter(old))), str(dict(Counter(new)))
            for _ in range(len(old)-len(new)):
                yield 'missing', name, 'unknown', '-'
            continue
        for i in range(max(len(old), len(new))):
            a = old[i] if i < len(old) else None
            b = new[i] if i < len(new) else None
            yield classify(a, b), name, a or '-', b or '-'


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('original', type=Path)
    parser.add_argument('candidates', type=Path, nargs='*')
    args = parser.parse_args(argv)
    original = read(args.original)
    blocked = False
    for path in args.candidates:
        try:
            candidate = read(path)
        except (OSError, ET.ParseError, ValueError) as error:
            print(f'Invalid comparison {path}: {error}', file=sys.stderr)
            blocked = True
            continue
        counts = Counter()
        for kind, name, old, new in changes(original, candidate):
            print(kind, name, old, new, sep='\t')
            counts[kind] += 1
        failed = bool(BLOCKING.intersection(counts))
        print('delta', path, 'blocked' if failed else 'ok',
              f'unchanged={sum((original & candidate).values())}',
              *(f'{k}={v}' for k, v in sorted(counts.items())), sep='\t')
        blocked |= failed
    return int(blocked)


if __name__ == '__main__':
    try:
        sys.exit(main())
    except (OSError, ET.ParseError, ValueError) as exc:
        sys.exit(str(exc))
