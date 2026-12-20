#!/usr/bin/env python3
"""Synchronize 24 game recordings by the input frame. No time remapping."""
from pathlib import Path
import subprocess as sp
import sys

session, dest = (Path(x) for x in sys.argv[1:])
dest.mkdir(parents=True, exist_ok=True)
font = "/System/Library/Fonts/Supplemental/Verdana Bold.ttf"
cmd = ["ffmpeg", "-nostdin", "-v", "error", "-y"]
titles = ["North", "North east", "East", "South east", "South", "South west", "West", "North west"]
paths = []
for i, title in enumerate(titles):
    args, panels, captions = [], [], []
    for j, weapon in enumerate(("Hatchet", "Dagger", "Spear")):
        take = session / f"take-{4 + i*2 + j*16}"
        keys = (take / "keys.tsv").read_text(encoding="utf-8-sig").strip().split()
        assert keys[0] == "20" and len(list(take.glob("*.png"))) == 90, take
        swings = (take / "swing.tsv").read_text(encoding="utf-8-sig").splitlines()
        assert swings and swings[0] == "20 " + weapon and len(swings) >= 29, (take, swings[:2])
        args.extend(["-framerate","60","-i",str(take/"%04d.png")])
        panels.append(f"[{j}:v]vflip,crop=316:344:570:{205 if i in (0,1,7) else 307 if i in (3,4,5) else 257},scale=632:688:flags=neighbor,setsar=1[v{j}]")
        captions.append(f"drawtext=fontfile={font}:text='{weapon}':x={320+j*640}-text_w/2:y=774:fontsize=30:fontcolor=0xa4e4d1")
    keys = keys[1].replace("Numpad","Keypad ").replace("Arrow"," arrow")
    captions += [f"drawtext=fontfile={font}:text='{title}':x=28:y=18:fontsize=34:fontcolor=0xfaf3e0",
                 f"drawtext=fontfile={font}:text='{keys}':x=w-text_w-28:y=21:fontsize=28:fontcolor=0xf8ce75:enable='gte(n,20)'"]
    panels.append("[v0][v1][v2]xstack=inputs=3:layout=0_0|640_0|1280_0:fill=0x101e22,pad=1920:832:4:70:0x101e22," + ",".join(captions))
    out = dest / f"angle-{i}.mp4"
    sp.run(cmd+args+["-filter_complex",";".join(panels),"-pix_fmt","yuv420p","-c:v","libx264","-crf","13","-preset","veryfast",str(out)],check=True)
    paths.append(out)
listing = dest / "angles.txt"
listing.write_text("".join(f"file '{p.name}'\n" for p in paths))
movie = dest / "Eight-Directions.mp4"
sp.run(cmd+["-f","concat","-i",str(listing),"-c","copy","-movflags","+faststart",str(movie)],check=True)
sp.run(cmd+["-xerror","-i",str(movie),"-f","null","-"],check=True)
for p in paths + [listing]:
    p.unlink()
