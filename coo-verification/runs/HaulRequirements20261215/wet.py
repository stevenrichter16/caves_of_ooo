from match import *
def paid(w,term,number=0):
 opts=itemopts(w);row=[i for i,v in enumerate(opts) if term.lower() in v.lower()][number]
 if row:n.step(w,f'rep {row} Down;wait 0.13')
 n.step(w,'tap Enter;wait 0.38');game(w)
def sip(w,idx):
 o=flask(w,idx);assert 'drink water' in str(o);paid(w,'drink water')
def amount(src):
 a=read(r/src);k=a['player'].find(b'LiquidCoveredEffect');covered=a['field_ref'](a['player'][k:][:390],'Amount') if k>=0 else 0
 b=a['player'];k=b.find(b'WetEffect');s=b[k:][:550];i=s.find(a['string']('Moisture'))
 m=a['struct'].unpack_from('<f',s,i+len(a['string']('Moisture')))[0] if i>=0 else 0
 print('coat',covered,m,flush=True);return (stats(src),covered,round(m,4))
def prepare():
 w='travel';start(w,origin)
 try:
  sip(w,1);n.archive(w,'sip1');s=stats('sip1');assert s[3][0][1]==1,s
  sip(w,2);n.archive(w,'sip2');s=stats('sip2');assert s[3][1][1]==2,s
 finally:n.step(w,'quit')
def branch(w,split):
 start(w,'sip2')
 try:
  sip(w,2 if split else 1);n.archive(w,w+'-dry');s=stats(w+'-dry');assert s[3][0][1]==int(split) and s[3][1][1]==2-int(split)
  n.step(w,'tap Numpad1;wait 0.35;tap D;wait 0.25');n.archive(w,w+'-acid');xx,amt,moist=amount(w+'-acid');assert amt>0 and xx[1]==(50,17)
  rows=n.cm(w,'Period','ground');print('ground',rows[:18],flush=True);game(w)
  opts=flask(w,1,True);print('opts',opts,flush=True)
  if not split:
   assert any('rinse acid' in v for v in opts);paid(w,'rinse acid');n.archive(w,'combined-result');amount('combined-result');log(w)
  else:
   choose(w,'transfer water');print(capturetext(w,'targets')[-534:],flush=True);n.step(w,'tap Enter;wait 0.32');game(w);n.archive(w,'first-pour');amount('first-pour');log(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 prepare()
 branch('split',True);branch('together',False)
