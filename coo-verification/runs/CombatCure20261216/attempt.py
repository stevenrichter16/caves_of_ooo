from replay import *
import contextlib,re
seed='../../checkpoints/FrostSpringTrap20261127/ArmedWater'
@contextlib.contextmanager
def session(w,source=seed):
 start(w,source)
 try:yield
 finally:n.step(w,'quit')
def step(w,k,tag,pic=False):
 n.step(w,k+';wait .41;fog-read'+(';scene '+tag+';wait .2' if pic else ''))
 s=state(w);o=(r/w/'fog.txt').read_text().splitlines()[-1]
 (r/w/(tag+'.txt')).write_text(s);(r/w/(tag+'.obs')).write_text(o+'\n')
 print(tag,s.splitlines()[0],o,[x[:96] for x in s.splitlines() if x.startswith('log:')][-2:],flush=True)
 return s,o
