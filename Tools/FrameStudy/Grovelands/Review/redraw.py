"""Check full paint counters and match fog fingerprints across independent players.

Usage: python3 -B Review/redraw.py Redraw.tsv PATH1 PATH2 ...
Each path points to its own completed forced-render (COO_COMPARE) directory.
"""
import csv
from pathlib import Path
import re
import sys
from pair import need

base=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(base.parent / "Beating"))
from timings import read_table, study


def read(folder):
    table=read_table(base/'timing.tsv')
    need((folder/'exclusive.txt').read_text().strip()=='clear','Concurrent run',folder)
    mark,data,steps=study(folder,table,True,True)
    log=(folder.parent/(folder.name+'-player.log')).read_text(errors='replace')
    regular=r'\[ComparePaint\] phase=([\w-]+)-walk step=(\d+) maps=(\d+) cells=(\d+) mismatches=(\d+)'
    masks=r'\[CompareHaze\] ([\w-]+)-walk (\d+) bytes=(\d+) image=([0-9a-f]+)'
    checks=[]
    for (route,step,maps,cells,change),(name,turn,size,digest) in zip(
            re.findall(regular,log),re.findall(masks,log),strict=True):
        need(route==name and step==turn and int(cells)==int(maps)*2000 and change=='0',route,step)
        tick,x,y,level=mark[-1][route][int(step)]
        checks.append([route,step,tick,x,y,level,size,digest,maps,cells,change])
    probe=(folder.parent/'probe.txt').read_text().strip()
    code=(folder.parent/'commit.txt').read_text().strip()
    return (mark,probe),checks,code


def main(out,paths):
    baseline=rows=None
    header=['route','step','tick','x','y','level','fogBytes','image']
    for i,p in enumerate(paths,1):
        control,visit,revision=read(p)
        if baseline is None:
            baseline=control
            rows=[row[:8] for row in visit]
        need(baseline==control,'Different environment, camera, probe or movement',p)
        for row,entry in zip(rows,visit,strict=True):
            need(row[:8]==entry[:8],'Different movement or fog',p,entry)
            row.extend(entry[8:])
        header.extend(f"{i}_{revision[:9]}_{key}" for key in ('maps','cells','mismatches'))
    with out.open('w') as f:
        w=csv.writer(f,delimiter='\t',lineterminator='\n')
        w.writerow(header)
        w.writerows(rows)
    print('All',len(rows),'fog fingerprints agreed across',len(paths),'replays.')


if __name__=='__main__':
    main(Path(sys.argv[1]),list(map(Path,sys.argv[2:])))
