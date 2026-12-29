from peat import *
before='before-bank'
def target(w,shot):
 rows=n.cm(w,'Numpad1',shot+'-pile')
 n.pick(w,rows,'everything here')
 rows=n.snap(w,shot+'-list')
 n.pick(w,rows,'reedfrog corpse')
 return n.snap(w,shot+'-rows')
def check(text):
 text=text.replace("×1-2","×1–2")
 assert '80% chance of frog oil ×1–2' in text and 'Uses up the remains either way' in text,text[-430:]
def do(w,carry):
 start(w,before)
 try:
  initial=profile(before)
  rows=target(w,'first')
  text=row(w,rows,'harvest','preview');check(text)
  n.pick(w,rows,'examine');doc=capturetext(w,'details');print('examine',doc[:440],flush=True);check(doc)
  assert 'ground' in doc
  game(w);n.archive(w,w+'-back');assert profile(w+'-back')==initial
  if carry:
   rows=n.cm(w,'Numpad1','pickup');n.pick(w,rows,'take items');rows=n.snap(w,'choice');n.pick(w,rows,'reedfrog corpse');game(w)
   n.archive(w,w+'-took');take=profile(w+'-took')
   assert ('71870','CreatureCorpse',1,'held') in take[2]
   pack(w);select(w,'reedfrog corpse');choose(w,'examine');n.step(w,'tap Enter;wait 0.25')
   txt=capturetext(w,'pack-detail');print('pack examine',txt[:440],flush=True);check(txt)
   game(w); pack(w);select(w,'reedfrog corpse');choose(w,'harvest');txt=capturetext(w,'pack-action');print('action',txt[-355:],flush=True);check(txt)
   n.step(w,'tap Enter;wait 0.42')
  else:
   rows=target(w,'again')
   n.pick(w,rows,'harvest')
  log(w);game(w);n.archive(w,w+'-paid');paid=profile(w+'-paid')
  assert paid[0]==initial[0]+(20 if carry else 10)
  assert not any(i=='71870' for i,b,c,p in paid[2])
  oil=sum(c for i,b,c,p in paid[2] if b=='FrogOil' and p=='held')
  assert oil>=1 and oil<=3
  print('outcome',w,oil-1,flush=True)
  rows=n.cm(w,'Numpad1','leftover');print('leftover',rows[:12],flush=True);assert 'raw meat' in ' '.join(rows) and 'reedfrog corpse' not in ' '.join(rows)
 finally:n.step(w,'quit')
def returned(w,src):
 start(w,src)
 try:
  n.archive(w,w+'-saved')
  assert profile(w+'-saved')==profile(src)
  rows=n.cm(w,'Numpad1','left');print('after continue',rows,flush=True)
  assert 'raw meat' in ' '.join(rows) and 'reedfrog corpse' not in ' '.join(rows)
 finally:n.step(w,'quit')
def run(prefix):
 import traceback
 for w,c in [(prefix+'-ground',False),(prefix+'-pack',True)]:
  try:do(w,c)
  except Exception:traceback.print_exc()
 for name in ['-pack','-ground']:
  if (r/(prefix+name+'-paid')).is_dir():returned(prefix+'-continued'+name,prefix+name+'-paid')
if __name__=='__main__':run('reedfrog')
