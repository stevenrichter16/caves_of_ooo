from serve import *
def arrival(w,src,early=False):
 openat(w,src)
 check(w,'guestpoison' if early else 'wait .04')
 a=reveal(w,'W','proof-quote' if w=='sick' else 'sale')
 print(a[-1],flush=True)
 check(w,'tap V')
 assert 'escrow=16' in info(w)
 check(w,'rep 11 Period')
 assert 'at=57,12 ' in info(w) and now(w)==5780,info(w)
 if not early:check(w,'guestpoison')
 check(w,'rep 2 Period')
 assert 'phase=Returning' in info(w) and now(w)==5800
def baseline():
 for w,early in [('early',True),('late',False)]:
  arrival(w,old+'meal-counter',early)
  check(w,'tap Period')
  rest(w,w+'-state')
def prep():
 w='prepare'
 openat(w,old+'meal-box')
 check(w,'guestkit')
 assert 'doses=2' in info(w)
 a=reveal(w,'D','choices');print(a[:28],flush=True)
 leave(w);rest(w,'aid-box')
if __name__=='__main__':baseline();prep()
def offerkit(w='grant'):
 openat(w,'aid-box')
 a=reveal(w,'D','before');print(a[:26],flush=True)
 key=n.key(a,'offer sumpsieve')
 distance=len([i for i in a[:a.index(key.lower())] if re.fullmatch('[a-z]',i)])
 do(w,f'rep {distance} Down')
 print(n.snap(w,'proof-dressing')[-2:],flush=True)
 check(w,'tap Enter');assert 'offer=True' in info(w) and 'doses=2' in info(w)
 n.archive(w,'granted')
 check(w,'rep 2 W')
 turnDoor(w,'S','close','shut')
 check(w,'rep 4 W;tap A;tap Numpad7');assert xy(w)==(55,6) and now(w)==5660
 rest(w,'dressing-counter')
def sick():
 w='sick'
 arrival(w,'dressing-counter')
 assert 'poison=3' in info(w) and 'doses=2' in info(w)
 rest(w,'before-treatment')
 w='treat'
 openat(w,'before-treatment')
 check(w)
 assert 'poison=3' in info(w) and 'doses=2' in info(w)
 check(w,'tap Period')
 assert 'at=57,13 ' in info(w) and 'poison=0' in info(w) and 'doses=1' in info(w) and 'meat=1' in info(w)
 rest(w,'treated')
 w='recovered'
 openat(w,'treated')
 check(w,'rep 14 Period')
 assert 'phase=Delivered' in info(w) and now(w)==5950 and 'payout=16' in info(w)
 a=reveal(w,'W','paid')
 send(w,a,'collect clay payment')
 check(w,'tap Numpad3;tap D;rep 4 S');assert xy(w)==(57,11)
 turnDoor(w,'S','open','back')
 check(w,'rep 2 S')
 a=reveal(w,'D','proof-result')
 print(a[:18],flush=True)
 assert any('field dressing for poison' in x for x in a)
 assert 'coin=16' in info(w) and 'doses=1' in info(w) and 'meat=1' in info(w)
 leave(w);rest(w,'settled')
def skipkit(w='well'):
 openat(w,'dressing-counter')
 check(w,'guestwound' if w=='injured' else 'wait .08')
 a=reveal(w,'W','sale')
 check(w,'tap V;rep 13 Period')
 assert 'phase=Returning' in info(w) and now(w)==5800
 check(w,'tap Period')
 assert 'at=57,12 ' in info(w) and 'doses=2' in info(w) and 'offer=False' in info(w)
 check(w,'rep 13 Period')
 assert 'phase=Delivered' in info(w) and now(w)==5940
 rest(w,w+'-done')
