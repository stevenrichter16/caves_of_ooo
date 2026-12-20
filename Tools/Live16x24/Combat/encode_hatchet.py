from pathlib import Path
import subprocess as sp, json
import sys
session = Path(sys.argv[1])
dest = Path(sys.argv[2])
dest.mkdir(parents=True, exist_ok=True)
def label(t,x,y,size,color,when=""):
 return f"drawtext=fontfile=/System/Library/Fonts/Supplemental/Verdana Bold.ttf:text='{t}':x={x}:y={y}-text_h/2:fontsize={size}:fontcolor=0x{color}"+when
def run(*cmd):
 sp.run(["ffmpeg","-v","error","-nostdin","-y",*cmd],check=True)
files=[]
panels=[]
for i,(n,x,y) in enumerate([(4,762,422),(6,728,352)]):
 d=session/f'take-{n}'
 assert len(list(d.glob("*.png")))==150
 files+=['-threads','2','-framerate','60','-i',str(d/'%04d.png')]
 panels.append(f"[{i}:v]vflip,crop=468:424:{x-234}:{y-212},scale=936:848:flags=neighbor,setsar=1[v{i}]")
for n in (4,6):
 files+=['-f','f32le','-ar','48000','-ac','2','-i',str(session/f'take-{n}/mix-48000.f32')]
white,gold,mint,bg='faf3e0','f8ce75','a4e4d1','101e22'
graphics=[f'[v0][v1]xstack=inputs=2:layout=0_0|952_0:fill=0x{bg}',f'pad=1920:1080:16:88:0x{bg}']
for i,(direction,button,col) in enumerate([('Side view','RIGHT',gold),('Facing north','UP',mint)]):
 x=16+952*i
 graphics.extend([label(direction,x+20,42,40,white),f'drawbox=x={x}:y=82:w=936:h=6:color=0x{col}:t=fill',
  label(button+'   /   ATTACK',f'{x+914}-text_w',45,31,col,":enable='between(n,27,67)'")])
graphics.extend([label('Hatchet   /   3x windup',38,1009,37,white),label('Real time   /   60 FPS','1880-text_w',1009,30,white)])
for start,finish,title,color in [(0,27,'Ready','afc0bc'),(27,35,'Windup    0.129 s',gold),(35,38,'Impact',white),(38,47,'Lodged    0.154 s',mint),(47,54,'Yank',gold),(54,68,'Recovery',white),(68,150,'Ready','afc0bc')]:
 graphics.append(label(title,'(w-text_w)/2',1009,43,color,f":enable='between(n,{start},{finish-1})'"))
audio="apad,atrim=end_sample=120000,afade=t=in:d=0.04,afade=t=out:st=2.41:d=0.085"
graph=';'.join(panels+ [','.join(graphics)+'[out]',f'[2:a]{audio}[a]'])
video=['-filter_complex_threads','4','-filter_complex',graph,'-map','[out]','-map','[a]','-r','60','-c:v','libx264','-threads','5','-preset','veryfast','-crf','13','-pix_fmt','yuv420p','-c:a','aac','-b:a','192k','-movflags','+faststart']
movie=dest/'Hatchet-Windup-3x.mp4'
run(*files,*video,str(movie))
gif=movie.with_suffix('.gif')
run('-i',str(movie),'-filter_complex','[0:v]fps=30,scale=960:-2:flags=area,split[x][q];[q]palettegen=stats_mode=full[p];[x][p]paletteuse=dither=none[g]','-map','[g]','-loop','0',str(gif))
video[3]=';'.join(['[0:v]vflip[v0]','[1:v]vflip[v1]',f'[2:a]{audio}[a0]',f'[3:a]{audio}[a1]','[v0][a0][v1][a1]concat=n=2:v=1:a=1[out][a]'])
full=dest/'Hatchet-Windup-3x-Gameplay.mp4'
run(*files,*video,str(full))
for path in (movie,full,gif):
 run('-xerror','-i',str(path),'-f','null','-')
 print(sp.check_output(['ffprobe','-v','error','-show_entries','stream=duration,nb_frames,width,height,channels','-of','csv',str(path)],text=True))
