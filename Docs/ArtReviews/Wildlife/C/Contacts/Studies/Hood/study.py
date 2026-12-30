"""Render source projections and mask checks. Only writes alongside this script."""
from pathlib import Path
from functools import lru_cache
import csv
import math
import re
import sys

from PIL import Image, ImageOps
from reference import ROUTES, SIZE, SAMPLES, OUT, pick
import landing

PROJECT = Path(sys.argv[1]).resolve()
WILD = PROJECT / "Tools/Live16x24/Wildlife"
LIVE = PROJECT / "Assets/Resources/Sprites/Live16x24"
sys.path[:0] = [str(WILD), str(WILD / "Profiles")]
import build
import waders

FROG = "Reedfrog-Marsh"
SKINS = ("Reedfrog", FROG, "Reedfrog-Marsh-Night")
CONTACTS = (8, 11, 18, 19)
# Observed marsh colors in CR5 15S sample 18. The interaction rim is approximate.
LIT = {"#": (9,22,27), "m": (100,141,72), "h": (141,130,68), "g": (21,64,49),
       "w": (141,144,110), "o": (124,77,28), "l": (43,109,70), "f": (81,114,38),
       "s": (13,32,34), "c": (127,100,50)}
RIM = (103,143,117)
NEAR = ((-1,0),(1,0),(0,-1),(0,1))


def save_table(name, rows):
    with (OUT / name).open("w", newline="") as fp:
        out = csv.DictWriter(fp, fieldnames=rows[0], lineterminator="\n")
        out.writeheader()
        out.writerows(rows)


def centered(im):
    result = Image.new("RGBA", (32,32))
    result.paste(im, (8,4))
    return result


def pixels(im):
    px = im.load()
    return {(x,y): px[x,y] for x in range(im.width) for y in range(im.height)
            if px[x,y][3] >= 128}


def move(m, dx, dy):
    return {(x+dx, y+dy) for x,y in m}


def flip(im, reflected):
    return ImageOps.mirror(im) if reflected else im


def connected(m):
    left = set(m)
    queue = [left.pop()]
    while queue:
        x,y = queue.pop()
        for dx,dy in NEAR:
            q = x+dx, y+dy
            if q in left:
                left.remove(q)
                queue.append(q)
    return not left


BODIES = {key: centered(body) for key, body in build.resident_bodies()}
FOOTPRINT = set().union(*(set(pixels(flip(b, m))) for b in BODIES.values() for m in (0,1)))
FORE = {rgb:LIT[key] for key,rgb in waders._palette(BODIES[FROG],waders._SODDEN).items()}


@lru_cache(None)
def neighbors(dx):
    # Both reflections of all ten C bodies in each of the other seven cells.
    return set().union(*(move(FOOTPRINT,16*u,24*v) for u in (-1,0,1) for v in (-1,0,1)
                         if (u,v) not in ((0,0),(dx,1))))


@lru_cache(None)
def peat(hurt):
    text = (PROJECT / "Assets/Scripts/Presentation/Rendering/PeatWorksFigures.cs").read_text()
    rows = re.findall('"([.#a-z]{16})"', text.split('string[] Hood')[1].split('};')[0])
    colors = {k:(*bytes.fromhex(code),255) for k,code in
              re.findall("'(.)' => 0x([a-f0-9]{6})",text)}
    assert len(rows) == 24
    im = Image.new("RGBA", (16,24))
    for j, row in enumerate(rows):
        for i, key in enumerate(row):
            if key != ".":
                xy = (i-1,j+2) if hurt and j < 15 else (i,j)
                im.putpixel(xy, colors[key])
    if hurt:
        for x,y,c in ((10,3,"o"),(12,5,"f"),(14,4,"r")):
            im.putpixel((x,y), colors[c])
    return im


