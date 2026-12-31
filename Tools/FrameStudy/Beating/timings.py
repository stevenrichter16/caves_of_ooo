"""Analyze the desert FrameStudy player. Positional changes are counted per
frame including a stair transition. Entry is recorded before the idle delay.
Reject different hardware, camera marks, levels, ticks or route lengths.
"""
import argparse
from collections import Counter, defaultdict
import csv
from difflib import unified_diff
from math import ceil
from pathlib import Path
import re
from statistics import median

MOVES = dict(zip("LRUD1379", ((-1,0),(1,0),(0,-1),(0,1),(-1,1),(1,1),(-1,-1),(1,-1))))
SECTIONS = ("InputMs", "TurnsMs", "ZoneMs", "PaintMs", "FovMs", "LightMs", "BaseCellsMs",
            "EnvironmentMs", "AirMs", "ActorsMs", "CellMs", "UpperMs", "threadBytes", "cells", "envWrites")
HEADER = ["build", "trial", "route", "phase", "frames", "median", "p95", "p99", "worst", "over16.67", "over33.33"]

def read_table(path):
    with path.open() as source:
        return {t[0]: (t[1], int(t[2]), int(t[3]), int(t[4]), t[5]) for t in csv.reader(source, delimiter="\t") if t}

def expected(take):
    _, x, y, tick, route = take
    points=[(tick,x,y)]
    for step in route:
        dx,dy=MOVES[step]
        x,y,tick=x+dx,y+dy,tick+10
        points.append((tick,x,y))
    return points

def verify(where, got, want):
    if got != want:
        delta="\n".join(unified_diff(list(map(str,want)),list(map(str,got)),n=1,lineterm=""))
        raise SystemExit(f"{where} mismatched data. Excluded.\n{delta[:920]}")

def stats(times):
    ordered=sorted(times)
    def pct(p): return ordered[ceil(p*len(ordered))-1]
    return [len(times), *(f"{t:.3f}" for t in (median(ordered),pct(.95),pct(.99),ordered[-1])),
            sum(t>16.67 for t in ordered), sum(t>33.33 for t in ordered)]

def verify_fog(filename, log, states, require_change=False):
    # Tilemap matches alone do not exercise the separate last-seen sprite.
    # Fail closed on absent, partial, duplicate, malformed or reordered rows.
    records=[line for line in log.splitlines() if "[CompareHaze]" in line]
    pattern=r"\[CompareHaze\] ([\w-]+)-walk (\d+) bytes=(\d+) image=([a-f0-9]{32})\s*$"
    samples=[re.search(pattern,line) for line in records]
    if not samples or any(m is None for m in samples):
        raise SystemExit(f"Missing or malformed fog evidence in {filename}")
    masks=[m.groups() for m in samples]
    verify(filename,[(s,t,int(n)) for s,t,n,_ in masks],
           [(s,t,1280*600*4) for s,t,*_ in states])
    distinct=len({h for *_,h in masks})
    if require_change:
        per_route=defaultdict(set)
        for route,_,_,digest in masks:
            per_route[route].add(digest)
        for route,images in per_route.items():
            if len(images)<2:
                raise SystemExit(f"No change in remembered terrain during {route} in {filename}")
    return len(masks),sum(int(n) for _,_,n,_ in masks),distinct

