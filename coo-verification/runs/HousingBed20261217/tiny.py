from peat import *
def walls(w):
 move(w,-2,-2)
 for dy in range(-2,2):place(w,-2,dy,1,0)
 for dx in range(3):place(w,dx,2,0,-1)
 for dy in range(0,-3,-1):place(w,3,dy,-1,0)
 place(w,1,-3,0,1)
 place(w,0,-3,0,1,'hinged timber door','door')
 check(w);n.step(w,'scene front');rest(w,'hut')
if __name__=='__main__':
 w='around';openat(w,'planned');walls(w)
