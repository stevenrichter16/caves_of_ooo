"""Check one fresh player per pool walk or flask drawdown, off the timing path."""
import argparse
import csv
import re
from pathlib import Path


def require(ok, message):
    if not ok:
        raise ValueError(message)


def rows(path):
    with path.open() as f:
        return list(csv.DictReader(f, delimiter='\t'))


def verify(base, name, line, ordinary=False):
    address, x, y, tick, keys, spacing, hold = line
    root = base/name
    require((root/'done').is_file() and (root/'seed.txt').read_text().strip()=='65', f'Incomplete {root}')
    marks = rows(root/'marks.tsv')
    require(len(marks)==1, f'Use one fresh life per walk in {root}')
    mark = marks[0]
    require([mark[k] for k in ('name','zone','x','y','tick','camera','screen','level')] ==
            [name,'Overworld.'+address,x,y,tick,'14.3438','1920x1080','0'], f'Wrong mark in {root}')
    require((root/'design.txt').is_file()!=ordinary, f'Wrong sight in {root}')
    if not ordinary:
        require(mark['visible']=='2000', f'Unverified sight in {root}')
    else:
        require(0<int(mark['visible'])<=2000, f'No visible terrain in {root}')
    require(mark['rain']==str(tick=='3010'), f'Unexpected weather in {root}')
    log = (base/(name+'-player.log')).read_text(errors='replace')
    require('Initializing Metal device caps' in log and 'Exception:' not in log and
            'Shader error' not in log, f'Player error in {root}')
    clock = re.findall(r'\[SoddenClock\] '+re.escape(name)+r' frames=(\d+) fps=(24|60) ',log)
    require(len(clock)==1, f'Missing capture clock in {root}')
    frames, rate = map(int, clock[0])
    x, y, tick, spacing, hold = map(int, (x, y, tick, spacing, hold))
    def at(units):
        return (units*rate+12)//24
    expected = {at(hold+spacing*i): key for i,key in enumerate(keys)}
    take = rows(root/(name+'.tsv'))
    require(len(take)==frames==at(hold*2+spacing*len(keys)), f'Short take in {root}')
    for i, r in enumerate(take):
        key=expected.get(i,'-')
        x += (key=='R')-(key=='L')
        y += (key=='D')-(key=='U')
        if key in 'UDLR':
            tick += 10
        require((int(r['frame']),r['command'],int(r['x']),int(r['y']),int(r['tick']),r['level']) ==
                (i,key,x,y,tick,'0'), f'Walk blocked or input changed in {root} on frame {i}')
        require(all(r[k]==mark[k] for k in ('zone','camera','screen','rain')),
                f'Unexpected view or weather in {root} at {i}')
    if 'v' in keys:
        readings=re.findall(r'\[Drawdown\] '+re.escape(name)+r' (\d+) (.) (\S+) (\S+) (\d+) (\d+) (\S+)',log)
        require([int(r[0]) for r in readings]==[0,*expected,frames-1], f'Missing action in {root}')
        left=90
        entered=set()
        underfoot='U' in keys and keys.index('U')<keys.rindex('v') and 'D' not in keys[:keys.rindex('v')]
        for frame, key, cell, source, remaining, carried, film in readings:
            if key=='v':
                require(cell==(source if underfoot and left<=18 else '53,6') and left>0,
                        f'Wrong approach to {source}')
                left=max(0,left-12)
            require(source=='53,5' and film=='brine:2147483647' and
                    (int(remaining),int(carried))==(left,90-left), f'Unbalanced draw at {root} frame {frame}')
            row=take[int(frame)]
            require(cell==row['x']+','+row['y'] and key==row['command'], f'Wrong trace at {frame}')
            if cell==source:
                entered.add(left)
        require(entered==({0,6,18} if underfoot else {0,6}) and left==0, f'Missing near-empty or empty walk in {root}')
    return marks,take


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('table', type=Path)
    parser.add_argument('before', type=Path)
    parser.add_argument('after', type=Path)
    parser.add_argument('--ordinary', action='store_true')
    args = parser.parse_args()
    require(args.before.resolve()!=args.after.resolve(), 'Two independent runs required')
    with args.table.open() as f:
        takes = list(csv.reader(f,delimiter='\t'))
    require(takes and len({r[0] for r in takes})==len(takes), 'Missing or ambiguous rows')
    require((args.before/'probe.sha1').read_bytes()==(args.after/'probe.sha1').read_bytes(),'Different probes')
    for name, *config in takes:
        a=verify(args.before,name,config,args.ordinary)
        b=verify(args.after,name,config,args.ordinary)
        require(a==b, f'Different presentation trace in {name}')
        print(f'{name}\t{len(a[1])} frames matched')


if __name__=='__main__':
    main()
