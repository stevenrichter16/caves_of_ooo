from meal import *
def onebefore(w):
 start(w,'earlier-near')
 try:
  rows=look(w,'Numpad9','many');n.pick(w,rows,'cook');a=n.snap(w,'items');n.pick(w,a,'hearthbulb');watch(w);game(w)
  n.archive(w,w+'-single');check(w+'-single')
  rows=look(w,'Numpad9','one');capture(w,'old-one');game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':onebefore('old')
