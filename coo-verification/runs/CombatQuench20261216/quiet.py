from chase import *
def trial(kind,phase,mode,prefix):
 w=prefix+'-'+kind+'-'+str(phase)+'-'+mode
 with session(w,'../CombatGear20261216/proof-cancel-save') as j:
  a=state(w);assert 'tick=497' in a
  trace=';ear-state '+kind
  b=act(w,'ear-setup '+kind+';wait .24'+trace,'setup')
  if phase:
   b=act(w,('tap Period;wait .26;')*phase+'wait .37'+trace,'waits')
  cmd='tap Numpad7' if mode=='step' else 'tap Period'
  post=act(w,cmd+';wait .62'+trace,'after',mode=='step')
  print(w,(r/w/'phase.txt').read_text(),flush=True)
  n.archive(w,w+'-save')
if __name__=='__main__':
 for key in sys.argv[2:]:
  kind,phase,mode=key.split('-')
  trial(kind,int(phase),mode,sys.argv[1])
