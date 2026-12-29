from landed import *
def direct(w):
 start(w,src)
 try:
  info(src);rows=n.cm(w,'D','unpacked');print(rows[:15],flush=True);capturetext(w,'choices')
  n.pick(w,rows,'take the fish');n.step(w,'wait 0.4');log(w)
  if 'hp=0 ' in state(w):return False
  game(w);n.archive(w,w+'-paid');info(w+'-paid')
  a=read(r/(w+'-paid'));f=a['field_ref']
  b=next(b for k,(i,bp,b) in a['entries'].items() if i=='71547' and k in a['cells'])
  pond=next(b for k,(i,bp,b) in a['entries'].items() if i=='58374' and k in a['cells'])
  fish=[i for i,bp,b in a['entries'].values() if bp=='LakePerch' and f(b,'InInventory')==a['pid']]
  assert len(fish)==1 and f(pond,'Available')==6 and f(b,'Held')==0 and a['metadata']['Turn']==8470
  return True
 finally:n.step(w,'quit')
if __name__=='__main__':
 for w in ['hand','hand-b','hand-c']:
  if direct(w):break
