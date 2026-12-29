from pair import *
def shot(w,keys,tag):
 n.step(w,(keys+';' if keys else '')+'wait 0.32;scene '+tag+';wait 0.14')
 info=state(w)
 print(tag,' '.join([t for t in info.splitlines() if t.startswith(('input=','zone=','cursor=','focus=','aim='))])[:640],flush=True)
 (r/w/(tag+'.txt')).write_text(info)
 return info
def aim(w):
 pack(w);select(w,'healing tonic');print('OPTIONS',itemopts(w),flush=True)
 choose(w,'throw');n.step(w,'tap Enter;wait 0.4');print(state(w)[:260],flush=True);assert 'input=ThrowTargeting' in state(w)
def stop(w):
 n.step(w,'tap Escape;wait 0.32');log(w)
 print('cancel',state(w).splitlines()[0],flush=True)
 if not state(w).startswith('input=Normal\n'):game(w)
 assert state(w).startswith('input=Normal\n')
def first(w):
 start(w,src)
 try:
  shot(w,'tap L;wait 0.21;tap S','look-dry')
  shot(w,'tap D','look-wet')
  stop(w);aim(w)
  shot(w,'tap S','aim-dry');shot(w,'tap D','aim-wet')
  shot(w,'tap Tab','ground')
  stop(w);n.archive(w,w+'-exit');assert proof(w+'-exit')==proof(src)
 finally:n.step(w,'quit')
if __name__=='__main__':first('aim-baseline')
