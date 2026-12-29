from playbench import *
def nearby():
 w='refusal'
 begin_tool(w)
 check=(r/w/'pantry.txt').read_text().splitlines()[-1]
 try:
  blocked=show(w,'blocked','tap Right')
  assert any('2 lb' in t for t in blocked),blocked
  answer=show(w,'after-key','tap Enter;wait .33')
  print(answer[-8:],flush=True)
  assert 'tick=4300' in oset(w) and (r/w/'pantry.txt').read_text().splitlines()[-1]==check
 finally:n.step(w,'quit')
 w='travel'
 start(w,'departure-save')
 try:
  n.step(w,'pantry')
  ta=(r/w/'pantry.txt').read_text().splitlines()[-1]
  tb=(r/'departure'/'pantry.txt').read_text().splitlines()[-1]
  print(ta,tb,flush=True)
  assert ta==tb and 'weight=21/150' in ta and 'SteamCondenser' in ta.split('holds=')[0]
 finally:n.step(w,'quit')
if __name__=='__main__':nearby()
