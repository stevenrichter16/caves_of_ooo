from walkcheck import *
def take(w,k,tag,keep=False):
 s=checkpoint(w,k,tag)
 print([l[:150] for l in s.splitlines() if l.startswith(('log:','forge menu','UI World'))][-4:])
 if keep:n.archive(w,tag)
 return s
def changes(w,src):
 start(w,src)
 try:
  s=take(w,'wait .15','returning')
  print([l[:200] for l in s.splitlines() if l.startswith(('pack:','seen-role=haul','seen-role=trap'))])
  s=take(w,'tap D;wait .7','through',True)
 finally:n.step(w,'quit')
if __name__=='__main__':
 n.archive('recover','cut-slot');n.step('recover','quit')
 changes('reenter','cut-slot')
 start('hauling','beam-ready')
 s=take('hauling','tap C;tap D;wait .25;tap G;wait .45','grab')
 if s.startswith('input=Normal'):
  s=take('hauling','tap A;wait .3;tap W;wait .65','aside')