@lru_cache(None)
def opening(hurt):
    path = LIVE / ("opening-motion.png" if hurt else "opening-base.png")
    u = 48 if hurt else 0
    with Image.open(path) as src:
        return src.convert("RGBA").crop((u,0,u+16,24))


@lru_cache(None)
def traveler(dx, step, hurt, ox, oy):
    # AfflictionPose.Poison. The Peat Works hood is anchored at the feet (8,24).
    # Read the separate x/y translation from the trace, including zero at onset.
    degrees,w,h = ((-17,1.16,.58) if step in (6,8,10) else
                   (-7,1.10,.78) if step in (4,5,7,9) else
                   (-4,1.04,.91) if step in (3,11,12) else (0,1,1))
    angle = math.radians(degrees)
    c,s = math.cos(angle), math.sin(angle)
    src = pixels(peat(hurt))
    result = {}
    for i in range(-6, 25):
        for j in range(-4, 29):
            x,y = i+.5-8-ox, 24-j-.5-oy
            u = math.floor(8 + (x*c + y*s)/w)
            v = math.floor(24 - (-x*s + y*c)/h)
            if (u,v) in src:
                result[8+dx*16+i, 28+j] = src[u,v]
    return result


def pose(seq, r):
    dx, cel, tx, ty = (int(r[key]) for key in ("dx","cel","x","y"))
    img = flip(seq[cel] if cel >= 0 else BODIES[FROG], int(r["flip"]))
    animal = {(x+tx,y+ty):v for (x,y),v in pixels(img).items() if v[3] == 255}
    target = traveler(dx,int(r["step"]),int(r["hurt"]),float(r["hoodX"]),float(r["hoodUp"]))
    return animal,target


def preview(seq, r, shade=True):
    dx = int(r["dx"])
    animal,target = pose(seq,r)
    rim = {(x+u,y+v) for x,y in animal for u,v in NEAR} - animal.keys()
    pad = Image.new("RGB", SIZE, "#243a20" if shade else "#434e4b")
    px = pad.load()
    def put(x,y,rgb):
        x,y = x+16-dx*8,y+4
        if 0 <= x < SIZE[0] and 0 <= y < SIZE[1]:
            px[x,y] = rgb
    if shade:
        for x,y in rim:
            put(x,y,RIM)
    for (x,y),rgba in animal.items():
        put(x,y,FORE[rgba] if shade else rgba[:3])
    for (x,y),rgba in target.items():
        color = tuple(round(t*.73) for t in rgba[:3]) if shade else rgba[:3]
        if shade and (x,y) in rim:
            color = tuple(round(t*.45+a) for t,a in zip(color,RIM))
        put(x,y,color)
    return pad


def inspect():
    with Image.open(LIVE / "WildlifeProfiles/wildlife_riposte.png") as source:
        sheet = source.convert("RGBA")
    assert sheet.size == (640,320)
    changed = []
    rows = {}
    strip = Image.new("RGBA",(128,96))
    for name in ("Magpie",*SKINS):
        body = BODIES[name]
        for take in (0,1,2):
            old = waders.frames(name,body,take)
            new = landing.frames(waders,name,body,take)
            assert len(old) == len(new) == 20
            if take == 0 and name in SKINS:
                rows[name] = (old,new)
            for i,(a,b) in enumerate(zip(old,new)):
                if a.tobytes() != b.tobytes():
                    changed.append((name,take,i))
                    assert b.size == (32,32) and b.mode == "RGBA"
                    assert set(b.getchannel("A").tobytes()) == {0,255}
                    l,t,r,d = b.getbbox()
                    assert l > 0 and t > 0 and r < 32 and d < 32
                    assert connected(pixels(b))
                    strip.paste(b,(32*CONTACTS.index(i),32*SKINS.index(name)))
                if take == 0:
                    x = i*32
                    y = 32 * (6 if name == "Magpie" else 7+SKINS.index(name))
                    assert sheet.crop((x,y,x+32,y+32)).tobytes() == a.tobytes()
    assert changed == [(name,0,i) for name in SKINS for i in CONTACTS]
    strip.save(OUT / "Cels.png")
    return rows


