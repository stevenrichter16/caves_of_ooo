from ground import *
def look(w):
 with session(w,src) as j:
  a=act(w,'prepare-pull;wait .23','setup')
  b=act(w,'tap Digit3;wait .42','focus',True)
  z=act(w,'tap Escape;wait .28','decline')
  print('Focus',mode(b),place(b),brief(b)[-2:],flush=True)
  assert snapshots(a)==snapshots(z) and mode(z)=='Normal'
if __name__=='__main__':look(sys.argv[1])
