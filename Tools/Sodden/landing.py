"""Native 96 × 48 structure proofs for the 18,2 raised surface. Bottom left origin."""
import sys
from ink import *

class Beam:
    def __init__(self):
        self.v=np.zeros((48,96),int)
    def rect(self,x,y,w,h,c):
        self.v[max(0,y):min(48,y+h),max(0,x):min(x+w,96)]=c

def structure(kind):
    beam=Beam()
    draw=beam.rect
    for i in range(96):
        t=i%48
        height=(abs(t-23)//9 if kind in (0,2) else (i//7)%2)
        draw(i,12,1,12,1)
        draw(i,18+height,1,23-height,2)
        if kind in (0,4,5): draw(i,40,1,3,1)
        if kind in (1,3,5):
            draw(i,43+(abs(t-24)**2)//182,1,1,3)
        if kind in (2,4): draw(i,16,1,6,1)
        if kind==2: draw(i,12-abs(t-24)//5,1,8,1)
        if kind in (0,1,4,5):
            if (i+(i//22))%6==0: draw(i,21,1,17,1 if kind==0 else 2)
            if (i+(i//22))%6==1: draw(i,24,1,9,3)
        if kind in (2,3,5):
            for j in range(3 if kind!=5 else 1):
                draw(i,22+6*j,1,1,1 if kind==3 else 3)
                draw(i,23+6*j,1,1,2)
        if kind in (2,4) and t in (13,14,15,16,17):
            draw(i,4+abs(t-15),1,10,1)
        if kind==5 and t<10: draw(i,3+t,3,3,1)
    for x in [1,49,91]:
        if kind in (1,4):
            for j in range(12):
                draw(x+j,11-j,3,3,1)
                draw(x+12-j,11-j,3,3,1)
        if kind in (0,1,3,5):
            draw(x,0,6,21,1)
            draw(x+1,10,1,10,2)
            draw(x,16,5,2,3)
        if kind in (0,1,2,5):
            draw(x,39,5,9,1)
            draw(x+1,45,2,3,3)
        if kind==3:
            draw(x+15,7,11,7,1)
            draw(x+18,4,6,5,2)
        if kind==5:
            draw(x-1,13,8,3,2)
            draw(x+1,14,4,1,3)
            draw(x-1,0,11,1,1)
    return beam.v[::-1]
def plates(dest):
    keys=[structure(n) for n in range(6)]
    def strip(ks):
        out=np.zeros((54,308),int)
        for n,k in enumerate(ks):
            out[3:51,n*102+4:n*102+100]=k
        return out
    negative=palette('77968d 15242a')
    value=palette('46666a 191720 866052 d6ae79')
    blocks=np.vstack([negative[(strip(a)>0).astype(int)] for a in (keys[:3],keys[3:])]+
                     [value[strip([keys[k] for k in (1,2,5)])]])
    proof(dest/'Landing-1x.png',blocks)
    proof(dest/'Landing.png',blocks,4)
if __name__=='__main__': plates(Path(sys.argv[1]))
