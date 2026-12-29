from passage import *
old='../HousingPeat20261217/'
def promise(w='prep'):
 openat(w,old+'meal-box')
 a=reveal(w,'D','proof-offer');print(a[:32],flush=True)
 send(w,a,'offer dried meat')
 check(w);assert 'offer=True' in info(w) and now(w)==5570
 n.archive(w,'offered')
 check(w,'rep 2 W');assert xy(w)==(57,11)
 turnDoor(w,'S','close','shut')
 check(w,'rep 4 W;tap A;tap Numpad7');assert xy(w)==(55,6) and now(w)==5660
 rest(w,'promised')
def bookmeal(w,hurt=True,offer=True):
 openat(w,'promised' if offer else old+'meal-counter')
 check(w,'guestwound' if hurt else 'wait .08')
 assert ('hp=11 ' if hurt else 'hp=20 ') in info(w)
 a=reveal(w,'W','proof-buyer' if w=='hurt' else 'offer')
 print(a[:22],flush=True)
 check(w,'tap V')
 assert 'escrow=16' in info(w) and now(w)==5670
def pickup(w):
 check(w,'rep 13 Period')
 assert '17868 phase=Returning' in info(w) and now(w)==5800 and 'payout=16' in info(w)
def skip(w):
 check(w,'tap Period')
 assert 'at=57,12 ' in info(w) and 'offer=False' in info(w) and 'meat=1' in info(w)
 check(w,'rep 13 Period')
 assert 'phase=Delivered' in info(w) and now(w)==5940 and 'payout=16' in info(w)
 rest(w,w+'-home')
if __name__=='__main__':promise()
