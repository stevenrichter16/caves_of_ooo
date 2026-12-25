"""Check a single direct-play run offline. Print aggregate evidence only.

--progress reads the notebook event times only. It never certifies a run.
The default mode requires a closed run and checks every delivery from the
original tap through the issued PNG. No player, editor or service is started.
"""
import argparse
from collections import Counter
from datetime import datetime
import json
import math
from pathlib import Path
import re

from prepare import BRIDGE, backend, check, private
from serve import parse


def rows(path):
    with path.open('rb') as stream:
        for line in stream:
            check(line.endswith(b'\n'), 'truncated record')
            row = json.loads(line)
            check(row.get('schema') == 1, 'unknown record version')
            yield row


def timeline(events, closed=True):
    """Project requests to (kind, chord, observation) by original frame number."""
    counts = Counter()
    frames = [None, ('capture', [])]
    issued = set()
    start = last = previous_view = None
    request = None
    ended = False
    sample_seconds = annotated = service = long_gaps = 0.0
    for e in events:
        at = e['at']
        check(not ended and math.isfinite(at) and (last is None or at >= last), 'clock or end')
        if start is None:
            start = at
        last = at
        if e['event'] == 'end':
            check(request is None and e['after'] == len(frames) - 1, 'bad stop')
            ended = True
            continue
        op = e['op']
        if e['event'] == 'request':
            check(request is None and e['after'] == len(frames) - 1, 'bad request origin')
            request = e
            arg, chords = e['argument'], e['chords']
            check((op == 'keys' and 1 <= len(chords) <= 8) or
                  (op in ('look', 'see', 'note', 'notes', 'break') and chords == []), 'bad request')
            if op == 'see':
                check(isinstance(arg, int) and 1 <= arg < len(frames), 'unavailable frame')
            elif op in ('keys', 'note'):
                check((op == 'keys' and arg is None) or
                      (isinstance(arg, str) and 0 < len(arg) <= 4000), 'bad annotation')
            else:
                check(arg is None, 'unexpected argument')
            if op == 'keys' and previous_view is not None:
                gap = at - previous_view
                if gap > 60:
                    long_gaps += gap
                elif arg:
                    annotated += gap
                else:
                    sample_seconds += gap
            continue
        check(e['event'] == 'issued' and request and op == request['op']
              and e['origin'] == request['after'], 'orphan issue')
        counts[op] += 1
        service += at - request['at']
        if op == 'keys':
            counts['taps'] += len(request['chords'])
            counts['bursts'] += len(request['chords']) > 1
            frames.extend(('tap', keys) for keys in request['chords'])
        elif op == 'look':
            frames.append(('capture', []))
        expected = len(frames) - 1
        frame = request['argument'] if op == 'see' else expected if op in ('keys', 'look') else None
        check(e['end'] == expected and e['frame'] == frame, 'wrong returned frame')
        previous_view = at if frame is not None else None
        if frame is not None:
            issued.add(frame)
        request = None
    check(start is not None, 'empty notebook')
    if closed:
        check(ended and request is None, 'missing end or last response')
        frames.append(('quit', []))
    result = dict(requests=sum(counts[k] for k in ('keys', 'see', 'look', 'note', 'notes', 'break')),
                  key_requests=counts['keys'], taps=counts['taps'], bursts=counts['bursts'],
                  unique_views=len(issued), reopens=counts['see'], breaks=counts['break'],
                  session_s=round(last - start, 3), estimate_s=round(sample_seconds, 3),
                  annotated_s=round(annotated, 3), service_s=round(service, 3),
                  over_minute_s=round(long_gaps, 3))
    return frames, issued, result


def validate_batch(events, entry, number, launch, kind, chord):
    tapped = kind == 'tap'
    order = ['selected', 'queued', 'dispatched'] + (['consumed'] if tapped else []) + ['driver_completed']
    ids = [f'{launch}.{number}.{i}' for i in range(len(chord))]
    check([e['event'] for e in events] == order, 'delivery order')
    check(all(e['launch'] == launch and e['batch'] == number and e['choice'] == f'c{number-1}'
              and e['key_ids'] == ids for e in [*events, entry]), 'orphan or repeated delivery')
    selected, done = events[0], events[-1]
    check(selected['protocol'] == 2 and selected['keys'] == chord and selected['kind'] == kind,
          'selection differs from player request')
    r = entry['receipt']
    check(r['launch'] == launch and r['batch'] == number and r['keys'] == chord
          and r['status'] == 'driver_completed' and r['sha256'] == done['frame'], 'receipt identity')
    check(not done['late'] and done['readiness'] == 'settled'
          and done['gate']['wait']['status'] == 'settled'
          and all(done['gate'][k] == r[k] for k in ('ui', 'stable', 'turn', 'pending', 'clock', 'fx')),
          'unsettled receipt')
    if tapped:
        consumed = events[-2]
        check(consumed['level'] == 'Unity keyboard only'
              and 0 <= consumed['down'] <= consumed['up'] <= r['clock'], 'unconfirmed key')
    return r


