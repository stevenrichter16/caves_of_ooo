"""Check separately recorded clear and occupied corners. Python 3.10+. Optional --repo also reads source PNGs."""
import argparse
import io
from functools import lru_cache
import json
import os
import re
import subprocess
import zipfile
from pathlib import Path

if (Path(__file__).resolve().parent/"_base.py").is_file():
    import _base as c
else:
    import check as c

CONTROL_DIGESTS = {
    "01NW": "82149e3986758607bf90aab33a099be4d059d62b966b421846e5e87c3994f7a1",
    "01SE": "9d26a265ff6c1e700b2de94d79d3dbe7a181dc05e4733e628ccfcb77f6ee2fbf",
    "02NW": "acade40062bfbd3132a08e2cdb0cf33aec3b5beeaab9d847b4d611dffe3b3f14",
    "02SE": "0a3d4d627110414727ff43e9688de3e7ad69bb85440e40f0c9c5b89615a6f19f",
    "03NW": "b0dd3f47998090f737fc7abeb631c5e90fa295d0613a10709fe9ab30f409286c",
    "03SE": "0fba0b35592cd4b7eec49ad1430ea684a6c6c475512b2133d9f442db270aadba",
    "04NW": "9e00dd7d4f15e926d23bd01fde35123773166307a1010b3538bfdd83dc973dac",
    "04SE": "26642e9af61f0d5c7dd861d8a93fc50dba8477105c5d6556821cc39d49466a62",
    "05NW": "f39e343b9b8bf6449b2266579eb2940b5e0dbdad3e3ed3c8900373646199caa9",
    "05SE": "f64ca38f9069c23d771b8d4a25fd6637c2284b0f686e46ebcf0fe423d573e127",
}
SHAPES = {"wildlife_followthrough": c.FOLLOW,
          "profile_glasspane_frog": c.ROOT+"WildlifeProfiles/profile_glasspane_frog.png",
          "wild_scorpion": c.ROOT+"Wildlife/Bodies/wild_scorpion.png"}
LABELS = {f"0{i}{d}" for i in range(1,6) for d in ("NW","SE")}


def images(repo, revision):
    from PIL import Image
    c.require(re.fullmatch("[0-9a-f]{40}",revision),"revision")
    for name,path in SHAPES.items():
        raw = subprocess.check_output(["git","-C",str(repo),"show",revision+":"+path],
                env=dict(os.environ,GIT_OPTIONAL_LOCKS="0",GIT_NO_LAZY_FETCH="1"))
        im = Image.open(io.BytesIO(raw)).convert("RGBA")
        if name == "wildlife_followthrough":
            c.require(im.size == (928,288),"expected 29 cel rows")
        yield name,im