def study(folder, table, compare, require_change=False):
    if (folder/"done").read_text().strip()!="ok": raise SystemExit(f"Incomplete study in {folder}")
    system=(folder/"system.txt").read_text().strip()
    if f"compare={compare}" not in system or "mode=Flat16x24" not in system:
        raise SystemExit(f"Wrong mode in {folder}: {system}")
    # Never compare a full-visibility trial to ordinary play. Legacy
    # records predate the reveal option and all use ordinary sight.
    system+=" sight="+("full" if (folder/"design.txt").is_file() else "ordinary")
    if require_change and (folder/"design.txt").is_file():
        raise SystemExit(f"Changing fog requires ordinary sight in {folder}")
    seed_path=folder/"seed.txt"
    if require_change and not seed_path.is_file():
        raise SystemExit(f"Missing world seed in {folder}")
    system+=" seed="+(str(int(seed_path.read_text())) if seed_path.is_file() else "unrecorded")
    marks=(folder/"marks.tsv").read_text().splitlines()
    verify(folder,[m.split("\t")[0] for m in marks],list(table))
    series=defaultdict(list)
    sections=[]
    traces={}
    for line in marks:
        name,zone,*p=line.split("\t")
        take=table[name]
        if (zone!="Overworld."+take[0] or tuple(map(int,p[:4]))!=(take[1],take[2],0,take[3])
            or p[-1]!="1920x1080" or float(p[-4])!=14.3438):
            raise SystemExit(f"Unexpected camera in {folder}: {line}")
        history=[]
        for phase in ("entry","idle","walk"):
            filename=folder/f"{name}-{phase}.csv"
            with filename.open() as stream:
                rows=csv.reader(stream)
                columns={key:i for i,key in enumerate(next(rows))}
                last=None
                count=0
                for row in rows:
                    dt=float(row[columns['frameMs']])
                    spot=(int(row[columns['tick']]),int(row[columns['x']]),int(row[columns['y']]),int(row[columns['level']]))
                    if phase=="walk" and spot!=last:
                        history.append(spot)
                        if last and last[1:]!=spot[1:]:
                            series[name,"move"].append(dt)
                            sections.append([name,*spot,dt,*[float(row[columns[k]]) for k in SECTIONS]])
                    last=spot
                    if phase=="entry" and count==0:
                        series[name,"cold"].append(dt)
                    series[name,phase].append(dt)
                    count+=1
                if count==0 or count>=12000 or phase=="entry" and count!=2:
                    raise SystemExit(f"Invalid length {count} for {filename}")
        verify(filename,[s[:3] for s in history],expected(take))
        traces[name]=history
    if compare:
        filename=folder.parent/(folder.name+"-player.log")
        log=filename.read_text(errors="replace")
        states=re.findall(r'\[ComparePaint\] phase=([\w-]+)-walk step=(\d+) maps=(\d+) cells=(\d+) mismatches=(\d+)',log)
        if any(int(n) or not int(m) or not int(c) for _,_,m,c,n in states):
            raise SystemExit(f"Paint discrepancy in {filename}")
        verify(filename,[(s,int(t)) for s,t,*_ in states],
               [(s,t) for s,v in table.items() for t in range(1,len(v[-1])+1)])
        print(f"{folder.name}, {len(states)} forced comparisons, {sum(int(s[3]) for s in states):,} tilemap cells, zero mismatches.")
        count,size,distinct=verify_fog(filename,log,states,require_change)
        print(f"{count} fog textures, {size:,} matching bytes, {distinct} distinct masks.")
    return (system,marks,traces), series, sections

def main():
    ap=argparse.ArgumentParser()
    ap.add_argument("--table",type=Path,default=Path(__file__).with_name("timing.tsv"))
    ap.add_argument("--compare",action="store_true")
    ap.add_argument("--changing-fog",action="store_true",
                    help="require ordinary sight, recorded seed and a changing fog mask on each route")
    ap.add_argument("--out",type=Path)
    ap.add_argument("samples",nargs="+",help="build=path, repeated for trials")
    args=ap.parse_args()
    if args.changing_fog and not args.compare: ap.error("--changing-fog requires --compare")
    table=read_table(args.table)
    base=None
    results=[HEADER]
    detail=[["build","trial","route","tick","x","y","level","frameMs",*SECTIONS]]
    pooled=defaultdict(list)
    trials=Counter()
    for item in args.samples:
        build,directory=item.split("=",1)
        folder=Path(directory)
        verified,data,sections=study(folder,table,args.compare,args.changing_fog)
        if base is None:
            base=verified
            print(base[0])
        verify(folder,verified,base)
        if args.compare: continue
        trials[build]+=1
        trial=trials[build]
        detail.extend([build,trial,*s] for s in sections)
        allzones=defaultdict(list)
        for (name,phase),times in list(data.items()):
            allzones["all",phase].extend(times)
        data.update(allzones)
        for (name,phase),times in data.items():
            results.append([build,trial,name,phase,*stats(times)])
            pooled[build,name,phase].extend(times)
    if args.compare: return
    for (build,name,phase),times in pooled.items():
        results.append([build,"all",name,phase,*stats(times)])
    for row in results:
        if row==HEADER or row[1]=="all" and row[2]=="all":
            print(*row,sep="\t")
    if args.out:
        args.out.mkdir(parents=True,exist_ok=True)
        for name,rows in (("frames",results),("movement",detail)):
            with (args.out/(name+".tsv")).open("w") as f:
                csv.writer(f,delimiter="\t",lineterminator="\n").writerows(rows)
        (args.out/"system.txt").write_text(base[0]+"\n"+"\n".join(base[1])+"\n")
if __name__=="__main__": main()
