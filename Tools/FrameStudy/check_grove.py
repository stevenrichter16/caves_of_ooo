"""Run on one or both output folders to verify input, position, tick, dimensions and frame count."""
import csv,struct,sys
from pathlib import Path

steps = {'Numpad1':(-1,1), 'Numpad3':(1,1), 'Numpad9':(1,-1), 'RightArrow':(1,0), 'LeftArrow':(-1,0), 'DownArrow':(0,1), 'UpArrow':(0,-1)}
def check_capture(path):
    assert (path/'done').is_file(), f"Missing {path}/done"
    for phase,initial in [('day',3010),('night',9010)]:
        rows=list(csv.DictReader((path/(phase+'.csv')).open()))
        assert len(rows)==384, f'Expected 384 {phase} trace rows, got {len(rows)}'
        x,y,commands=35,13,0
        for n,r in enumerate(rows):
            assert int(r['frame'])==n
            if r['key']!='None':
                dx,dy=steps[r['key']]
                x+=dx;y+=dy;commands+=1
            assert (int(r['x']),int(r['y']))==(x,y), f"Unexpected {phase} player position at {r}. Wanted {x},{y}."
            assert int(r['tick'])==initial+commands*10, f"Unexpected tick at {phase} {r}"
        assert (commands,x,y)==(28,35,13)
        files=sorted((path/phase).glob('*.png'))
        frames=[12,119,188,367] if len(files)==4 else range(384)
        assert [f.name for f in files]==[f'{n:04d}.png' for n in frames], f'Missing {phase} images'
        for f in files:
            with f.open('rb') as fp:
                assert struct.unpack('>II',fp.read(24)[16:24])==(1920,1080),f
        print(f'{path.name} {phase} OK, {len(files)} PNGs at 1920x1080, 28 moves, 384 trace rows, ending at ({x},{y}) tick {r["tick"]}')
paths=[Path(p) for p in sys.argv[1:]]
for path in paths:
    check_capture(path)
for a,b in zip(paths,paths[1:]):
    for phase in ('day','night'):
        name=phase+'.csv'
        assert (a/name).read_bytes()==(b/name).read_bytes(), f'Trace differs for {phase}'
    print(f'{a.name} and {b.name} traces identical')