def pixels(tile,masks,source=None,x0=0,y0=0):
    b = tile["body"]
    x,y,w,h = [int(b[k]) for k in ("x","y","w","h")]
    name = b["texture"]
    key = f"{name}/{x}/{y}/{w}/{h}"
    c.require(name in SHAPES and w in (16,32) and h in (24,32), "unsupported source "+name)
    c.require((tile["m10"],tile["m01"],tile["m11"]) == (0,0,1) and abs(tile["m00"]) == 1,
              "nonrigid participant")
    if source is not None and key not in masks:
        sheet = source[name]
        top = sheet.height-y-h
        c.require(x>=0 and top>=0 and x+w<=sheet.width and top+h<=sheet.height,"source bounds")
        alpha = sheet.crop((x,top,x+w,top+h)).getchannel("A").tobytes()
        bits = sum(1<<i for i,a in enumerate(alpha) if a == 255)
        masks[key] = format(bits,"x")
    bits = int(masks[key],16)
    c.require(0 < bits < (1 << (w*h)), "malformed mask")
    ox,oy = x0-w//2+16*tile["m03"],y0-h//2-16*tile["m13"]
    c.require(ox==round(ox) and oy==round(oy),"fractional pixel translation")
    return frozenset((int(ox)+(i%w if tile["m00"]==1 else w-1-i%w),int(oy)+i//w)
                     for i in range(w*h) if bits & (1<<i))


@lru_cache(maxsize=512)
def separation(actor,near):
    return min(abs(x-u)+abs(y-v) for x,y in actor for u,v in near)


def evaluate(cases,masks,source=None):
    pairs, takes, events = [], [], []
    c.require(bool(cases) and set(cases)<=LABELS,"case labels")
    for label,case in sorted(cases.items()):
        base = case["control"]
        c.require(c.sha(c.encode(base))==CONTROL_DIGESTS[label],label+" changed AR0 action")
        m = base["meta"]
        north = label.endswith("NW")
        mark = "V" if north else "H"
        name = "GlasspaneFrog" if north else "Scorpion"
        bx,by = (m["ax"],m["ty"]) if north else (m["tx"],m["ay"])
        c.require(m["label"] == label and c.decision(base)[0]=="hit",label+" expected damaging action")
        row = c.registration(m)[0]
        c.require(case["open"].get("1") and case["packed"].get("1"),label+" incomplete pair")
        first = {"open":"","packed":""}
        distances=[]
        for side in ("open","packed"):
            room = side=="open"
            expected = [True,True] if room else [not north,north]
            for key,shot in sorted(case[side].items(),key=lambda x:int(x[0])):
                tag = label if room else label+"Packed"+mark
                action = shot["action"]
                c.require(action["meta"]["label"]==tag, label+" label mismatch")
                fixed = dict(action,meta=dict(action["meta"],label=label))
                c.require(c.encode(fixed)==c.encode(base),tag+" gameplay or event mismatch against AR0")
                c.require(shot["flanks"]==[expected]*92,tag+" wrong flank state")
                data=[]
                rec = c.inspect(tag,int(key),shot,"hit",data,room)
                if rec["coverage"]=="complete" and not first[side]:
                    first[side]=key
                takes.append(dict(rec,side=side))
                if not room:
                    n = shot["neighbor"]
                    c.require((n["blueprint"],n["x"],n["y"])==(name,bx,by),tag+" wrong visitor")
                    c.require(len(n["frames"])==92 and all(f[0] is True for f in n["frames"]),tag+" lost visitor")
                    c.require({f[1] for f in n["frames"]}==set(range(len(n["tiles"]))),tag+" unused visitor tile")
                    held = n["tiles"][0]["key"]
                    c.require(held and all(t["key"] != held for t in shot["tiles"]),tag+" visitor shares attack tile")
                    for t in n["tiles"]:
                        b=t["body"]
                        frame = int(b["x"]/16)
                        sprite = "Live16x24 static GlasspaneFrog" if north else f"Scorpion {frame}"
                        texture = "profile_glasspane_frog" if north else "wild_scorpion"
                        c.require(t["key"]==held and 0 <= frame <= (0 if north else 4)
                                  and b["key"] and b["sprite"]==sprite and b["texture"]==texture
                                  and (b["x"],b["y"],b["w"],b["h"]) == (frame*16,0,16,24)
                                  and (t["m00"],t["m10"],t["m01"],t["m11"],t["m03"],t["m13"]) == (1,0,0,1,0,0),
                                  tag+" changed visitor or its position")
                for q in data:
                    i = q["sample"]
                    distance,overlap,visitor = "","",""
                    if not room:
                        other = n["tiles"][n["frames"][i][1]]
                        visitor = other["body"]["texture"]
                        if q["phase"] != "rest":
                            tile = shot["tiles"][shot["frames"][i][-1]]
                            actor = pixels(tile,masks,source)
                            near = pixels(other,masks,source,16*(bx-m["ax"]),24*(by-m["ay"]))
                            overlap = len(actor & near)
                            c.require(not overlap, f"{tag} sample {i} covers {overlap} bystander pixels")
                            distance = separation(actor,near)
                            distances.append(distance)
                    events.append(dict(q,visitor=visitor,sharedPixels=overlap,nearestManhattan=distance))
        pairs.append(dict(case=label,animal=m["id"],neighbor=name,bx=bx,by=by,row=row,
                          damage=base["result"]["damage"],records=len(base["records"]),events=len(base["events"]),
                          openTakes=len(case["open"]),occupiedTakes=len(case["packed"]),
                          measured=len(distances),nearestManhattan=min(distances),edgeTouches=distances.count(1),
                          openComplete=first["open"],occupiedComplete=first["packed"],actionSHA256=c.sha(c.encode(base))))
    return pairs,takes,events


def check(folder,repo=None,partial=False):
    index = json.loads((folder/"Index.json").read_bytes())
    c.require(index["control"] == c.CONTROL and index["frameFields"] == c.FRAME_FIELDS,"control identity")
    for name in ("Pairs.csv","Takes.csv","Submitted.csv","Corners.zip"):
        c.require(c.sha((folder/name).read_bytes())==index["sha256"][name],name+" changed")
    with zipfile.ZipFile(folder/"Corners.zip") as archive:
        c.require(sorted(archive.namelist())==["cases.json","masks.json"],"archive members")
        cases,masks = (json.loads(archive.read(k+".json")) for k in ("cases","masks"))
    product=evaluate(cases,masks)
    for name,data in zip(("Pairs.csv","Takes.csv","Submitted.csv"),product):
        c.require(c.table(data)==(folder/name).read_bytes(),name+" changed")
    if repo is not None:
        rebuilt={}
        evaluate(cases,rebuilt,dict(images(repo,index["candidate"])))
        c.require(rebuilt==masks,"source pixels disagree with recorded masks")
    occupied=[s for s in product[2] if s["sharedPixels"]!=""]
    print("Paired cases",len(cases),"candidate takes",len(product[1]),"occupied active samples",len(occupied))
    print("Missing windows",[(q["case"],q["take"],q["skipped"]) for q in product[1] if q["skipped"]])
    print("Closest opaque pixel centers in Manhattan distance",min(s["nearestManhattan"] for s in occupied))
    c.require(partial or set(cases)==LABELS,"incomplete study")


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo",type=Path)
    parser.add_argument("--partial",action="store_true")
    args=parser.parse_args()
    check(Path(__file__).resolve().parent,args.repo,args.partial)
