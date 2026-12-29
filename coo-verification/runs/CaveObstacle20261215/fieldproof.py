from lightcheck import *
def actions(w):
 pack(w);select(w,'torch');opts=itemopts(w)
 assert any('1 fuel' in x and 'duckboard' in x for x in opts) and 'extinguish torch' in opts,opts
 print('actions',opts)
def reader(w,tag,ground=False):
 if ground:
  rows=n.cm(w,'Period','c-'+tag)
  assert 'extinguish torch' in rows
  n.pick(w,rows,'examine')
 else:
  actions(w);choose(w,'examine');n.step(w,'tap Enter;wait 0.29')
 show(w,tag);txt=' '.join((r/w/(tag+'.labels.txt')).read_text().split())
 assert 'gives no light and uses no fuel per turn' in txt and 'gives light and burns fuel' in txt and 'Controlled flame: Lit.' in txt
 game(w)
def initial(w):
 start(w,'room-base')
 try:
  base=facts('room-base');assert base[0]==7570 and base[4]==base[5]==(34,12)
  reader(w,'on-the-ground',True);get(w);after=save(w,'taken');assert after==facts('room-taken')
  reader(w,'in-the-pack');n.step(w,'tap Period;wait 0.35');after=save(w,'wait');assert after==facts('room-stowed');reader(w,'after-wait')
 finally:n.step(w,'quit')
def branch(w,loc,how):
 start(w,loc)
 try:
  before=save(w,'loaded');assert before==facts(loc) and before[2]
  actions(w)
  if how=='hold':
   choose(w,'equip (auto)');n.step(w,'tap Enter;wait 0.4');show(w,'choice')
   assert 'Replace' in (r/w/'choice.labels.txt').read_text()
   n.step(w,'tap Enter;wait 0.41');watch(w)
  else:
   choose(w,'drop');n.step(w,'tap Enter;wait 0.4');watch(w)
  after=save(w,'changed')
  assert before[:2]==after[:2] and not after[2] and (after[3] if how=='hold' else after[5]==after[4])
  n.step(w,'tap Period;wait 0.36');paid=save(w,'wait')
  assert paid[0]==before[0]+10 and abs(paid[1]-before[1]+0.3)<.0001
  reader(w,'in-hand' if how=='hold' else 'back-on-ground',how=='drop')
 finally:n.step(w,'quit')
def back(w,loc):
 start(w,loc)
 try:
  before=save(w,'loaded');assert before==facts(loc) and before[2];reader(w,'packed-again')
  actions(w);choose(w,'extinguish');n.step(w,'tap Enter;wait 0.31');watch(w);out=save(w,'out');assert out[1]==before[1]
  pack(w);select(w,'torch');print(itemopts(w));choose(w,'examine');n.step(w,'tap Enter;wait 0.36');show(w,'after-extinguish')
  text=(r/w/'after-extinguish.labels.txt').read_text();assert 'Controlled flame: Out' in text and 'gives light and burns' not in text
 finally:n.step(w,'quit')
if __name__=='__main__':
 ident=sys.argv[1];initial(ident);branch(ident+'-held',ident+'-taken','hold');branch(ident+'-down',ident+'-taken','drop');back(ident+'-again',ident+'-wait')
