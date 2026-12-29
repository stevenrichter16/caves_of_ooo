from attempt import *
def run(w):
 with session(w):
  step(w,'wall-case clear','base',True)
  step(w,'tap Digit3','aim',True)
  step(w,'tap Numpad6;wait 1.5','cast',True)
  n.archive(w,w+'-save')
  step(w,'wait 1','still',True)
  step(w,'tap Period','wait',True)
  step(w,'rep 6 Period','melt',True)
if __name__=='__main__':run(sys.argv[1])
