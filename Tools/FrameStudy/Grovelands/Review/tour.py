"""Edit a tour directly from the reviewed 60 fps, 48 kHz game deliveries.

python3 -B Review/tour.py /path/to/Walks cuts.tsv
Tab-separated columns: film, first, past, cue. Frame numbers start at zero.
The last frame number is exclusive. A cut creates no intermediate movie.
"""
from pathlib import Path
import csv
import json
import subprocess as sp
import sys
from film import check
from pair import need


def inputs(folder, sheet):
    with sheet.open() as source:
        cuts=list(csv.DictReader(source,delimiter="\t"))
    clips=[]
    for row in cuts:
        source=folder/(row['film']+'.mp4')
        start,end=int(row['first']),int(row['past'])
        need(source.parent==folder and source.is_file() and not source.is_symlink(),source)
        props=json.loads(sp.check_output(['ffprobe','-v','error','-show_streams','-of','json',source]))
        video,sound=props['streams']
        need(video['avg_frame_rate']==video['r_frame_rate']=='60/1' and
             (video['width'],video['height'])==(1920,1080) and
             sound['channels']==2 and sound['sample_rate']=='48000',source)
        need(0<=start<end<=int(video['nb_frames']) and end-start>=2,row)
        clips.append((source,start,end))
    return clips


def main(folder,sheet):
    output=folder/'Tour.mp4'
    need(not output.exists() and not output.is_symlink(),'Existing output',output)
    clips=inputs(folder,sheet)
    first=0
    cmd=['ffmpeg','-n','-nostdin','-hide_banner','-loglevel','error','-filter_complex_threads','3']
    chain=[]
    for i,(source,start,end) in enumerate(clips):
        cmd+=['-threads','2','-i',source]
        # Each picture owns exactly 800 samples of native game sound.
        # Tiny fades at the joins suppress clicks without changing duration.
        n=end-start
        chain.append(f'[{i}:v]trim=start_frame={start}:end_frame={end},setpts=PTS-STARTPTS[v{i}]')
        chain.append(f'[{i}:a]atrim=start_sample={800*start}:end_sample={800*end},asetpts=PTS-STARTPTS,'
                     f'afade=t=in:ss=0:ns=640,afade=t=out:ss={800*n-640}:ns=640[a{i}]')
        first+=n
    wires=''.join(f'[v{i}][a{i}]' for i in range(len(clips)))
    chain.extend([wires+f'concat=n={len(clips)}:v=1:a=1[video][sound]','[video]settb=1/60,setpts=N[picture]'])
    cmd+=['-filter_complex',';'.join(chain),'-map','[picture]','-map','[sound]',
          '-c:v','libx264','-threads','5','-preset','medium','-crf','14','-pix_fmt','yuv420p',
          '-color_trc','bt709','-colorspace','bt709','-color_primaries','bt709',
          '-fps_mode','cfr','-enc_time_base:v','1:60','-r:v','60',
          '-c:a','aac','-b:a','192k','-movflags','+faststart',output]
    sp.run(cmd,check=True)
    print(json.dumps(dict(**check(output,first),cuts=sheet.name)))


if __name__=='__main__':
    main(Path(sys.argv[1]),Path(sys.argv[2]))
