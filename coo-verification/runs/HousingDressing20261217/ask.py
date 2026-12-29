from peat import *
def talk(w,shut):
 openat(w,'hut')
 if shut:turnDoor(w,'S','close','shut')
 else:check(w,'tap Period')
 check(w,'rep 4 W;tap A;tap Numpad7');assert xy(w)==(55,6)
 n.archive(w,w+'-counter')
 a=reveal(w,'W','counter')
 print(a[:24],flush=True)
 n.step(w,'scene quote');return a
def travel(w,stop='Returning',limit=18):
 for j in range(limit):
  if ('phase='+stop) in (r/w/'clay.txt').read_text().splitlines()[-1]:return
  check(w,'tap Period')
 raise RuntimeError('stopped')
if __name__=='__main__':
 a=talk('blocked',True);leave('blocked');closebuild('blocked')
 w='standard';a=talk(w,False)
 if any('sell one measure' in i for i in a) and not 'Unavailable' in a:
  check(w,'tap V');travel(w);travel(w,'Delivered')
  rest(w,'open-paid')
