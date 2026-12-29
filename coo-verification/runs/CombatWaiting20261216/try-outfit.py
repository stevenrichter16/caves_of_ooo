from rangeplay import *
tab=';wait 0.19;'.join(['tap Tab']*5)
def see(w,k,tag):
 n.step(w,k+';wait 0.41;labels '+tag+';wait 0.15')
 st=state(w);(r/w/(tag+'.txt')).write_text(st)
 print(tag,st.splitlines()[:2],flush=True)
 print([x[:56] for x in st.splitlines() if x.startswith(('slots:','zone='))],messages(st)[-2:],flush=True)
 return st
def trykit(w):
 start(w,'marsh-out')
 try:
  st=see(w,'tap I;wait 0.18;'+tab,'outfits')
  assert 'inventory pane=5' in st
  st=see(w,'tap S;wait 0.25;tap Enter','saved')
  st=see(w,'tap Digit1','same')
  if 'inventory pane=5' not in st:return
  st=see(w,'tap Escape;wait 0.25;tap I;wait 0.31;tap E','off')
  if 'slots: Body (empty)' not in st:return
  st=see(w,'tap Escape','free')
  st=see(w,'tap I;wait 0.29;'+tab,'prepared')
  st=see(w,'tap Digit1;wait 0.6','different')
  if st.startswith('input=Normal'):
   n.archive(w,w+'-post')
 finally:n.step(w,'quit')
if __name__=='__main__':trykit('outfit-swap')
