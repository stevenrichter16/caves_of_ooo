from workjob import *
def pointer(w):
 job(w)
 before=held(w)
 rows=brief(w,'first','cook-click make steam condenser')
 assert held(w)==before and 'Confirm' in rows
 rows=brief(w,'outgoing','cook-click Box northeast')
 assert held(w)==before and 'northeast' in rows[-1] and 'Confirm' in rows
 payment(w,key='cook-click make steam condenser')
def picked(w,src):
 check(w,src)
 brief(w,"take","tap Enter;wait .32",False)
 leave(w)
 assert 'SteamCondenserx1' in held(w).split(' box=')[0]
 move(w,0,-1)
 turnDoor(w,"W","open","door")
 move(w,0,-3)
 assert 'SteamCondenserx1' in held(w).split(' box=')[0] and 'closed=False' in held(w)
 brief(w,"loaded","scene departure",False)
 n.archive(w,w+'-outside')
 closebuild(w)
def tight(w):
 job(w,tight=True)
 before=held(w)
 brief(w,'pack','tap RightArrow')
 brief(w,'no-slot','tap RightArrow')
 brief(w,'try','tap Enter')
 assert held(w)==before and state(w).startswith('input=WorldActionMenuOpen')
 leave(w)
 assert held(w)==before
 stock(w)
 brief(w,'choose','rep 3 Down;tap LeftArrow;tap Down')
 payment(w)
def hand(w):
 start(w,'second-box');do(w,'wait .1');stock(w);a=brief(w,'controller','rep 3 Down;tap LeftArrow;tap Down;pad DpadRight;pad DpadRight')
 assert 'northeast' in ' '.join(a)
 payment(w,key='pad South')
def yard(w):
 start(w,'../HousingRoom20261217/arrival-wood');do(w,'wait .1')
 place(w,0,0,0,1,'camp bench','outside')
 place(w,0,0,-1,0,'camp box','store')
 craftbox(w)
 closebuild(w)
 wold=w
 w=w+'use'
 job(w,wold+'-two',tight=True)
 payment(w)
def visit(w,src):
 check(w,src)
 leave(w);stock(w);leave(w);closebuild(w)
if __name__=='__main__':
 pointer('point')
 picked('collected','point-paid')
 tight('limited')
 visit('limitedcheck','limited-paid')
 hand('picked')
 visit('pickedcheck','picked-paid')
 yard('outside')
 visit('outcheck','outsideuse-paid')
