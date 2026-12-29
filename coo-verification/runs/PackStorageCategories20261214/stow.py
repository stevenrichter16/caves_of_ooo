from browse import *
def stow_key(w):
 cursor=0
 for t in range(12):
  labels=n.snap(w,'stow-page-'+str(t))
  options=[s for s in labels if s.startswith('Stow ') or s in ('View contents','Back to pack')]
  page=next((re.search(r'(\d+)-(\d+) / (\d+) choices',s) for s in labels if 'choices - scroll' in s),None)
  start=int(page[1])-1 if page else 0
  for j,v in enumerate(options):
   if v=='Stow spare iron key':
    delta=start+j-cursor
    if delta:n.step(w,f'rep {abs(delta)} '+('Down' if delta>0 else 'Up'))
    n.step(w,'tap Enter;wait 0.25');return
  print('available',options,flush=True);assert page
  advance=min(5,int(page[3])-1-cursor);assert advance
  n.step(w,f'rep {advance} Down');cursor+=advance
 raise AssertionError('Could not find loose key')
def expand(w):
 select(w,'field satchel');n.cmd(r/'play.py','pick',w,'Expand contents')
def custody(src,packed):
 a=read(r/src);es=a['entries'];f=a['field_ref'];matches=lambda ident:[(k,bp,b) for k,(i,bp,b) in es.items() if i==ident]
 (bag,_,bb),=matches('78577');(_,key,kb),=matches('11460');(_,pad,pb),=matches('78578')
 assert key=='SpareIronKey' and pad=='KnitmossPad'
 assert f(bb,'InInventory')==a['pid'] and f(kb,'InInventory')==(bag if packed else a['pid']) and f(pb,'InInventory')==bag
 print(src,'tick',a['metadata']['Turn'],'hp',a['metadata']['HPSummary'],'drams',f(a['player'],'Drams'),'cell',a['cells'][a['pid']],'key in satchel',packed,flush=True)
 assert a['metadata']['Turn']==24347
def stow():
 src='../WellmeetKeeper20261214/pad-final-reloaded';custody(src,False)
 w='sorted-stow';start(w,src);pack(w);choose_category(w,'Containers');rows=inventory_rows(w)
 print('containers',rows,flush=True)
 assert sum('field satchel' in s for s in rows)==1 and any('tonic flask' in s for s in rows) and not any('spare iron key' in s for s in rows)
 capture(w,'containers-with-satchel')
 select(w,'field satchel');n.cmd(r/'play.py','pick',w,'Stow from pack');stow_key(w)
 n.step(w,'tap Escape;wait 0.20');expand(w);assert any('spare iron key' in s for s in inventory_rows(w))
 capture(w,'key-inside');game(w);n.archive(w,'key-in-satchel');n.step(w,'quit');custody('key-in-satchel',True)
def retrieve():
 w='sorted-return';start(w,'key-in-satchel');pack(w);choose_category(w,'Containers');expand(w);select(w,'spare iron key')
 label=n.snap(w,'withdraw-action');assert 'Take to pack' in label,label
 n.step(w,'tap Enter;wait 0.22');assert not any('spare iron key' in s for s in inventory_rows(w))
 game(w);n.archive(w,'key-back-in-pack');n.step(w,'quit');custody('key-back-in-pack',False)
if __name__=='__main__':stow();retrieve()
