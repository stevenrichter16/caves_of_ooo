from wet import *
def bottles_now(s):
 a=read(r/s);f=a['field_ref']
 return sorted((i,f(b,'Volume'),b'\x01\x04acid' in b,b'\x01\x05water' in b)for i,bp,b in a['entries'].values() if f(b,'InInventory')==a['pid'] and bp=='LiquidFlask')
def run(w,mode):
 src='whole-in' if mode=='whole' else 'earlier-in'
 start(w,src)
 try:
  prior=amount(src);assert prior[1]==60
  rows=n.cm(w,'Period','seen');print('C',rows[:28],flush=True)
  assert sum('rinse acid' in t.lower() for t in rows)==1
  if mode in ('ground','whole'):
   print(row(w, rows, 'rinse acid','underfoot')[-237:],flush=True)
   n.pick(w,rows,'rinse acid');game(w)
  else:
   game(w);n.archive(w,w+'-back');assert amount(w+'-back')==prior
   options=flask(w,1);print('rows',options[:20],flush=True);assert sum('rinse acid' in t.lower() for t in options)==1
   want='1/12 to 2/12' if mode=='transfer' else 'rinse acid'
   choose(w,want);print(capturetext(w,'paid')[-399:],flush=True);n.step(w,'tap Enter;wait 0.4');game(w)
  n.archive(w,w+'-after');log(w);s,amt,moist=amount(w+'-after')
  assert s[0]==2760 and s[2]=='337/400' and s[3][2]==('2235',4)
  if mode=='transfer':
   assert s[3][0][1]==0 and s[3][1][1]==2 and amt==25
   rows=n.cm(w,'Period','transferred');row(w,rows,'rinse acid','single');n.pick(w,rows,'rinse acid');game(w);n.archive(w,w+'-twosteps');amount(w+'-twosteps')
  else:
   assert amt==5 and moist==.99 and s[3][0][1]==0 and s[3][1][1]==0
   assert bottles_now(w+'-after')==bottles_now('whole-out')
 finally:n.step(w,'quit')
def kept(w,src):
 start(w,src)
 try:
  n.archive(w,w+'-kept')
  assert amount(w+'-kept')==amount(src);assert bottles_now(w+'-kept')==bottles_now(src)
  rows=n.cm(w,'Period','remaining');print(rows[:24],flush=True)
  assert not any('rinse acid' in x for x in rows);game(w)
  n.step(w,'tap D;wait 0.3');n.archive(w,w+'-bank');s,amt,moist=amount(w+'-bank');assert amt==0 and s[1]==(50,17)
 finally:n.step(w,'quit')
if __name__=='__main__':
 name=sys.argv[1];modes=sys.argv[2:]
 for mode in modes:
  if mode=='kept':kept(name+'-kept',name+'-ground-after')
  else:run(name+'-'+mode,mode)