def masks(rows):
    tests = []
    for name, versions in rows.items():
        for dx in (0,1,-1):
            for label, seq in zip(("CR5","Study"),versions):
                for release in (False, True):
                    k = ((19 if dx else 18) if release else (11 if dx else 8))
                    x,y = (0,0) if release else (3*dx,4) if dx else (1,1)
                    source = move(pixels(flip(seq[k],dx>0)),x,y)
                    hits = [len(source & move(pixels(flip(fn(h),m)),8+dx*16,28))
                            for fn in (peat,opening) for h in (True,False) for m in (0,1)]
                    near = len(source & neighbors(dx))
                    if label == "Study":
                        assert near == 0 and (max(hits) == 0 if release else min(hits)>0)
                    tests.append(dict(skin=name, dx=dx, cel=k, drawing=label, x=x, y=y,
                                      overlapMin=min(hits), overlapMax=max(hits), neighbor=near))
    save_table("Base.csv",tests)


def compare_motion(rows, tracks):
    data = []
    for name, pair in rows.items():
        for track in tracks:
            for r in track:
                if int(r["cel"]) not in CONTACTS:
                    continue
                for label, seq in zip(("CR5","Study"),pair):
                    a,b = pose(seq,r)
                    hit = len(a.keys() & b.keys())
                    near = len(a.keys() & neighbors(int(r["dx"])))
                    if label == "Study":
                        assert not near
                    # Chebyshev distance. Zero overlaps, one touches along an edge or corner.
                    dist = min(max(abs(x-u),abs(y-v)) for x,y in a for u,v in b)
                    press = sum((x,y-1) in a and (x,y) not in a for x,y in b)
                    data.append(dict(skin=name,route=r["route"],sample=r["sample"],ms=r["ms"],
                                     cel=r["cel"],drawing=label,overlap=hit,edgeAbove=press,
                                     distance=dist,neighbor=near))
    save_table("Motion.csv",data)


def occupied_shifts(rows):
    # All integer shifts bounded by RiposteCel and BentReach. Some combinations
    # cannot arise from the current poses. Count their masks conservatively.
    data = []
    for name, pair in rows.items():
        for dx in (-1,0,1):
            cel = 11 if dx else 8
            source = pixels(flip(pair[1][cel],dx>0))
            for ex in range({-1:1, 0:3, 1:4}[dx]):
                for ey in range(6 if dx < 0 else 8):
                    if ex and not ey:
                        continue
                    x, y = ((3*dx if dx else 1) + ex, (4 if dx else 1) + ey)
                    shifted = move(source,x,y)
                    clear = set()
                    if dx and ey:
                        clear.add((0,1))
                    if ex:
                        clear.add((1,0))
                        if not dx:
                            clear.add((1,1))
                    guarded = set().union(*(move(FOOTPRINT,16*u,24*v)
                                           for u in (-1,0,1) for v in (-1,0,1)
                                           if (u,v) not in ((dx,1),(0,0)) and (u,v) not in clear))
                    assert not (shifted & guarded)
                    data.append(dict(skin=name, dx=dx, x=x, y=y,
                                     allNeighbors=len(shifted & neighbors(dx)),
                                     guardedNeighbors=len(shifted & guarded)))
    save_table("Corners.csv",data)


