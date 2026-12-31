"""Inspect the *final* zone inventory. Output staging marks and a dry trial route."""
import argparse, csv, heapq
from collections import Counter
from pathlib import Path

directions = dict(zip("LRUD1379", ((-1,0),(1,0),(0,-1),(0,1),(-1,1),(1,1),(-1,-1),(1,-1))))
class Site:
    def __init__(self,path):
        self.addr=path.stem[10:]
        with path.open() as f:
            self.info = f.readline()[2:].strip().split()
            rows=csv.DictReader(f,delimiter='\t')
            self.at={(int(c['x']),int(c['y']),int(c['level'])):c for c in rows}
        self.ground={p[:2]:c for p,c in self.at.items() if not p[2]}
        assert len(self.ground)==2000 and len(self.at)==2000+int(self.info[-1] if len(self.info) in (1,8) and self.info[-1].isdigit() else 0),(self.addr,self.info)
        self.front=Counter()
        self.brains=set()
        for (x,y,z),cell in self.at.items():
            for entry in filter(None,cell['actors'].split(',')):
                name,reed,brain,volume=entry.split(':')
                self.front[name]+=1
                if brain=='1': self.brains.add((x,y,z))
    def dry(self,key):
        c=self.ground.get(key)
        return bool(c and not c['coating'] and c['blocked']=='0' and not c['inside']=='1' and not c['stair'] and
            not any(b in c['actors'] for b in ['Acid','MirePool','PeatBog','Fire','Flame','Trap']))
    def near(self,x,y):
        return min((p for p in self.ground if self.dry(p) and (*p,1) not in self.at),
                   key=lambda q:((q[0]-x)**2+(q[1]-y)**2,q))
    def describe(self,mark):
        return [self.addr,self.info[0] if len(self.info)>=7 else '-',*mark,
                sum(bool(c['coating']) for c in self.ground.values()),len(self.at)-2000,len(self.brains),
                *(self.front[t] for t in ('Reeds','VineWall','DeadTree','PeatBank','Duckboard','MirePool','PeatBog','StairsDown','BoatHookPost'))]
    def path(self,start,end):
        assert self.dry(start) and self.dry(end),(self.addr,start,end)
        heap=[(0,'',start)]
        closed=set()
        while heap:
            score,keys,p=heapq.heappop(heap)
            if p==end:return keys
            if p in closed:continue
            closed.add(p)
            for k,(dx,dy) in directions.items():
                q=(p[0]+dx,p[1]+dy)
                if q in closed or not self.dry(q):continue
                avoidance=any(abs(q[0]-x)<5 and abs(q[1]-y)<5 for x,y,z in self.brains if z==0)
                cost=10+int(dx!=0 and dy!=0)*3+4*int(self.ground[q]['approach']!='1')+15*int(avoidance)
                heapq.heappush(heap,(score+cost,keys+k,q))
        raise ValueError((self.addr,start,end))
    def map(self,x0=0,x1=80):
        print(' ',self.addr,self.info)
        print('  '+''.join(str(x//10) for x in range(x0,x1)))
        print('  '+''.join(str(x%10) for x in range(x0,x1)))
        def glyph(x,y):
            c=self.ground[x,y]; a=c['actors']
            if (x,y,0) in self.brains:return 'A'
            if (x,y,1) in self.at:
                if self.at[x,y,1]['actors']:return '$'
                return 'H' if c['stair'] else '='
            for n,l in [('StairsDown','>'),('Duckboard','+'),('Reeds','r'),('VineWall','W'),('PeatBank','P'),('DeadTree','Y'),('AcidPool','!'),('MirePool','~'),('WovenBasket','B')]:
                if n in a:return l
            if c['blocked']=='1':return '#'
            if ',' in a:return '*'
            if c['coating']:return ':'
            return '.' if c['approach']=='1' else ' '
        for y in range(25):print('%02d'%y+''.join(glyph(x,y) for x in range(x0,x1)))
        print([(p,c['stair'] or c['actors'].split(',')[-1].split(':')[0]) for p,c in self.at.items()
           if (p in self.brains or c['stair'] or (p[2] and c['actors']) or any(n in c['actors'] for n in ['WovenBasket','BoatHook','BogTaken','StairsDown']))])
def inventory(directory):
    return {s.addr:s for s in (Site(f) for f in sorted(Path(directory).glob('Overworld.*.tsv')))}
def main():
    p=argparse.ArgumentParser()
    p.add_argument('directory',type=Path)
    p.add_argument('maps',nargs='*')
    p.add_argument('--out',type=Path)
    p.add_argument('--trail',action='store_true',help="Plan the seed-65 six-address trail")
    p.add_argument('--tick',type=int,default=4310)
    args=p.parse_args()
    sites=inventory(args.directory)
    for name in args.maps:sites[name+'.0'].map()
    if not args.out:return
    args.out.mkdir(exist_ok=True)
    with (args.out/'census.tsv').open('w') as report, (args.out/'marks.tsv').open('w') as m:
        log=csv.writer(report,delimiter='\t',lineterminator='\n')
        log.writerow('address plan x y wet upper inhabitants reeds walls trunks peat boards mire bog stairs hooks'.split())
        for a,s in sites.items():
            x,y=s.near(40,12)
            log.writerow(s.describe((x,y)))
            print('s'+a[:-2].replace('.','_'),a,x,y,args.tick,sep='\t',file=m)
    if not args.trail: return
    for offset in [0,-1,1]:
        trip=[]
        for x in range(14,20):
            s=sites[str(x)+'.2.0']
            left=(0,int(s.info[3])+offset) if x!=14 else s.near(40,12)
            right=(79,int(s.info[4])+offset) if x!=19 else s.near(40,12)
            if x==14:start=left
            if x!=14:assert last==left[1]
            last=right[1]
            trip.append(s.path(left,right))
        keys='R'.join(trip)
        keys+=keys[::-1].translate(str.maketrans('LRUD1379','RLDU9731'))
        with (args.out/f'trek{offset}.tsv').open('w') as out:
            print('return','14.2.0',*start,args.tick,keys,4,18,sep='\t',file=out)
if __name__=='__main__':main()
