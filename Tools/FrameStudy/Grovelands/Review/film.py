"""Check a 60 fps delivery against the player, capture clock and decoded PTS.

    python3 -B film.py Movie.mp4 --take path/to/take --table mirror
    python3 -B film.py Tour.mp4 --frames 2360

Does not write media. The excerpt count is the sum of the edit decisions.
"""
import argparse
import csv
from fractions import Fraction
import hashlib
import json
from pathlib import Path
import re
import subprocess as sp
from pair import need
from walks import schedule, turns


def recorded(folder,table):
    need(folder and (folder/"done").read_text().strip()=="ok","No complete take")
    need(not (folder/"design.txt").exists(),"Reveal on",folder)
    with (folder/"marks.tsv").open() as f:
        mark,=csv.DictReader(f,delimiter="\t")
    name,zone,x,y,tick,keys,interval,hold=next(iter(schedule(table)))
    need(name==mark["name"] and mark["zone"]=="Overworld."+zone,mark)
    need((mark["x"],mark["y"],mark["level"],mark["tick"])==(x,y,"0",tick),mark)
    trace=turns(folder,name,keys,int(interval),int(hold))
    log=(folder.parent/(folder.name+"-player.log")).read_text(errors="replace")
    frames,=re.findall(r'\[Recording\] frames=([0-9]+)',log)
    need(trace[0]==int(frames),"Recorder missed frames")
    return trace[0],dict(revision=(folder.parent/"commit.txt").read_text().strip(),
                  seed=int((folder/"seed.txt").read_text()),route=table,entrance=mark,
                  turns=trace[1],steps=trace[2],crossings=trace[3],levelChanges=trace[4],
                  finish=trace[5:],traceSHA256=hashlib.sha256((folder/(name+".tsv")).read_bytes()).hexdigest())


def check(path,count):
    probe=json.loads(sp.check_output(["ffprobe","-v","error","-show_streams","-show_packets",
              "-show_entries","stream:packet=stream_index,pts,duration","-of","json",path]))
    v,a=probe["streams"]
    need(v["codec_type"]=="video" and v["r_frame_rate"]==v["avg_frame_rate"]=="60/1","Rate")
    need((v["width"],v["height"],int(v["nb_frames"]))==(1920,1080,count),"Frame count")
    need(a["codec_type"]=="audio" and a["channels"]==2 and int(a["sample_rate"])>=44100,"Stereo")
    dur=float(a["duration"])
    need(abs(dur-count/60)<.035 and abs(float(a["start_time"]))<.035,"Sound duration",dur)
    grid=Fraction(1,60)/Fraction(v["time_base"])
    samples=sorted((p["pts"],p["duration"]) for p in probe["packets"] if p["stream_index"]==v["index"])
    need(samples==[(k*grid,grid) for k in range(count)],"Irregular presentation times")
    proc=sp.run(["ffmpeg","-hide_banner","-nostdin","-xerror","-i",path,"-map","0:v:0",
                 "-vf","blackdetect=d=0.05:pix_th=0.01:pic_th=0.999","-fps_mode","passthrough",
                 "-f","framecrc","pipe:1","-map","0:a:0","-af","volumedetect","-f","null","-"],
                 text=True,capture_output=True)
    need(proc.returncode==0,proc.stderr[-500:])
    frames=[line.split(",")[5].strip() for line in proc.stdout.splitlines() if line.startswith("0,")]
    need(len(frames)==count and "black_start:" not in proc.stderr,"Decode or black transition")
    rms=float(re.search(r"mean_volume:\s*([-0-9.]+)",proc.stderr).group(1))
    peak=float(re.search(r"max_volume:\s*([-0-9.]+)",proc.stderr).group(1))
    need(rms>-70,"Silent audio",rms)
    return dict(file=path.name,fps=60,frames=count,seconds=count/60,audioSeconds=dur,stereoHz=int(a["sample_rate"]),
                meanDB=rms,peakDB=peak,identicalAdjacent=sum(a==b for a,b in zip(frames,frames[1:])),
                sha256=hashlib.sha256(path.read_bytes()).hexdigest())


if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("film",type=Path)
    mode=parser.add_mutually_exclusive_group(required=True)
    mode.add_argument("--take",type=Path)
    mode.add_argument("--frames",type=int)
    parser.add_argument("--table")
    args=parser.parse_args()
    n,trace=recorded(args.take,args.table) if args.take else (args.frames,{})
    print(json.dumps(dict(**check(args.film,n),**trace)))