def audit(path):
    root = private(path.parent)
    _, _, s = backend(root)
    from player_sim import controls, pixels
    from player_sim.checkpoints import identity

    closed = s.read(path / 'closed.json')
    source, operator = s.read(root / 'source.json'), s.read(path / 'operator.json')
    check(source['game'] == operator['game'] and source['bridge'] == operator['bridge'] == BRIDGE,
          'source mismatch')
    for key, name in [('decisions', 'decisions.jsonl'), ('history', 'investigator/pad.jsonl'),
                      ('receipts', 'investigator/receipts.jsonl')]:
        check(s.file_hash(path / name) == closed[key], 'changed ' + key)
    check(s.file_hash(path / 'player/play.py') == operator['scripts']['play.py']
          and source['prepared_by'] == operator['scripts']['prepare.py'], 'changed interface')
    original = {'play.py', 'prepare.py', 'serve.py'}
    scripts = set(operator['scripts'])
    clones = original | {'clone_images.py'}
    check(scripts in (original, clones, clones | {'incoming.py'}), 'unknown collector')
    incoming = 'incoming.py' in scripts
    before_clones = []
    for name in scripts:
        check(s.file_hash(Path(__file__).with_name(name)) == operator['scripts'][name],
              'run audit alongside the original campaign scripts')
    start, exit_row = rows(path / 'launches.jsonl')
    info = start['info']
    launch = info['launch']
    check(re.fullmatch('[a-f0-9]{32}', launch) and start['run'] == path.name
          and start['event'] == 'start' and exit_row['event'] == 'exit'
          and exit_row['code'] == 0 and start['pid'] == exit_row['pid'], 'unclean exit')
    build = s.read(root / 'products.json')[operator['product']]
    check(start['build'] == build and build['game'] == source['game'] and info['muted']
          and info['bundle'] == build['bundle'] and info['bundle'].startswith('com.cavesofooo.discovery.')
          and [info['width'], info['height']] == [1280, 800], 'wrong build')
    directory = path / 'investigator' / launch
    ready = s.read(directory / 'ready')
    check(ready == dict(info, pid=start['pid']), 'not the launched player')
    projected, issued, result = timeline(rows(path / 'investigator/pad.jsonl'))
    check(len(projected) - 1 == closed['batches'], 'unrequested or missing input')
    check({p.name for p in (path / 'player').glob('*.png')} == {f'{n}.png' for n in issued},
          'unexpected player image set')
    log = iter(rows(path / 'decisions.jsonl'))
    history = iter(rows(path / 'investigator/receipts.jsonl'))
    seen, zones = set(), set()
    prior = None
    advanced = 0
    for number, (kind, keys) in enumerate(projected[1:], 1):
        if keys:
            check(parse(['+'.join(keys)], controls, number - 1)[2] == [controls.tap(*keys)],
                  'forbidden or malformed chord')
        events = [next(log) for _ in range(5 if keys else 4)]
        row = validate_batch(events, next(history), number, launch, kind, keys)
        check(s.read(directory / f'command.{number}') ==
              dict(launch=launch, batch=number, keys=keys, kind=kind), 'different native command')
        check(s.read(directory / f'done.{number}') == row, 'different native receipt')
        if keys:
            press = s.read(directory / f'input.{number}')
            consumption = events[-2]
            check(press['launch'] == launch and press['batch'] == number and press['keys'] == keys
                  and press['down'] == consumption['down'] and press['up'] == consumption['up']
                  and press['before']['sha256'] == consumption['before']
                  and s.file_hash(directory / f'before.{number}.png') == consumption['before'],
                  'native key or before image mismatch')
            if incoming and consumption['before'] == prior['sha256']:
                check(not (directory / f'before.{number}.png').samefile(directory / f'{number-1}.png'),
                      'linked input capture')
                before_clones.append(number)
            advanced += row['game'] == prior['game'] and row['tick'] > prior['tick']
        done = events[-1]
        raw, view = done['frame'], done['view']
        check(done['transform'] == pixels.VERSION and
              all(re.fullmatch('[a-f0-9]{64}', d) for d in (raw, view)), 'invalid image id')
        check(s.file_hash(directory / f'{number}.png') == raw, 'native frame changed')
        if (raw, view) not in seen:
            original = s.safe(path / 'frames' / (raw + '.png')).read_bytes()
            rendered = s.safe(path / 'views' / (view + '.png')).read_bytes()
            check(s.digest(original) == raw and s.digest(rendered) == view, 'changed image')
            pixels.verify(original, rendered, (1280, 800), version=done['transform'])
            seen.add((raw, view))
        if number in issued:
            check(s.file_hash(path / 'player' / f'{number}.png') == view, 'wrong published view')
        if row['zone'] and row['build']:
            zones.add(row['zone'])
        if kind == 'quit':
            check(identity(row) == identity(prior), 'shutdown mutated state')
        prior = row
    check(next(log, None) is None and next(history, None) is None, 'extra delivery')
    if incoming:
        check(closed['before_clones'] == before_clones and not any(directory.glob('.staging-*')),
              'incomplete input publication')
    save = closed['save']
    if save is not None:
        check(save['state'] == identity(prior) and Path(save['path']) == path / 'snapshot'
              and save['sha256'] == s.tree_hash(path / 'snapshot'), 'save changed')
    elapsed = datetime.fromisoformat(exit_row['utc']) - datetime.fromisoformat(start['utc'])
    check(elapsed.total_seconds() > 0, 'bad launch times')
    return dict(verified=True, game=operator['game'], **result,
                launch_s=round(elapsed.total_seconds(), 3), advanced_taps=advanced, zones=len(zones),
                batches=closed['batches'], distinct_images=len(seen), checkpoint=bool(save),
                receipts=closed['receipts'], decisions=closed['decisions'], notebook=closed['history'])


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('run', type=Path)
    parser.add_argument('--progress', action='store_true')
    opts = parser.parse_args()
    run = private(opts.run)
    if opts.progress:
        data = (run / 'investigator/pad.jsonl').read_bytes().splitlines(keepends=True)
        _, _, output = timeline((json.loads(r) for r in data if r.endswith(b'\n')), closed=False)
        output['verified'] = False
    else:
        output = audit(run)
    print(json.dumps(output, sort_keys=True))
