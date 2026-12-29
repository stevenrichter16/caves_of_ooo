from timber import *
def warn(w):
 start(w,'peat-log-beside')
 try:
  rows=n.cm(w,'Numpad3','initial')
  n.step(w,'tap Down;wait 0.22');capture(w,'highlight')
  print((r/w/'highlight.labels.txt').read_text())
  game(w);n.archive(w,w+'-cancel');assert facts('peat-log-beside')==facts(w+'-cancel')
 finally:n.step(w,'quit')
if __name__=='__main__':warn('before-spill')
