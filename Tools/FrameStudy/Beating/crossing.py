"""Plan reversible low walks from the unlabelled numerical player inventory.
The game still receives ordinary movement keys. Report actual, not planned, seams.
"""
from pathlib import Path
from heapq import heappush, heappop
import csv
import sys

JOURNEY = ["19.12.0","19.13.0","19.14.0","18.14.0","17.14.0","16.14.0"]
KEYS = {"D":(0,1),"L":(-1,0),"R":(1,0),"U":(0,-1),
        "1":(-1,1),"3":(1,1),"7":(-1,-1),"9":(1,-1)}
BACK = dict(zip("DLRU1379","URLD9731"))


class Ground:
    def __init__(self, directory, address):
        self.name=address
        with (Path(directory)/f"Overworld.{address}.tsv").open() as f:
            mark=f.readline().split()
            self.form=mark[1]
            self.focus=tuple(map(int,mark[2:4]))
            west,east,north,south=map(int,mark[4:8])
            self.gates={"L":(0,west),"R":(79,east),"U":(north,0),"D":(south,24)}
            self.tiles={(int(r["x"]),int(r["y"])): r for r in csv.DictReader(f,delimiter="\t") if r["level"]=="0"}

    def dry(self, cell):
        tile=self.tiles.get(cell)
        return bool(tile and tile["blocked"]=="0" and
                    not any(thing in tile["actors"] for thing in ("BrinePool","OilSeep","OilSlick")))

    def route(self, start, finish, booked=True):
        if not self.dry(start) or not self.dry(finish):
            raise ValueError((self.name,start,finish,"obstruction"))
        todo=[(0,0,start,"")]
        costs={}
        while todo:
            cost,_,(x,y),path=heappop(todo)
            if (x,y)==finish:
                return path
            if (x,y) in costs: continue
            costs[x,y]=cost
            for key,(dx,dy) in KEYS.items():
                dest=(x+dx,y+dy)
                if dest in costs or not self.dry(dest): continue
                if dx and dy and (not self.dry((x+dx,y)) or not self.dry((x,y+dy))): continue
                approach=self.tiles[dest]["approach"]=="1"
                effort=100+(8 if dx and dy else 0)+(100 if booked and not approach else 0)
                if path and key!=path[-1]: effort+=6
                heappush(todo,(cost+effort,len(path)+1,dest,path+key))
        raise ValueError((self.name,start,finish,"unreachable"))


def walk(directory, offset=0, return_trip=True):
    zones=[Ground(directory,a) for a in JOURNEY]
    start=(41,12)
    pos=start
    route=""
    outward="DDLLL"
    for i,key in enumerate(outward):
        board=zones[i]
        out=board.gates[key]
        into=zones[i+1].gates[BACK[key]]
        if key=="D":
            assert out[0]==into[0]
            out,into=(out[0]+offset,24),(into[0]+offset,0)
        else:
            assert out[1]==into[1]
            out,into=(0,out[1]+offset),(79,into[1]+offset)
        route+=board.route(pos,board.focus)+board.route(board.focus,out)+key
        pos=into
    route+=zones[-1].route(pos,zones[-1].focus)
    if return_trip:
        route+="".join(BACK[k] for k in route[::-1])
    return f"trip\t{JOURNEY[0]}\t{start[0]}\t{start[1]}\t3010\t{route}\t6\t16"


def inspect(file, directory=None, offset=0):
    records=list(csv.DictReader(Path(file).open(),delimiter="\t"))
    print("frame\tcommand\tdepart\tx\ty\tarrival\tx\ty\ttick\texact")
    crossings=[]
    expected=[]
    if directory:
        zones=[Ground(directory,a) for a in JOURNEY]
        for zone,via in zip(zones,"DDLLL"):
            (gx,gy)=zone.gates[via]
            mark=gx+offset if via=="D" else gy+offset
            expected.append((via,mark))
        expected.extend((BACK[key],pos) for key,pos in reversed(expected))
    for a,b in zip(records,records[1:]):
        if a["zone"]==b["zone"]: continue
        x,y=int(a["x"]),int(a["y"])
        u,v=int(b["x"]),int(b["y"])
        key=b["command"]
        good=bool(key in KEYS and a["level"]==b["level"]=="0"
                  and ((key=="D" and y==24 and v==0 and x==u)
                       or (key=="U" and y==0 and v==24 and x==u)
                       or (key=="L" and x==0 and u==79 and y==v)
                       or (key=="R" and x==79 and u==0 and y==v)))
        if expected:
            good=good and len(crossings)<len(expected) and (key,x if key in "DU" else y)==expected[len(crossings)]
        crossings.append((b["zone"].removeprefix("Overworld."),good))
        print(b["frame"],b["command"],a["zone"],x,y,b["zone"],u,v,b["tick"],good,sep="\t")
    first,last=records[0],records[-1]
    print(f"End {last['zone']} ({last['x']},{last['y']}) @ {last['tick']}",file=sys.stderr)
    if ([z for z,ok in crossings if ok]!=JOURNEY[1:]+JOURNEY[-2::-1]
        or not all(first[k]==last[k] for k in ("x","y","zone","level"))):
        sys.exit("Unmatched crossing or return")


if __name__=="__main__":
    arg=Path(sys.argv[1])
    if arg.is_dir():
        print(walk(arg,int(sys.argv[2]) if len(sys.argv)>2 else 0))
    else:
        inspect(arg,sys.argv[2] if len(sys.argv)>2 else None,int(sys.argv[3]) if len(sys.argv)>3 else 0)
