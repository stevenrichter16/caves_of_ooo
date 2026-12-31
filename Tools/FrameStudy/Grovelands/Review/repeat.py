"""Cross-build changes at stable pixels, alongside two same-build controls.

Takes are exact repetitions of controls.tsv, including actors, sight and camera.
No spatial search, registration, time offset, filtering or error threshold.
"""
import argparse
import csv
from pathlib import Path
import sys

import numpy as np
from control import rgb
from pair import need, read


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("old",type=Path)
    ap.add_argument("new",type=Path)
    ap.add_argument("first")
    ap.add_argument("second")
    opt=ap.parse_args()
    folders=[build/s for build in (opt.old,opt.new) for s in (opt.first,opt.second)]
    need(len(set(d.resolve() for d in folders))==4,"Need four independent walks")
    reader=csv.DictReader((folders[0]/"marks.tsv").open(),delimiter="\t")
    names=[r["name"] for r in reader]
    need(names==["nave","bog","wall","dune","court","night"],"Use controls.tsv")
    writer=csv.writer(sys.stdout,delimiter="\t",lineterminator="\n")
    writer.writerow(["name","frame","baseline","candidate","oldRepeat","newRepeat",
                     "firstPair","secondPair","stableTested","stableChanged","stableMaxChannel","stableOver4"])
    for name in names:
        frames=[sorted(p.name for p in folder.glob(name+"-????.png")) for folder in folders]
        need(len(frames[0])>4 and all(v==frames[0] for v in frames),"Different frames",name)
        for file in frames[0]:
            k=int(Path(file).stem[-4:])
            records=[read(f,name,k) for f in folders]
            need(all(r[2]==records[0][2] for r in records),"Different plays",name,k)
            rev=[r[1] for r in records]
            need(rev[0]==rev[1]!=rev[2]==rev[3],"Different builds",rev)
            a,b,c,d=[rgb(r[0]) for r in records]
            ab=np.any(a!=b,axis=2)
            cd=np.any(c!=d,axis=2)
            stable=~(ab|cd)
            pair=np.max(np.abs(a-c),axis=2)
            residual=pair[stable]
            writer.writerow([name,k,rev[0][:9],rev[2][:9],ab.sum(),cd.sum(),
                             (pair!=0).sum(),np.any(b!=d,axis=2).sum(),stable.sum(),
                             (residual!=0).sum(),residual.max(initial=0),(residual>4).sum()])


if __name__=="__main__":
    main()
