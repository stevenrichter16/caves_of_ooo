"""Explain the movement frames already admitted by score.py.

Pass the output directory and exactly the same label=directory arguments as
for score.py. Match coordinates, ticks, order and measured duration before
joining the nested samples and the boundaries of the exclusive leases.
"""
from collections import defaultdict
import csv
from datetime import datetime
from pathlib import Path
from statistics import median
import sys
from pair import need


def read(p, sep="\t"):
    with p.open() as f:
        return list(csv.DictReader(f,delimiter=sep))


def save(p,rows):
    with p.open("w") as f:
        writer=csv.DictWriter(f,fieldnames=list(rows[0]),delimiter="\t",lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)


def gather(root,folders):
    moves=read(root/"movement.tsv")
    runs=read(root/"runs.tsv")
    marks=read(root/"marks.tsv")
    need(len(runs)==len(folders),"Different number of runs")
    samples=[]
    times=[]
    for run,location in zip(runs,folders):
        label,src=location.split("=",1)
        p=Path(src)
        need((label,p.name)==(run["build"],run["folder"]),run)
        need((p.parent/"probe.txt").read_text().strip()==run["probe"],"Different probe")
        need((p.parent/"commit.txt").read_text().strip()==run["revision"],"Different product")
        status=(p/"exclusive.txt").read_text().strip()
        t0,t1=((p/name).read_text().strip() for name in ("start","end"))
        need(status=="clear" and datetime.fromisoformat(t0)<datetime.fromisoformat(t1),run)
        times.append(dict(build=label,trial=run["trial"],start=t0,end=t1,status=status))
        for mark in marks:
            name=mark["name"]
            score=[r for r in moves if (r["build"],r["trial"],r["route"])==(label,run["trial"],name)]
            data=read(p/(name+"-walk.csv"),",")
            changed=[]
            last=mark
            for r in data:
                if any(last[key]!=r[key] for key in ("x","y","level")):
                    changed.append((r,last["level"]!=r["level"]))
                last=r
            need(len(score)==len(changed),label,p.name,name,len(score),len(changed))
            for i,(verified,(frame,stairs)) in enumerate(zip(score,changed),1):
                for k in ("tick","x","y","level","frameMs","ZoneMs","TurnsMs","EnvironmentMs"):
                    need(float(verified[k])==float(frame[k]),k,name,verified[k],frame[k])
                row=dict(build=label,trial=run["trial"],route=name,index=i,climb=int(stairs))
                for k in ("tick","x","y","level","frameMs","InputMs","TurnsMs","ZoneMs","StepMs",
                          "FovMs","LightMs","PaintMs","EnvironmentMs","CellMs","UpperMs","FogMs",
                          "CatalogMs","AirMs","SidebarMs","lastGpuMs","threadBytes","baseCount",
                          "catalogCount","cells","envWrites","full","partial"):
                    row[k]=float(frame[k]) if k.endswith("Ms") else int(frame[k])
                samples.append(row)
    for a,b in zip(times,times[1:]):
        need(datetime.fromisoformat(a["end"])<=datetime.fromisoformat(b["start"]),"Check trial order")
    save(root/"exclusive.tsv",times)
    return samples


def explain(rows):
    groups=defaultdict(list)
    for r in rows:
        tag=r['build']
        groups[tag,"all"].append(r)
        groups[tag,r["route"]].append(r)
        groups[tag,"stairs" if r["climb"] else "flat"].append(r)
        if r["frameMs"]>16.67:
            groups[tag,"over16"].append(r)
        if r["frameMs"]>33.33:
            groups[tag,"over33"].append(r)
    summary=[]
    for (name,scope),subset in groups.items():
        r=dict(build=name,route=scope,n=len(subset),
               over16=sum(x["frameMs"]>16.67 for x in subset),
               over33=sum(x["frameMs"]>33.33 for x in subset),
               fullPasses=sum(x["full"] for x in subset))
        for field in list(subset[0])[9:-2]:
            r[field]=round(median(x[field] for x in subset),4)
        summary.append(r)
    return summary


if __name__=="__main__":
    out=Path(sys.argv[1])
    data=gather(out,sys.argv[2:])
    save(out/"sections.tsv",explain(data))
    long=sorted([r for r in data if r["frameMs"]>33.33],key=lambda r:-r["frameMs"])
    if long:
        save(out/"long.tsv",long)

