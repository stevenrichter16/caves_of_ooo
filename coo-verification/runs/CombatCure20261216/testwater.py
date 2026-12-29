from relief import *
def water(w):
 with session(w,'water-saved'):
  s,o=step(w,'wait .1','arrive',True)
  s,o=step(w,'tap Period','taken',True)
  if 'ParchedEffect' in o:
   s,o=step(w,'tap Period','later',True)
  print('WATER',w,o[:204], [l for l in s.splitlines() if l.startswith("log:")][-5:],flush=True)
  n.archive(w,w+'-saved')
if __name__=='__main__':water(sys.argv[1])
