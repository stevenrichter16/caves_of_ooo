exec(open('gas-baseline.py').read().split('if __name__')[0])
def examine(w,src):
 start(w,src)
 try:
  gas(src)
  rows=n.cm(w,'D','current'); print(rows[:11],flush=True)
  n.step(w,'tap F1;wait 0.33');print(state(w)[:115],flush=True);snap(w,'detail')
  n.archive(w,w+'-end') if state(w).startswith('input=Normal') else back(w)
 finally:n.step(w,'quit')
examine(args[1],args[2])
