from replay import *
def send(w,t,keys,show=False):
 n.step(w,keys+';wait .32;charge;wait .19'+(';scene '+t+';wait .32' if show else ''))
 z=state(w)
 obs=[line for line in z.splitlines() if line.startswith(('zone=','subject ','effects=','patch frame='))]
 extra=(r/w/'charge.txt').read_text().splitlines()[-1]
 (r/w/(t+'.txt')).write_text(z)
 (r/w/(t+'.obs')).write_text('\n'.join(sorted(obs)+[extra])+'\n')
 print(w,t,z.splitlines()[0],obs[0],extra.split(',')[-1],[x[5:] for x in z.splitlines() if x.startswith('log:')][-4:],flush=True)
 return z
def learn(w):
 start(w,'../CombatBonus20261216/earned-save')
 try:
  send(w,'skills','watch;tap X;wait .29;rep 12 E;wait .26;rep 10 Down;wait .34')
  capture(w,'pick')
  labels=(r/w/'pick.labels.txt').read_text()
  assert '> Disengage' in labels,labels[:440]
  a=send(w,'earned','tap Enter;wait .3;tap Right;tap Enter;wait .45;tap Escape;wait .26')
  assert 'Learned Disengage.' in a and a.startswith('input=Normal')
  n.archive(w,w+'-save')
 finally:n.step(w,'quit')
def trial(w,mode,src=None):
 start(w,src or 'learn-save')
 try:
  if src:
   z=send(w,'continued','watch')
   a=(r/src[:-5]/'out.obs').read_text();b=(r/w/'continued.obs').read_text()
   assert a==b,(a,b)
   n.archive(w,w+'-resaved');return
  setup={'unready':'stage-charge Cudgel empty','partial':'stage-charge original paired','hidden':'stage-charge original paired hidden'}.get(mode,'watch')
  a=send(w,'aim',setup+';wait .22;tap Digit4;wait .27')
  key={'escape':'Escape','north':'Numpad8','south':'Numpad2','east':'Numpad6','partial':'Numpad4','hidden':'Numpad4','unready':'Numpad2','retry':'Numpad8','diagonal':'Numpad1','pad':'Numpad8'}[mode]
  seq='paddirected 0 1 South north' if mode=='pad' else 'tap '+key
  if mode=='retry':
   send(w,'blocked',seq,True);seq='tap Digit4;wait .33;tap Numpad2'
  b=send(w,'out',seq+';wait 1.0',True)
  assert b.startswith('input=Normal')
  n.step(w,'tap F2;wait .38');capture(w,'report');n.step(w,'tap Escape;wait .28')
  n.archive(w,w+'-save')
 finally:n.step(w,'quit')
if __name__=='__main__':
 if sys.argv[1]=='learn':learn('learn')
 else:trial(*sys.argv[1:])
