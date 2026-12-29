from matched import *
def inspectboth(w,src):
 start(w,src)
 try:
  receipt(src)
  for d,name in [('Numpad3','southeast'),('S','south')]:
   rows=n.cm(w,d,'look-'+name);print(name,rows[:21],flush=True)
   if any(x.lower()=='examine' for x in rows):
    n.pick(w,rows,'examine');n.step(w,'wait 0.23');print(capturetext(w,'examine-'+name)[:550],flush=True)
   game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':inspectboth('inspect-southeast','southeast-kept')
