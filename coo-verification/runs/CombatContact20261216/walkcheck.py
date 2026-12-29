from rangeplay import *
def checkpoint(w,k,name,expected=None):
 s=shot(w,k,name)
 print(' '.join(s.splitlines()[:2]),next(x for x in s.splitlines() if x.startswith('world=')),flush=True)
 if expected: assert expected in s
 return s
def cross():
 start('new-entry','approach')
 try:
  s=checkpoint('new-entry','tap S;wait .57','cross','zone=Overworld.11.11.0 at=40,0 tick=140')
  n.archive('new-entry','admitted')
 finally:n.step('new-entry','quit')
def old():
 start('old-saved','missed')
 try:
  s=checkpoint('old-saved','wait .23','kept','world=64 disposition=1')
  assert 'tick=140 hp=40' in s
  n.archive('old-saved','kept')
 finally:n.step('old-saved','quit')
def get():
 w='recover'
 start(w,'approach')
 s=checkpoint(w,'rep 4 W','dropped','at=40,20')
 print([l[:135] for l in s.splitlines() if l.startswith(('see:','log:','focus='))][:4])
 s=checkpoint(w,'tap G;wait .32','pickup')
 print([l[:185] for l in s.splitlines() if l.startswith(('forge menu','log:','UI '))][:7])
if __name__=='__main__':
 old();cross()
