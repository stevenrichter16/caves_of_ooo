from tally import *
def readhere(w,src):
 start(w,src)
 try:
  entry(src);a=look(w,'A','sack');n.pick(w,a,'open');n.step(w,'rep 2 Down;wait 0.23')
  print('STORED',capturetext(w,'stored')[:600],flush=True)
  n.step(w,'tap F1;wait 0.44')
  print('INSPECT',capturetext(w,'info')[:630],flush=True);game(w);n.archive(w,w+'-back');entry(w+'-back')
 finally:n.step(w,'quit')
if __name__=='__main__':readhere('tally-inspect','tally-cache-stored')
