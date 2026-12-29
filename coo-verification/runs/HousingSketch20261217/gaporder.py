from refitplay import *
def last(w,door):
 openat(w,'south-gap')
 if door:place(w,0,1,0,1,'hinged timber door','newdoor')
 move(w,0,0)
 for x in (0,1):place(w,x,-1,0,-1)
 place(w,1,-1,1,-1)
 for y in (-1,0):place(w,1,y,1,0)
 move(w,1,1)
 a=reveal(w,'D','last')
 print('last',w,now(w),a,flush=True)
 leave(w)
 rest(w,w+'-last')
if __name__=='__main__':
 last('firstdoor',True)
 last('nodoor',False)
