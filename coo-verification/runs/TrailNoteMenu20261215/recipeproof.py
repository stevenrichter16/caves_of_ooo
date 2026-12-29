from pressfield import *
def browse(w,src='original-recipes-learned'):
 start(w,src)
 try:
  pack(w);n.step(w,'rep 3 Tab;wait 0.24;tap P;wait 0.3')
  rows=n.snap(w,'start');assert '[+] Alchemy supplies' in rows
  n.step(w,'rep 4 Down;tap Enter;wait 0.42;rep 1 Down;wait 0.3')
  for j in range(18):
   rows=n.snap(w,'list'+str(j));print(j,rows[15:24],rows[-11:],flush=True)
   if j==0 and not any('[-] Alchemy' in t for t in rows):
    print(rows);return
   if any('ember-fruit > [Cyan mark]' in t for t in rows) and any('ember-fruit > [Garden water]' in t for t in rows):
    capture(w,'recipes');print('found',rows,flush=True);break
   n.step(w,'rep 5 Down;wait 0.30')
  game(w);n.archive(w,w+'-back');assert contents(src)==contents(w+'-back')
 finally:n.step(w,'quit')
if __name__=='__main__':
 import sys
 browse(sys.argv[1])
