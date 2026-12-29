from sound import *
def snapshot(path):
 a=read(r/path);i,bp,b=next(z for z in a['entries'].values() if z[1]=='SoundingRod')
 entries=[x.decode() for x in re.findall(rb'\d+\|map [ -~]+',b)]
 f=a['field_ref'];p=a['pid'];z=(a['metadata']['Turn'],a['metadata']['HPSummary'],a['cells'][p],i,f(b,'LastTick'),f(a['player'],'NoiseTick'),next(a['cells'][k] for k,(j,bp2,_) in a['entries'].items() if j=='18658'),entries)
 print(path,z[:7],len(entries),flush=True);assert len(entries)==8 and f(b,'InInventory')==p
 return z
def page(w,tag):
 n.step(w,'wait 0.17')
 assert 'input=AnnouncementOpen' in state(w),state(w)[:450]
 capture(w,tag)
 labels=(r/w/(tag+'.labels.txt')).read_text()
 print(tag,repr(labels[:720]),flush=True);return labels
def browse(w,source,move=False):
 base=snapshot(source);start(w,source)
 try:
  stat(w)
  if move:
   n.step(w,'tap A;wait 0.25');stat(w);n.archive(w,w+'-moved');base=snapshot(w+'-moved');assert base[2]==(4,14)
  assert base[4:6]==(640,650 if move else 640)
  rows=rodopts(w);assert any('8 soundings' in l for l in rows)
  index=re.search(r'cursor=(\d+)',state(w)).group(1)
  choose(w,'read the survey log');capture(w,'offered')
  n.step(w,'tap Enter;wait 0.30');stat(w)
  txt=page(w,'first');pages=[txt]
  for j in range(2,8):
   if 'AT (5,14)' in pages[-1].upper() and 'SOUTHEAST, MIDDLING.' in pages[-1].upper():break
   n.step(w,'tap Right;wait 0.18')
   cur=page(w,'p'+str(j));assert cur!=pages[-1];pages.append(cur)
  joined=' '.join(' '.join(pages).upper().split())
  print('PAGES',len(pages),flush=True)
  pos=-1
  for entry in base[-1]:
   tick,where,what=entry.split('|')
   p=joined.index(where.upper(),pos+1);pos=joined.index(what.upper(),p)
  if len(pages)>1:
   n.step(w,'rep '+str(len(pages)-1)+' Left;wait 0.22');assert page(w,'back')==txt
  n.step(w,'tap Escape;wait 0.25');stat(w)
  assert 'input=InventoryOpen' in state(w) and 'cursor='+index+'\n' in state(w)
  n.step(w,'tap Enter;wait 0.25');assert any('8 soundings' in t for t in itemopts(w))
  game(w);n.archive(w,w+'-after');assert snapshot(w+'-after')==base
  print('PASS',w,flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':browse(args[1],args[2],len(args)>3)
