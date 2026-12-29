from inspectiron import *
def skirt(w):
 start(w,'east-landing')
 try:
  n.step(w,'rep 6 S;wait 0.3');log(w);n.archive(w,w+'-turn')
  n.walk(w,w+'-turn',20,18,w+'-bend');log(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 skirt('southern')
 beside('iron','southern-bend',pay=True)
