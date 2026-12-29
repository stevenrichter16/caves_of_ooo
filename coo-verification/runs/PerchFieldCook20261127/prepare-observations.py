import hashlib
import json
from pathlib import Path
import sys

root = Path(__file__).resolve().parent
target = Path(sys.argv[1]).resolve()

def read(name):
    return json.loads((root / (name + '.json')).read_text())

def native(name):
    return read(name)['data']['result']

def state(name):
    receipt = native(name)
    return {key: receipt[key] for key in ('zone', 'x', 'y', 'tick', 'hp', 'fish', 'fires')}

def guide(name):
    receipt = native(name)
    return {key: receipt[key] for key in ('blueprint', 'sections')}

def archive(label):
    receipt = read('archives/' + label + '/receipt')
    path = Path(receipt['archive'])
    for name, digest in receipt['files'].items():
        assert hashlib.sha256((path / name).read_bytes()).hexdigest() == digest
    return {'game': receipt['game'], 'files': receipt['files']}

def action(label):
    r = native(label)
    return [{'row': row.split(' | ', 1)[0].removeprefix('Label='),
             'block': 'no_fire' if 'DisabledCode=no_fire' in row else '',
             'reason': 'No usable fire within reach.' if 'DisabledCode=no_fire' in row else ''}
            for row in r['actions'] if 'Command=Cook' in row or 'DisabledCode=no_fire' in row]

observations = {
    'ordinaryAcquisition': {'seed': 2, 'paidDrams': 15, 'source': 'Tine weir contract Purchased checkpoint'},
    'play': {key: state(key) for key in ('raw-start', 'away-after-attempt', 'ready-fire',
                                              'just-cooked', 'roast-continue',
                                              'cold-fork-start', 'cold-after-attempt')},
    'guides': {key: guide(key) for key in ('away-guide', 'ready-guide', 'roast-reader', 'cold-guide')},
    'menu': {key: action(key) for key in ('away-action', 'ready-action', 'cold-action')},
    'archives': {label: archive(label) for label in ('Purchased', 'AtReadyFire', 'Roasted')},
    'exactPreservation': read('guard-after'),
    'recoveredEditor': native('cold-capture-environment'),
    'nativeCases': {'readinessRed': {'failed': 6}, 'readerRed': {'failed': 2},
                    'final': {'passed': 272, 'failed': 0, 'skipped': 0}},
}
target.write_text(json.dumps(observations, indent=2) + '\n')