def register(seq, tracks):
    # Compare predicted CR5 pixels to the supplied native strips. The marsh
    # colors draw on the samples themselves, so this checks placement only.
    data = []
    with Image.open(OUT/"Reference.png") as reference:
        for n,track in enumerate(tracks):
            for k in (1,2,3):
                r = pick(track,SAMPLES[k])
                original = reference.crop((k*64,n*64,(k+1)*64,(n+1)*64))
                projected = preview(seq,r)
                a,b = pose(seq,r)
                for label,group in (("attacker",a.keys()-b.keys()),("traveler",b.keys())):
                    diffs = []
                    for i,j in group:
                        p = i+16-int(r["dx"])*8,j+4
                        rgb = zip(original.getpixel(p),projected.getpixel(p))
                        diffs.append(max(abs(u-v) for u,v in rgb))
                    data.append(dict(route=r["route"],sample=r["sample"],mask=label,
                                     count=len(diffs),meanMaxRGB=round(sum(diffs)/len(diffs),2)))
    save_table("Registration.csv",data)


def source_sheets(rows):
    board = Image.new("RGB",(32*12,32*6),"#414c48")
    outlines = Image.new("RGB",board.size,"#dadfd6")
    for j,name in enumerate(SKINS):
        for t,seq in enumerate(rows[name]):
            for i,k in enumerate((4,8,18,2,3,4,4,11,19,2,3,4)):
                cel = flip(seq[k], i >= 6)
                pos = (32*i,32*(j*2+t))
                board.paste(cel,pos,cel)
                outlines.paste((0,0,0),pos,cel.getchannel("A"))
    board.save(OUT / "Source.png")
    result = Image.new("RGB",(board.width,board.height*3))
    for i,img in enumerate((board,ImageOps.grayscale(board),outlines)):
        result.paste(img,(0,i*board.height))
    result.resize((result.width*3,result.height*3),0).save(OUT / "Structure-3.png")


def compare_trials(pair, track):
    # Earlier rejected source drawings are preserved as native RGBA cells.
    with Image.open(OUT / "Rejected.png") as rejects:
        studies = [pair[0]]
        for i in range(3):
            other = pair[0].copy()
            other[11] = rejects.crop((32*i,0,32*(i+1),32))
            studies.append(other)
        studies.append(pair[1])
        plate = Image.new("RGB",(64*len(studies),192))
        for i,seq in enumerate(studies):
            for j,(ms,dark) in enumerate(((0,True),(55,True),(0,False))):
                plate.paste(preview(seq,pick(track,ms),dark),(i*64,j*64))
        plate.save(OUT / "Trials.png")


def projections(rows, tracks):
    pair = rows[FROG]
    w,h = SIZE
    for shade, filename in ((True,"Projection"),(False,"Quiet")):
        board = Image.new("RGB",(len(SAMPLES)*w,len(tracks)*h*2))
        for n,track in enumerate(tracks):
            for j,seq in enumerate(pair):
                for i,ms in enumerate(SAMPLES):
                    board.paste(preview(seq,pick(track,ms),shade), (w*i,h*(n*2+j)))
        board.save(OUT / (filename+".png"))
        if shade:
            board.resize((board.width*3,board.height*3),0).save(OUT / "Projection-3.png")
    loop = []
    for i in range(60):
        ms = i*1000/60 - 200
        pad = Image.new("RGB", (w*4,h*2))
        for n,track in enumerate(tracks):
            for j,seq in enumerate(pair):
                pad.paste(preview(seq,pick(track,ms)),(n*w,j*h))
        loop.append(pad)
    loop[0].save(OUT / "Projection.apng",save_all=True,append_images=loop[1:],loop=0,
                 duration=[round((i+1)*1000/60)-round(i*1000/60) for i in range(len(loop))],
                 disposal=0,blend=0)


def main():
    with (OUT / "Trace.csv").open() as f:
        records = list(csv.DictReader(f))
    tracks = [[r for r in records if r["route"] == name] for name, _ in ROUTES]
    rows = inspect()
    masks(rows)
    compare_motion(rows,tracks)
    occupied_shifts(rows)
    register(rows[FROG][0],tracks)
    source_sheets(rows)
    compare_trials(rows[FROG],tracks[1])
    projections(rows,tracks)
    print("12 of 240 generated drawings changed. All three skins passed the recorded neighbor checks.")


if __name__ == "__main__":
    main()
