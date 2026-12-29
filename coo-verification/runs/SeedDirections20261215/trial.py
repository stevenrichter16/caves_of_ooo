from checkbed import *
def crop(src):
 a=read(r/src);f=a['field_ref'];pid=a['pid'];x,y=a['cells'][pid]
 z=(a['metadata']['Turn'],a['cells'][pid],[(i,bp,f(b,'StackCount')) for _,(i,bp,b) in a['entries'].items() if 'Seed' in bp and f(b,'InInventory')==pid],[(i,bp,f(b,'GrowthStage')) for k,(i,bp,b) in a['entries'].items() if a['cells'].get(k)==(x+1,y) and 'Crop' in bp])
 print(src,z,flush=True);return z
def trybed(w,bag):
 start(w,base)
 try:
  before=crop(base)
  if bag:
   pack(w);select(w,'sumpsieve seed');choices=itemopts(w);print('menu',choices)
   cmd=next(t for t in choices if 'prepared bed' in t or 'east' in t)
   choose(w,cmd);capturetext(w,'east');n.step(w,'tap Enter;wait 0.28')
  else:
   rows=n.cm(w,'D','east');n.pick(w,rows,'plant a seed');rows=n.snap(w,'seed');print(rows[:16]);n.pick(w,rows,'sumpsieve')
  game(w);print('after',state(w)[:390]);n.archive(w,w+'-after');after=crop(w+'-after')
  assert len(after[2])==2 and len(after[3])==1 and after[3][0][1]=='SumpsieveCrop'
 finally:n.step(w,'quit')
if __name__=='__main__':
 trybed('world-control',False);trybed('pack-control',True)
