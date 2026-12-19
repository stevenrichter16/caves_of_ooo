#!/usr/bin/env python3
"""Package a Unity field-guide take into six-second clips and chat previews."""
import argparse
from concurrent.futures import ThreadPoolExecutor
import csv
import json
from pathlib import Path
import re
import subprocess
from tempfile import NamedTemporaryFile

FPS, SECONDS = 30, 6
FRAMES = FPS * SECONDS
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("take", type=Path)
parser.add_argument("output", type=Path)
parser.add_argument("--volume", choices=("Tools", "Magic"), required=True)
parser.add_argument("--join-only", action="store_true", help="Reuse the existing chapter clips")
args = parser.parse_args()
take, output = args.take, args.output
with (take / "guide.tsv").open(encoding="utf-8-sig") as f:
    rows = list(csv.reader(f, delimiter="\t"))
if not rows or any(len(r)!=5 or not re.fullmatch("[a-zA-Z0-9_]+",r[0]) for r in rows):
    raise ValueError("Invalid chapter metadata")
if len({r[0] for r in rows}) != len(rows):
    raise ValueError("Duplicate chapter")
mix, = take.glob("mix-*.f32")
rate, channels = map(int,mix.stem.split("-")[1:])
if abs(mix.stat().st_size / (4 * rate * channels) - SECONDS*len(rows)) > .06:
    raise ValueError("Incomplete master mix")
if any(not (take/f"{n:05}.png").is_file() for n in range(FRAMES*len(rows))):
    raise ValueError("Incomplete take")
for part in ("Clips", "Previews", "Sheets"):
    (output / part).mkdir(parents=True,exist_ok=True)

def ff(*params):
    subprocess.run(["ffmpeg","-v","error","-nostdin","-y",*map(str,params)],check=True)

def palette():
    return "split[a][b];[a]palettegen[pal];[b][pal]paletteuse=dither=bayer:bayer_scale=4"

def chapter(i):
    key = rows[i][0]
    src = ["-framerate",FPS,"-start_number",i*FRAMES,"-t",SECONDS,"-i",take/"%05d.png"]
    out = output/"Clips"/(key+".mp4")
    ff(*src,"-f","f32le","-ar",rate,"-ac",channels,"-ss",i*SECONDS,"-t",SECONDS,"-i",mix,
       "-vf","scale=1920:1080:flags=neighbor:out_color_matrix=bt709,setsar=1",
       "-c:v","libx264","-crf",16,"-preset","veryfast","-threads",4,"-pix_fmt","yuv420p",
       "-colorspace","bt709","-color_primaries","bt709","-color_trc","bt709",
       "-c:a","aac","-b:a","160k","-af","apad=whole_dur=6,atrim=duration=6","-movflags","+faststart",out)
    ff(*src,"-vf","fps=15,scale=576:324:flags=neighbor,"+palette(),"-loop","0",output/"Previews"/(key+".gif"))
    return key

def sheet(i):
    src=[]
    n=min(len(rows)-i,4)
    for j in range(n):
        src.extend(["-framerate",FPS,"-start_number",(i+j)*FRAMES,"-t",SECONDS,"-i",take/"%05d.png"])
    stack="".join(f"[{k}:v]" for k in range(n))
    grid="|".join(["0_0","w0_0","0_h0","w0_h0"][:n])
    if n>1:
        stack+=f"xstack=inputs={n}:layout={grid}:fill=black,"
    ff(*src,"-filter_complex",stack+"fps=15,scale=iw*2:ih*2:flags=neighbor,"+palette(),
       "-loop","0",output/"Sheets"/f"{args.volume}{i//4+1:02}.gif")

if not args.join_only:
    with ThreadPoolExecutor(max_workers=3) as pool:
        for i,key in enumerate(pool.map(chapter,range(len(rows))),1):
            if i%10==0 or i==len(rows): print(f"Encoded {i}/{len(rows)}",flush=True)
        list(pool.map(sheet,range(0,len(rows),4)))
def volume_movie():
    # Read video timestamps from the chapters and use one continuous audio mix.
    # This keeps AAC encoder priming from accumulating at chapter boundaries.
    seconds = SECONDS * len(rows)
    with NamedTemporaryFile("w", suffix=".ffconcat", dir=output) as track:
        track.write("ffconcat version 1.0\n")
        for key, *_ in rows:
            track.write(f"file Clips/{key}.mp4\nduration {SECONDS}\n")
        track.flush()
        ff("-copyts","-f","concat","-i",track.name,"-f","f32le","-ar",rate,"-ac",channels,"-i",mix,
           "-map","0:v","-map","1:a","-c:v","copy","-c:a","aac","-b:a","192k",
           "-af",f"apad=whole_dur={seconds},atrim=duration={seconds}","-movflags","+faststart",
           output/(args.volume+".mp4"))

volume_movie()
manifest = [dict(zip(("id","name","setup","action","result"),r)) for r in rows]
(output/(args.volume+".json")).write_text(json.dumps(manifest,indent=2)+"\n")
print("Ready",args.volume)
