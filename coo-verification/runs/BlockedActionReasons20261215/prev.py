from confirm import *
def check_reason(w):
 s='../PackedTray20261215/full'
 start(w,s)
 try:
  zero=show(s)
  locate(w);choose(w,'gather the vent scale');print('before',capturetext(w,'selected')[-287:],flush=True);n.step(w,'tap Enter;wait 0.32')
  print('after',capturetext(w,'attempt')[-395:],flush=True)
  game(w);log(w);n.archive(w,w+'-kept');assert show(w+'-kept')==zero
 finally:n.step(w,'quit')
if __name__=='__main__':check_reason('before')
