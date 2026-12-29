from replay import *
def run(w,scene,src=None):
 start(w,src or '../CombatBonus20261216/study-slam-save')
 try:
  def send(t,seq):
   n.step(w,seq+';wait .32;charge;wait .16')
   raw=state(w)
   obs=[line for line in raw.splitlines() if line.startswith(('zone=','subject ','patch frame='))]
   extra=(r/w/'charge.txt').read_text().splitlines()[-1]
   (r/w/(t+'.txt')).write_text(raw)
   (r/w/(t+'.obs')).write_text('\n'.join(sorted(obs)+[extra])+'\n')
   print(w,t,raw.splitlines()[0],obs[0],obs[2:],extra.split(',')[-1],flush=True)
   return raw
  before=send('before','watch')
  if src:
   was=(r/src[:-5]/'result.obs').read_text()
   actual=(r/w/'before.obs').read_text()
   assert was==actual,(was,actual)
   n.archive(w,w+'-resaved');return
  setup={'pair':'behind','step':'step','cancel':'behind','wall':'stop','alone':'empty','hidden':'behind hidden','weak':'behind weak','pad':'behind'}[scene]
  aim=send('aim','stage-charge Cudgel '+setup+';wait .28;tap Digit4;wait .24')
  assert aim.startswith('input=AwaitingDirection')
  key='tap Escape' if scene=='cancel' else 'paddirected 0 1 South north' if scene=='pad' else 'tap Numpad8'
  result=send('result',key+';wait .9')
  print([x for x in result.splitlines() if x.startswith('log:')][-10:],flush=True)
  assert result.startswith('input=Normal')
  assert ('tick=3820' if scene=='cancel' else 'tick=3830') in result.splitlines()[1]
  n.step(w,'scene field;wait .25;tap F2;wait .39')
  capture(w,'report')
  n.step(w,'tap Escape;wait .23')
  n.archive(w,w+'-save')
 finally:n.step(w,'quit')
if __name__=='__main__':run(*sys.argv[1:])
