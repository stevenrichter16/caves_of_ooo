from saltfield import *
src='../CaveStairs20261215/linked-above'
torch='../CampGarden20261213/overflow-kept'
names={'north','east','south','west','water','exit','danger'}
def facts(loc):
 a=read(r/loc);p=a['pid'];f=a['field_ref']
 sand=sorted((i,f(b,'StackCount') or 1) for k,(i,bp,b) in a['entries'].items() if bp=='SilverSand' and f(b,'InInventory')==p)
 marks=sorted((i,a['cells'].get(k),[w for w in names if a['string'](w) in b]) for k,(i,bp,b) in a['entries'].items() if bp=='TrailMark')
 result=(a['metadata']['Turn'],a['cells'][p],sand,marks,a['metadata']['HPSummary'])
 print('GOODS',loc,result,flush=True);return result
def snap(w,key):
 game(w);n.archive(w,w+'-'+key);return facts(w+'-'+key)
def mark(w,kind):
 start(w,src)
 try:
  facts(src);n.step(w,'tap Numpad9;wait 0.4')
  before=snap(w,'walk');assert before[:4]==(9410,(41,11),[('10241',1)],[])
  if kind=='pack':
   pack(w);select(w,'silver sand');actions=itemopts(w);print('PACK',actions,flush=True);assert len([a for a in actions if 'mark ' in a])==7
   choose(w,'mark exit');n.step(w,'tap Enter;wait 0.4')
  else:
   rows=n.cm(w,'Period','ground');capture(w,'underfoot');print('TOP',rows,flush=True)
   assert rows.count('mark trail (1 silver sand) >>')==1 and any('scatter grit' in l for l in rows) and any('pour >>' in l for l in rows)
   n.pick(w,rows,'mark trail');page=n.snap(w,'notes');capture(w,'messages');print('NOTES',page,flush=True);assert names.issubset(page)
   n.pick(w,page,'<< back');again=n.snap(w,'return');assert 'mark trail (1 silver sand) >>' in again
   assert snap(w,'cancel')==before
   rows=n.cm(w,'Period','again');n.pick(w,rows,'mark trail');page=n.snap(w,'choose');n.pick(w,page,'exit')
  watch(w);after=snap(w,'paid');assert after[:3]==(9420,(41,11),[]) and len(after[3])==1 and after[3][0][1:]==((41,11),['exit'])
 finally:n.step(w,'quit')
def resume(w,loc):
 start(w,loc)
 try:
  assert snap(w,'loaded')==facts(loc)
  n.step(w,'tap Numpad1;wait 0.4');watch(w);rows=n.cm(w,'Numpad9','read-back');capture(w,'return-mark');print('READ',rows,flush=True)
  assert 'exit' in ' '.join(rows).lower()
  n.pick(w,rows,'brush away');after=snap(w,'gone');assert after[:4]==(9440,(40,12),[],[])
 finally:n.step(w,'quit')
def blocked(w):
 start(w,torch)
 try:
  rows=n.cm(w,'Period','blocked');capture(w,'blocked-tile');print('TORCH',rows,flush=True)
  assert any('mark a trail note here' in t for t in rows) and not any('mark trail (' in t for t in rows)
  assert snap(w,'back')==facts(torch)
 finally:n.step(w,'quit')
if __name__=='__main__':
 mode,w,*args=sys.argv[1:]
 if mode=='back':resume(w,*args)
 elif mode=='blocked':blocked(w)
 else:mark(w,mode)
