"""Check pre-entry inventories and summarize the independent sight samples."""
from pathlib import Path
import argparse, csv
from collections import Counter, defaultdict

def rows(path):
    with path.open() as stream:
        return list(csv.DictReader(stream,delimiter="\t"))

def save(path,data):
    with path.open("w") as dest:
        table=csv.DictWriter(dest,fieldnames=list(data[0]),delimiter="\t",lineterminator="\n")
        table.writeheader()
        table.writerows(data)

def study(seed,base,final):
    a,b=Path(base),Path(final)
    pattern="Overworld.*.tsv"
    addresses=sorted(p.name for p in a.glob(pattern))
    if not addresses or addresses!=sorted(p.name for p in b.glob(pattern)):
        raise ValueError((seed,"different worlds"))
    for zone in addresses:
        if (a/zone).read_bytes()!=(b/zone).read_bytes():raise ValueError((seed,zone,"changed inventory"))
    access=rows(b/"access.tsv")
    failures=[s for s in access if s["check"]!="True"]
    if failures: raise ValueError(failures[:8])
    data=rows(b/"bearings.tsv")
    print(seed,len(addresses),"identical inventories",len({r["zone"] for r in data}),"eligible",len(access),"access checks")
    print("Work",Counter((r["role"],r["level"]) for r in access))
    groups=defaultdict(dict)
    for sample in data:
        if sample["seed"]!=seed or int(sample["length"])!=len(sample["path"]):raise ValueError(sample)
        key=sample["zone"],sample["edge"]
        if sample["method"] in groups[key]: raise ValueError(key)
        groups[key][sample["method"]]=sample
    review=[]
    for key,walks in groups.items():
        if set(walks)!={"planned","direct"}:raise ValueError(key)
        approach,direct=walks["planned"],walks["direct"]
        if any(approach[k]!=direct[k] for k in ["start","target","formation"]) or int(direct["length"])>int(approach["length"]):
            raise ValueError(key)
        # Fifteen squares is one conservative forward field on the flats.
        # Twelve in the second view allows three steps of early recognition.
        if all(int(v["nearGap"])>=15 and int(v["wideGap"])>=12 and
               int(v["framedInGap"])*2<int(v["nearGap"]) for v in walks.values()):
            review.extend([approach,direct])
    print(len(groups),"edges",len(review)//2,"pairs for visual review")
    stats=[]
    for form in sorted({r["formation"] for r in data}):
        for method in ("planned","direct"):
            series=[r for r in data if r["formation"]==form and r["method"]==method]
            stats.append(dict(seed=seed,formation=form,method=method,paths=len(series),
                distinct=sum(groups[r["zone"],r["edge"]]["planned"]["path"]!=groups[r["zone"],r["edge"]]["direct"]["path"] for r in series),
                moves=sum(int(r["length"]) for r in series),occupied=sum(int(r["occupied"]) for r in series),
                **{k:max(int(s[k]) for s in series) for k in ("nearGap","wideGap","screenGap")}))
    return review,stats

if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("folders",nargs="+",help="seed=original_inventory,candidate_scout")
    parser.add_argument("--out",type=Path,required=True)
    args=parser.parse_args()
    reviews,summary=[],[]
    for pair in args.folders:
        seed,paths=pair.split("=",1)
        review,stats=study(seed,*paths.split(","))
        reviews+=review
        summary+=stats
    args.out.mkdir(parents=True,exist_ok=True)
    if reviews:save(args.out/"Questions.tsv",reviews)
    save(args.out/"Measures.tsv",summary)
