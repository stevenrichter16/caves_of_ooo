"""Compare chronological captures. Match by address and explicit XYZ fields.
Only the additive water supplies at three named hollows can change.
"""
from argparse import ArgumentParser
import csv
from pathlib import Path

SITES={"1.16.0":"western bend","9.16.0":"east fork","14.19.0":"lower shallows"}

def read(path):
    rows = path.read_text().splitlines()
    cells={}
    for x,y,z,*detail in csv.reader(rows[2:],delimiter="\t"):
        key=int(x),int(y),int(z)
        if key in cells: raise ValueError(f"Duplicate cell in {path}: {key}")
        cells[key]=detail
    return rows[0],cells

def check(original,current,site):
    base, prior=read(original)
    header, nextcells=read(current)
    if header!=base or prior.keys()!=nextcells.keys(): raise ValueError(f"{site} geometry changed")
    water=[]
    units=0
    for key,(b,o,t,a,owners) in nextcells.items():
        x,y,z=key
        parts=owners.split(",")
        pools=[s for s in parts if s.startswith("WaterPuddle:0:0:")]
        if pools and owners!=prior[key][-1] and site in SITES:
            if (z,b,o,t,a)!=(0,"0","0","","0") or len(pools)!=1 or len(parts)!=2 or not parts[0].startswith("Sand:") or parts[0].startswith("Sand:1:"):
                raise ValueError(f"{site} obstructed plate {key}")
            volume=int(pools[0].split(":")[-1])
            if volume<=0: raise ValueError(f"{site} empty new owner")
            units+=volume
            water.append((x,y))
            parts.remove(pools[0])
        if [b,o,t,a,",".join(parts)]!=prior[key]:
            raise ValueError(f"{site} changed {key} from {prior[key]} to {nextcells[key]}")
    if not water:
        return [site,len(prior),0,0,"-","-","-","-"]
    if units!=120: raise ValueError(f"{site} stock total {units}")
    points=set(water)
    queue=[water[0]]
    while queue:
        x,y=queue.pop()
        if (x,y) not in points: continue
        points.remove((x,y))
        queue.extend(((x-1,y),(x+1,y),(x,y-1),(x,y+1)))
    if points: raise ValueError(f"{site} isolated tips {points}")
    xs,ys=zip(*water)
    return [site,len(prior),len(water),units,round(sum(xs)/len(xs),2),round(sum(ys)/len(ys),2),
            f"{min(xs)}-{max(xs)}",f"{min(ys)}-{max(ys)}"]

if __name__=="__main__":
    parser=ArgumentParser()
    parser.add_argument("a",type=Path)
    parser.add_argument("b",type=Path)
    parser.add_argument("--all",action="store_true")
    args=parser.parse_args()
    files=sorted(args.b.glob("Overworld.*.tsv")) if args.all else [args.b/f"Overworld.{s}.tsv" for s in SITES]
    if args.all and {p.name for p in files}!={p.name for p in args.a.glob("Overworld.*.tsv")}:
        raise ValueError("Inconsistent inventory")
    print("address","total cells","wet cells","units","mean X","mean Y","columns","rows",sep="\t")
    for path in files:
        print(*check(args.a/path.name,path,path.stem.split(".",1)[1]),sep="\t")
