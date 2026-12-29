from med import *
def former():
 w='old-meal'
 openat(w,'../HousingServing20261217/before-bite')
 check(w)
 assert 'meat=1 offer=True' in info(w)
 check(w,'tap Period')
 assert 'meat=0 offer=False' in info(w) and 'hp=11 ' not in info(w)
 rest(w,'meal-after')
def atbox():
 w='at-box'
 openat(w,'granted')
 a=reveal(w,'D','recall')
 print(a[:23],flush=True)
 send(w,a,'withdraw the dressing')
 check(w)
 assert 'doses=2' in info(w) and 'offer=False' in info(w)
 rest(w,'kit-back')
def branch():
 w='sick-earlier'
 arrival(w,'dressing-counter',True)
 check(w,'tap Period')
 assert 'at=57,12 ' in info(w) and 'doses=2' in info(w) and 'poison=0' in info(w)
 rest(w,'lapsed')
if __name__=='__main__':former();atbox()
