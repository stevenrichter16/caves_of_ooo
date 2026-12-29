from fieldhaul import *
def onload(w,d,name):
 rows=look(w,d,name+'-first')
 if 'haul' in rows or 'let go' in rows:return rows
 if any('everything here' in l for l in rows):
  n.pick(w,rows,'everything here');rows=n.snap(w,name+'-pile');print('pile',rows[:14],flush=True)
 if any("cutters' surviving locker" in l for l in rows):
  n.pick(w,rows,"cutters' surviving locker");rows=n.snap(w,name+'-locker');print('piece',rows[:18],flush=True)
 return rows
def keep(w,s):
 game(w);n.archive(w,w+'-'+s);return details(w+'-'+s)
def goods(src):
 a=read(r/src);f=a['field_ref'];locker=next(k for k,(i,bp,b) in a['entries'].items()if bp=='SoddenWorksLocker' and i=='13286')
 out=sorted((i,bp,f(b,'StackCount') or 1) for i,bp,b in a['entries'].values() if f(b,'InInventory')==locker)
 print('locker contents',src,out,flush=True)
 assert out
 return out
def cofferplay(w):
 start(w,coffer)
 try:
  old=details(coffer);rows=look(w,'D','ready');capture(w,'ready')
  n.pick(w,rows,'examine');print('full',capturetext(w,'examine')[:460]);game(w)
  rows=look(w,'D','grip');n.pick(w,rows,'haul');watch(w)
  game(w);rows=look(w,'D','holding');capture(w,'held')
  assert 'let go' in rows
  game(w);n.step(w,'tap S;wait 0.44');watch(w)
  rows=onload(w,'W','moved');capture(w,'pulled');n.pick(w,rows,'let go');watch(w)
  after=keep(w,'result');assert after[0]>old[0] and after[2]==(72,8) and after[5]==100 and ('118011','StoneCoffer',(72,7)) in after[-1]
 finally:n.step(w,'quit')
def lockerplay(w,fit):
 start(w,sled)
 try:
  old=details(sled);orig=goods(sled)
  rows=look(w,'W','locker');capture(w,'locker')
  assert 'throw' not in rows and 'open' in rows
  if fit:
   n.pick(w,rows,'examine');print('info',capturetext(w,'examine')[:480]);game(w)
   rows=look(w,'W','again');print(row(w,rows,'fit sled beneath','world')[-320:]);game(w)
   pack(w);select(w,'cargo sled');print('pack choices',itemopts(w)[:5]);choose(w,'fit sled');print('pack preview',capturetext(w,'pack')[-460:]);game(w)
   assert keep(w,'cancel')==old
   pack(w);select(w,'cargo sled');choose(w,'fit sled');n.step(w,'tap Enter;wait 0.48');watch(w);v=keep(w,'fitted');assert v[0]>old[0] and goods(w+'-fitted')==orig
  game(w);rows=onload(w,'W','start-haul');capture(w,'at-load')
  n.pick(w,rows,'haul');watch(w);game(w)
  rows=onload(w,'W','holding');capture(w,'holding')
  game(w);n.step(w,'tap S;wait 0.4');watch(w)
  rows=onload(w,'W','moved');capture(w,'moved')
  n.pick(w,rows,'let go');watch(w)
  v=keep(w,'result');assert v[2]==(61,9) and v[5]==95 and ('13286','SoddenWorksLocker',(61,8)) in v[6] and orig==goods(w+'-result')
 finally:n.step(w,'quit')
def again(w,src):
 start(w,src)
 try:
  old=details(src);rows=onload(w,'W','after');capture(w,'arrival')
  if any(t[1]=='SoddenWorksLocker' for t in old[6]):
   assert 'open' in rows;n.pick(w,rows,'open');print('inside',capturetext(w,'inside')[:350])
  assert keep(w,'again')==old
  if w.endswith('cargo'):assert goods(w+'-again')==goods(sled)
 finally:n.step(w,'quit')
if __name__=='__main__':
 args=sys.argv[1:];t=args[0]
 for which in args[1:]:
  if which=='weak':view(t+'-weak','weak','D')
  if which=='chest':view(t+'-chest',chest,'D')
  if which=='coffer':cofferplay(t+'-coffer')
  if which=='sled':lockerplay(t+'-sled',True)
  if which=='plain':lockerplay(t+'-plain',False)
  if which=='back':again(t+'-back',t+'-coffer-result')
  if which=='cargo':again(t+'-cargo',t+'-sled-result')
