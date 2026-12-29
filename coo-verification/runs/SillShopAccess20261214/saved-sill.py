from field import *
import json
def sill(src):
 a=read(src);raw=a['raw']; key=a['string']('Overworld.10.10.0');pos=raw.index(key*2)+len(key)*2+28; coords={}
 for x in range(80):
  for y in range(25):
   count=a['int_at'](pos+3)
   for i in range(count):
    token=a['int_at'](pos+7+i*4)
    keyid=a['entries'][token][0]
    if keyid in {'52795','52799','52808','52068','52069','52070'}:coords[keyid]=(x,y)
   pos+=7+count*4
 return coords
if __name__=='__main__':
 old=sill(r/'traveler-copy');new=sill(r/'traveler-resaved')
 assert old['52795']==(19,5) and new['52795']==(21,7) and len(old)==len(new)==6
 assert all(old[k]==new[k] for k in old if k!='52795')
 print(old,new)
 (r/'inactive-sill.json').write_text(json.dumps({'original':old,'continued':new},indent=2))
