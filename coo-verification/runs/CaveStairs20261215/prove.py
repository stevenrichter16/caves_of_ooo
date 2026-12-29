from oils import *
import traceback
def walk(w):
 visit(w)
 assert 'The ferry is gone' in (r/w/'words.labels.txt').read_text()
 assert 'catches fire' in (r/w/'words.labels.txt').read_text()
 assert tracked(w+'-there')==tracked('before-there')
 print('OK',w)
def spend(w,via):
 src='one-held';start(w,src)
 try:
  t,held,q=tracked(src)
  if via=='pack':
   pack(w);select(w,'frog oil');choose(w,'spread grease east');capture(w,'pick-east');n.step(w,'tap Enter;wait 0.31')
  else:
   rows=look(w,'D','reed')
   if via=='back':game(w)
   else:n.pick(w,rows,'spread grease east')
  watch(w);game(w);n.archive(w,w+'-done');p,after,q=tracked(w+'-done')
  assert p[0]==t[0]+(0 if via=='back' else 10) and after==(held if via=='back' else [])
  assert q['10322'][1]!=1
  rows=look(w,'D','after');capture(w,'ground')
  if via!='back':assert 'oil' in ' '.join(rows).lower() or 'grease' in ' '.join(rows).lower()
  print('OK',w)
 finally:n.step(w,'quit')
def again(w,src):
 start(w,src)
 try:
  rows=look(w,'D','still');capture(w,'slick');game(w)
  rows=look(w,'S','old-basket');n.pick(w,rows,'open');items=n.snap(w,'left');print(items[:16],flush=True);assert items.count('frog oil')==1
  game(w);rows=look(w,'Numpad3','again');n.pick(w,rows,'read')
  doc=capturetext(w,'slate');print('reread',doc);assert 'The ferry is gone.' in doc
  game(w);n.archive(w,w+'-same');assert tracked(w+'-same')==tracked(src)
  print('OK',w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 for x in sys.argv[1:]:
  try:
   if x=='walk':walk('revised')
   elif x=='again':again('after-continue','world-done')
   else:spend(x,x)
  except Exception:traceback.print_exc()
