from passage import *
def recheck():
 w='finish'
 speak(w)
 check(w,'rep 10 Period')
 assert now(w)==5730 and 'closed=False' in held(w)
 check(w,'rep 3 Period')
 assert '17868 phase=Returning' in info(w) and now(w)==5760
 check(w,'rep 3 Period')
 assert 'closed=True' in held(w)
 check(w,'rep 11 Period')
 assert 'phase=Delivered' in info(w) and now(w)==5900
 a=reveal(w,'W','proof-collect');print(a[:16])
 send(w,a,'collect clay payment')
 check(w)
 assert 'coin=16' in info(w)
 rest(w,'final-paid')
 w='finishagain'
 openat(w,'final-paid')
 check(w)
 a=reveal(w,'W','proof-receipt');print(a[:15])
 assert 'coin=16' in info(w) and not any('collect clay payment' in x for x in a)
 leave(w);closebuild(w)
 w='finishshut'
 openat(w,'loaded-shut')
 check(w,'tap Period');trace(w)
 assert 'at=57,13 ' in info(w) and 'closed=False' in held(w)
 check(w,'tap Period')
 n.step(w,'scene exits')
 check(w,'rep 2 Period');trace(w)
 assert 'at=57,11 ' in info(w) and 'closed=True' in held(w)
 n.step(w,'scene closes')
 check(w,'rep 11 Period')
 assert 'phase=Delivered' in info(w)
 rest(w,'final-interrupted')
if __name__=='__main__':recheck()
