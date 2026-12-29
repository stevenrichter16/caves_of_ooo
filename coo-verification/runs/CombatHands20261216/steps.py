from recovery import *
armed='../UnstakeCordSnare20261214/new-armed'
snared='../UnstakeCordSnare20261214/sprung'
def rows(st):
 return ' | '.join(t[:156] for t in st.splitlines() if t.startswith(('input=','zone=','effects=','log:')))
def act(w,key,tag,savepic=True):
 if savepic:st=shot(w,'tap '+key if key else '',tag)
 else:
  n.step(w,'tap '+key+';wait 0.2')
  st=state(w)
  (r/w/(tag+'.txt')).write_text(st)
 print('=>',tag,rows(st)[:600],flush=True)
 return st
def series(w,save,sequence):
 start(w,save)
 try:
  print('INITIAL',rows(state(w)),flush=True)
  for key,tag in sequence:
   st=act(w,key,tag)
   if not st.startswith('input=Normal\n'):break
  if st.startswith('input=Normal\n'):n.archive(w,w+'-saved')
 finally:n.step(w,'quit')
if __name__=='__main__':series('loop',armed,[('D','caught'),('A','leave'),('W','north'),('Period','wait'),('A','return')])
