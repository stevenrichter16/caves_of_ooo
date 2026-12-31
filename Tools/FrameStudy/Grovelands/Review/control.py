"""Compare full screenshots on the control walk. Require matched game and camera.
Run with two controls.tsv take directories produced with COO_MAPS and COO_OBSERVE.
Reads the existing PNGs with Pillow and numpy. Does not modify the screenshots.
"""
import argparse
import csv
from pathlib import Path
import sys
import numpy as np
from PIL import Image
from pair import need, read


def rgb(path):
    with Image.open(path) as source:
        rgb = np.array(source.convert("RGB"), dtype=np.int16)
    need(rgb.shape == (1080,1920,3) and rgb.mean() > 4, "Transition screen",path)
    return rgb


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("before",type=Path)
    ap.add_argument("after",type=Path)
    args = ap.parse_args()
    writer = csv.writer(sys.stdout,delimiter="\t",lineterminator="\n")
    writer.writerow(["route","zone","frame","tick","x","y","level","changedPixels",
                     "over4","maxChannel","x0","y0","x1","y1","before","after"])
    with (args.before/"marks.tsv").open() as tab:
        order = [r["name"] for r in csv.DictReader(tab,delimiter="\t")]
    need(order==["nave","bog","wall","dune","court","night"],"Use controls.tsv")
    for name in order:
        def frames(folder):
            return sorted(p.name for p in folder.glob(name+"-????.png"))
        shots = frames(args.before)
        need(len(shots)>4 and shots==frames(args.after),"Different samples",name)
        for shot in shots:
            k = int(Path(shot).stem[-4:])
            p, first, a = read(args.before,name,k)
            q, second, b = read(args.after,name,k)
            need(a==b, "Different visits",name)
            delta = np.abs(rgb(p)-rgb(q)).max(axis=-1)
            ys,xs = np.nonzero(delta)
            box = [xs.min(),ys.min(),xs.max(),ys.max()] if xs.size else [""]*4
            row = a["frame"]
            writer.writerow([name,row["zone"],k,row["tick"],row["x"],row["y"],row["level"],
                             xs.size, (delta>4).sum(), delta.max(),*box,first[:9],second[:9]])


if __name__=="__main__":
    main()
