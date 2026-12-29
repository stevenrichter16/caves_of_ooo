from dryfuel import *
src='spent-coals-putout'
def run(w,act):
 start(w,src)
 try:
  fr(src)
  rows=look(w,'D','ready');capture(w,'offered')
  if act=='light':n.pick(w,rows,'relight coals')
  elif act=='wait':game(w);n.step(w,'tap Period;wait 0.24')
  else:
   n.pick(w,rows,'fuel fire')
   rows=n.snap(w,'fuel')
   print('fuel',rows[:35])
   choice=next((line for line in rows if 'stoke' in line.lower()),None)
   if not choice:return
   n.pick(w,rows,choice)
  watch(w);game(w);n.archive(w,w+'-saved');fr(w+'-saved')
  rows=look(w,'D','after');capture(w,'result')
 finally:n.step(w,'quit')
if __name__=='__main__':
 import traceback
 for term in ['light','wait','stoke']:
  try:run('wet-'+term,term)
  except Exception:traceback.print_exc()
