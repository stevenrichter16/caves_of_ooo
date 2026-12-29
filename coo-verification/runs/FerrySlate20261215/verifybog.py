from bog import *
def counts(src):
 a=read(r/src);f=a['field_ref']
 return {i:f(b,'Volume') for k,(i,bp,b) in a['entries'].items() if i in ['8822','10327','10346']}
def check(w):
 start(w,'reedbank-drank')
 try:
  for key,title,what,info in [('A','peat','water','electrical'),('Numpad7','mire','bog mire','Agility')]:
   rows=look(w,key,title);assert 'fill with '+what in ' '.join(rows)
   n.pick(w,rows,'examine')
   text=' '.join(n.snap(w,title+'-facts')[:31]);print(title,text[:482],flush=True)
   assert text.count('On the ground:')==1 and 'On the ground: '+what in text and info in text and text.count('SURFACE DETAILS')==1
   capture(w,title+'-reader');game(w)
  assert store(w,'before')[:3]==(3050,(16,12),'40/40')
  pack(w);select(w,'tonic flask');print(itemopts(w));capture(w,'choice')
  n.cmd(r/'play.py','pick',w,'fill with water');watch(w);game(w)
  assert store(w,'draw')[:2]==(3060,(16,12))
  print('draw',counts(w+'-draw'),flush=True);assert counts(w+'-draw')==counts('peat-C-filled')==counts('peat-pack-filled')
 finally:n.step(w,'quit')
def refresh(w,src,drink):
 start(w,src)
 try:
  store(w,'continued');assert counts(src)==counts(w+'-continued')
  pack(w);select(w,'tonic flask');opts=itemopts(w);print(w,opts[:5],flush=True)
  assert any('drink water' in opt for opt in opts)==drink
  if drink:
   n.cmd(r/'play.py','pick',w,'drink water');watch(w);game(w);store(w,'sipped');print('sip',counts(w+'-sipped'),flush=True)
   assert counts(w+'-sipped')=={'8822':60,'10327':66,'10346':3}
   rows=look(w,'A','topup');n.pick(w,rows,'fill with water');watch(w);game(w);store(w,'topped')
   print('top up',counts(w+'-topped'),flush=True);assert counts(w+'-topped')=={'8822':60,'10327':65,'10346':4}
 finally:n.step(w,'quit')
if __name__=='__main__':
 check('bank')
 refresh('water','bank-draw',True)
 refresh('mire','mire-pack-filled',False)
