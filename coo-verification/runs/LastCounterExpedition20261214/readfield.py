from fight import *
import struct
def show(a):
 q=a['cells'][a['pid']]; targets={i for i,c,b in foes(a)};print('traveler',q,a['metadata']['HPSummary'],flush=True)
 for k,(i,b,rw) in a['entries'].items():
  if k not in a['cells'] or b not in ['SkySari','SariSnake','DuneLurker','BrittleHound','Husk','GlassScorpion','BrassHusk']:continue
  x,y=a['cells'][k];dist=max(abs(x-q[0]),abs(y-q[1])); 
  if dist>14 and i not in targets:continue
  hp=rw.find(a['string']('Hitpoints')*2);hit='?' if hp<0 else struct.unpack_from('<i',rw,hp+2*len(a['string']('Hitpoints'))+2)[0]
  print(i,b,(x,y),dist,hit,'marked' if i in targets else '',(a['field_ref'](rw,'Countdown'),a['field_ref'](rw,'MarkX'),a['field_ref'](rw,'MarkY')) if b=='SkySari' else '',flush=True)
if __name__=='__main__':show(read(n.cur))
