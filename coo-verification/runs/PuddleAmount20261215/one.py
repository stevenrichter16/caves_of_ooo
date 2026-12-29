from first import *
def near(w):
 start(w,'late')
 try:
  net(w,'late');n.step(w,'tap Numpad5;wait 0.25');bank(w,'next');n.archive(w,'ready');notes('ready')
 finally:n.step(w,'quit')
near('one')
