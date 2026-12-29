from checkaim import *
def run(tag,key):
 w='motion-'+tag
 start(w,src)
 try:
  before=state(w);assert 'tick=3610 ' in before and 'BleedingEffect' in before
  data=shot(w,'tap '+key+';wait 0.72',tag)
  print('\n'.join(l[:175] for l in data.splitlines() if l.startswith(('effects=','log:'))),flush=True)
  if data.startswith('input=Normal\n') and 'hp=0 ' not in data:
   n.archive(w,w+'-saved')
   print(proof(w+'-saved')[:5],flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':
 for word,key in [('west','A'),('north','W'),('wait','Period')]:run(word,key)
