"""Check matched first visits and returns including every input, camera and level.

python3 -B Review/walks.py first second out.tsv dawn high dusk dark rain controls ...
Use one folder per named group. Only for takes with maps, normal sight and COO_OBSERVE.
The walk order in the input sheet matters for NPC state. Never join shots from two games.
"""
import argparse
import csv
from pathlib import Path
from pair import need, read

here = Path(__file__).resolve().parents[1]
hours = ('dawn','high','dusk','dark','rain')


def schedule(group):
    table = "hours" if group in hours else group
    with (here / (table+".tsv")).open() as file:
        for row in csv.reader(file,delimiter="\t"):
            if not row or row[0].startswith("#") or row[0]=="name":
                continue
            if group not in hours or row[0].endswith("-"+group):
                yield row


def turns(folder,name,keys,interval,hold):
    with (folder / (name+".tsv")).open() as file:
        steps = list(csv.DictReader(file,delimiter="\t"))
    def at(t):
        return (60*t+12)//24
    need(len(steps)==at(2*hold+interval*len(keys)), "Wrong length",folder,name,len(steps))
    due = {at(hold+interval*i):c for i,c in enumerate(keys)}
    for i,s in enumerate(steps):
        need(s["frame"]==str(i) and s["command"]==due.get(i,"-"),"Wrong input",name,i)
        need(s["screen"]=="1920x1080" and s["camera"]=="14.3438","Reframed",name,i)
    def pos(step):
        return tuple(step[k] for k in ("zone","x","y","level"))
    changed = [(a,b) for a,b in zip(steps,steps[1:]) if a["tick"]!=b["tick"]]
    return (len(steps),len(changed),sum(pos(a)!=pos(b) for a,b in changed),
            sum(a["zone"]!=b["zone"] for a,b in changed),sum(a["level"]!=b["level"] for a,b in changed),
            *pos(steps[-1]),steps[-1]["tick"])


def group_rows(old,new,group):
    folder,_,route = group.partition(":")
    left,right=old/folder,new/folder
    group = route or group
    order=list(schedule(group))
    with (left/"marks.tsv").open() as file:
        marks=list(csv.DictReader(file,delimiter="\t"))
    need(marks and [m["name"] for m in marks]==[r[0] for r in order],"Order",group)
    # read() hashes *all* prior visits, including the trace for each input and
    # the map from first arrival. Do this once per group.
    name=order[0][0]
    _,before,a=read(left,name,"start")
    _,after,b=read(right,name,"start")
    if a!=b:
        diff=[k for k in a["files"].keys() | b["files"].keys() if a["files"].get(k)!=b["files"].get(k)]
        raise ValueError(f"Unmatched run {group} {diff}")
    for m,r in zip(marks,order):
        name,zone,x,y,tick,keys,*times=r
        need((m["zone"],m["x"],m["y"],m["level"],m["tick"])==("Overworld."+zone,x,y,"0",tick),m)
        need(m["camera"]=="14.3438" and m["screen"]=="1920x1080",m)
        info=turns(right,name,keys,*map(int,times)) if keys!="-" else [""]*10
        yield [group,name,a["seed"],zone,x,y,tick,m["season"],m["rain"],m["visible"],*info,
               before[:9],after[:9],a["files"].get(name+".tsv",""),a["files"]["player"]]


def main():
    ap=argparse.ArgumentParser()
    for label in ("before","after","out"):
        ap.add_argument(label,type=Path)
    ap.add_argument("groups",nargs="+")
    args=ap.parse_args()
    rows=[]
    for group in args.groups:
        rows.extend(group_rows(args.before,args.after,group))
    with args.out.open("w") as f:
        writer=csv.writer(f,delimiter="\t",lineterminator="\n")
        writer.writerow(["table","name","seed","zone","x","y","tick","season","rain","visibleAtStart",
                         "frames","turnChanges","steps","crossings","climbs","endZone","endX","endY",
                         "endLevel","endTick","first","second","inputsCameraTimeSHA256","actorsAndBagGroupSHA256"])
        writer.writerows(rows)
    print(len(rows),"matched takes",*[sum(int(r[i] or 0) for r in rows) for i in range(10,15)],
          "frames, turn changes, steps, zone changes, level changes")


if __name__=="__main__":
    main()
