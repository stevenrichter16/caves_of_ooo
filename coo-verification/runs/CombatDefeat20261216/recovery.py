from checkaim import *
def summarize(w,phase):
 text=state(w)
 (r/w/(phase+'.txt')).write_text(text)
 print(phase,'\n'.join(t[:200] for t in text.splitlines() if t.startswith(('input=','zone=','effects=','inventory pane','log:','item menu'))),flush=True)
def heal(w):
 start(w,src)
 try:
  summarize(w,'initial')
  pack(w);select(w,'healing tonic');print(itemopts(w),flush=True)
  choose(w,'Examine');n.step(w,'tap Enter;wait 0.38');capture(w,'examine')
  print('read', (r/w/'examine.labels.txt').read_text()[-550:],flush=True)
  game(w);n.archive(w,w+'-back');assert proof(w+'-back')==proof(src)
  pack(w);select(w,'healing tonic');choose(w,'drink');n.step(w,'tap Enter;wait 0.70')
  summarize(w,'healed-menu');capture(w,'after-drink')
  if 'inventory pane' in state(w):
   cursor=int(re.search(r'inventory pane=\d+ equip=\d+ cursor=(\d+)',state(w)).group(1))
   print('selected after drinking',inventory_rows(w)[cursor],flush=True)
  game(w);shot(w,'','aftermath');summarize(w,'after');n.archive(w,w+'-paid')
  print('paid',proof(w+'-paid')[:4],flush=True)
 finally:n.step(w,'quit')
def reload(w,source):
 start(w,source)
 try:
  shot(w,'','continued');summarize(w,'kept');n.archive(w,w+'-kept')
  assert proof(w+'-kept')==proof(source)
 finally:n.step(w,'quit')
if __name__=='__main__':
 heal('recover');reload('recover-again','recover-paid')
