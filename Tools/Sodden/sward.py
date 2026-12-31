"""Grounded stubble and laid rushes. Coordinates face up, grass roots stay outside
the parting and wind masks. Pack this plate into the low 3 bits of the root field."""
import math
import random
from ink import np, palette, proof

def sward(w,h,output):
    rng=random.Random(240977)
    data=np.zeros((h,w),np.uint8)
    pick=rng.randrange
    # Lay a short stroke, bending above its heavy root. The upper tip is a
    # single pixel. Never place a seed head on a non-harvestable rosette.
    def tuft(x,y,n,r,dry):
        wind=pick(-2,3)
        for k in range(r+1):
            u=x+pick(-r,r+2)
            for i in range(pick(2,6)):
                data[(y+pick(-2,1))%h,(u+i)%w]=1
        for b in range(n):
            rx=pick(-r//2,r//2+1)
            ry=pick(-1,2)
            run=wind+pick(-r-1,r+2)+rx//2
            rise=pick(2,r+4)
            if abs(run)>rise:rise=max(2,rise-2)
            span=max(abs(run),rise)
            ochre=pick(6)<(4 if dry else 1)
            for i in range(span+1):
                u=i/span
                a=(x+rx+round(run*u))%w
                v=(y+ry+round(rise*(u+.85*u*(1-u))))%h
                if u<.65 and data[v,(a-1)%w]<2:data[v,(a-1)%w]=2
                if u<.24:k=2
                elif u<.59:k=3 if ochre else 4
                elif u<.95:k=6 if ochre else 5
                else:k=7 if ochre and pick(4)==0 else 6 if ochre else 5
                data[v,a]=k
    def fall(x,y,sign):
        n=pick(5,16)
        s=pick(-4,3)
        for i in range(n):
            if i==4 and pick(5):continue
            b=(y+round(i*s/n+1.3*math.sin(i*3/n)))%h
            a=(x+i*sign)%w
            if i+3<n:data[(b-1)%h,a]=1
            data[b,a]=3 if i<2 or i>n-3 else 6
    # Six readings. Upright, mown, wave, blades in the lee, paired, and the
    # broken sweep. Keep the footprint of each clump inside a handful of cells.
    def patch(x,y,style):
        count=[4,6,6,4,2,5][style]
        for i in range(count):
            dry=style in (1,3,5)
            u,v=x+pick(-9,10),y+pick(-6,5)
            if style==0:r=pick(3,6)
            elif style==1:r=pick(1,3);u+=i*5
            elif style==2:r=pick(2,5);u+=i*6;v+=round(6*math.sin(i*.8))
            elif style==3:r=pick(2,5);u+=i*2;v+=i*2
            elif style==4:r=pick(3,5);u+=i*12
            else:r=pick(1,4);u+=i*7;v-=2*i
            if style>=3 and i==0:fall(u+pick(-4,8),v-2,1 if pick(2) else -1)
            tuft(u,v,pick(3,5+r),r,dry)
    for j in range(6):
        patch(15+(j%3)*68,24+(j//3)*38,j)
    colors=palette('44502e 252e22 182621 573d2b 314727 788537 a0763b d8af5a')
    proof(output/'Grass-forms.png',colors[data[:80,:204][::-1]],5)
    data.fill(0)
    for j in range(147):
        x,y=pick(w),pick(h)
        style=pick(6)
        patch(x,y,style)
        if j%3!=0:
            for k in range(pick(3,9)):
                u,v=x+pick(-46,53),y+pick(-24,26)
                if k%3==0:fall(u,v,1 if pick(2) else -1)
                else:tuft(u,v,pick(2,6),pick(1,4),style in (3,5))
    proof(output/'Grass-1x.png',colors[data[250:696,442:1174][::-1]])
    return data
