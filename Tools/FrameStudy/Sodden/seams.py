"""Validate the six-address walk by the recorded cells, including any time spent fighting."""
import argparse, csv
from pathlib import Path
from itertools import pairwise
from survey import directions

def inspect(folder, offset):
    with (folder/'return.tsv').open() as f:
        frames = list(csv.DictReader(f,delimiter='\t'))
    assert (folder/'return-back.png').is_file() and (folder/'done').read_text().strip()=='ok',folder
    keys = Path(__file__).with_name(f'trek{offset}.tsv').read_text().split('\t')[5]
    def pos(frame):
        assert frame['zone'].endswith('.2.0') and frame['level']=='0'
        assert frame['screen']=='1920x1080' and frame['camera']=='14.3438'
        return int(frame['zone'].split('.')[1]),int(frame['x']),int(frame['y'])
    assert pos(frames[0])==pos(frames[-1])==(14,40,12)
    centers = [18,15,18,18,16]
    transitions=[]
    action=0
    for a,b in pairwise(frames):
        site,x,y = pos(a)
        dest,u,v = pos(b)
        if (site,x,y)==(dest,u,v):continue
        assert int(b['action']) == action,(action,b)
        dx,dy=directions[keys[action]]
        assert ((dest-site)*80+u-x,v-y)==(dx,dy),('Unexpected step or fallback',action,a,b)
        if site!=dest:
            assert v==y==centers[min(site,dest)-14]+offset
            transitions.append((site,dest))
            print(offset,action,site,x,y,a['tick'],dest,u,v,b['tick'],sep='\t')
        action+=1
    assert action==len(keys) and transitions==list(pairwise((14,15,16,17,18,19,18,17,16,15,14)))

if __name__=='__main__':
    ap=argparse.ArgumentParser()
    for p in ('center','north','south'):ap.add_argument(p,type=Path)
    args=ap.parse_args()
    print('offset','action','from','x','y','tick','to','x','y','tick',sep='\t')
    for offset,folder in [(0,args.center),(-1,args.north),(1,args.south)]:inspect(folder,offset)
