import os
from play_helpers import *
import shutil

active_folder=None

def snap(name):
    if active_folder is not None:
        frames=sorted(active_folder.glob('frame-*.png'))
        if len(frames)>=2:
            time.sleep(.22)
            frames=sorted(active_folder.glob('frame-*.png'))
            shutil.copy2(frames[-2],ROOT/'screens'/f'{name}.png')
            return
    cap=ROOT/'screens/current.png'
    cap.unlink(missing_ok=True)
    call('capture')
    for _ in range(45):
        if cap.is_file() and cap.stat().st_size>0:
            time.sleep(.1)
            shutil.copy2(cap,ROOT/'screens'/f'{name}.png')
            return
        time.sleep(.12)
    raise ValueError('Screenshot not rendered')

def record(name, duration):
    global active_folder
    folder=ROOT/f'frames-{name}'
    folder.mkdir(exist_ok=True)
    assert not any(folder.iterdir()), folder
    job=(ROOT/'record-game-template.cs').read_text().replace('FRAME_DIR',json.dumps(str(folder))).replace('FRAME_COUNT',str(duration*12))
    (ROOT/'record-game.cs').write_text(job)
    print(call('record-game',f'{name}-video-receipt'),flush=True)
    active_folder=folder
    return folder, duration*12

def encode(name,job):
    folder,count=job
    for _ in range(100):
        if len(list(folder.glob('frame-*.png')))==count: break
        time.sleep(.2)
    else: raise RuntimeError(('Incomplete video',count,len(list(folder.glob('frame-*.png')))))
    path=ROOT/f'{name}.mp4'
    subprocess.run(['/opt/homebrew/bin/ffmpeg','-hide_banner','-loglevel','error','-framerate','12','-i',str(folder/'frame-%04d.png'),'-vf','pad=ceil(iw/2)*2:ceil(ih/2)*2','-c:v','libx264','-crf','19','-pix_fmt','yuv420p','-movflags','+faststart',str(path)],check=True)
    shutil.rmtree(folder)
    print('Encoded',path,path.stat().st_size,flush=True)
