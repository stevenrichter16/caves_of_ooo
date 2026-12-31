"""Load the barrow at the peat cut. Author an unbroken strip on the LAND
side in native pixels, y from the working edge towards the uncut grass.
The long dark impression is bare soil. Nothing stands on it."""
from random import Random
from ink import np, proof, palette, Path

W,H = 1152,24
clay = palette('525834 4c4329 433427 271e1b 5c3626 83472c ac6f36 c49b5b')

def lift(kind):
    a=np.zeros((H,104),int)
    def bed(x,y,w,h,slope=0):
        for i in range(w):
            v=y+i*slope//w
            a[v:v+h,x+i]=2
            a[v+h-1,x+i]=3
            a[v,x+i]=5
            if i==0:a[v:v+h,x+i]=4
    if kind==0:
        for j in range(9):bed(6+j*10,3,9,7)
    if kind==1:
        for j in range(4):bed(6+j*12,3,11,7)
        for j in range(2):bed(13+j*12,11,11,7)
        bed(64,4,28,4,2)
    if kind==2:
        for j in range(5):bed(8+j*19,4,14,4,7)
    if kind==3:
        bed(5,10,28,4,-7);bed(22,14,28,4,-7)
        for j in range(4):bed(49+j*10,2,9,8)
    if kind==4:
        for j in range(3):bed(11+j*11,2,10,6)
        bed(19,9,10,6)
        for j in range(3):bed(52+j*7,3,4,8+j*2)
        bed(79,4,14,5,-3)
    if kind==5:
        bed(5,2,24,6,1)
        for j in range(3):
            bed(38+13*j,1,12,9-j)
            if not j:bed(37,11,12,7)
        bed(70,11,4,9);bed(76,10,4,7)
        bed(84,2,15,4)
    return a

def field(seed,bank):
    r=Random(seed)
    p=r.randrange
    a=np.zeros((H,W),np.uint8)
    def put(x,y,s):
        if 0<=y<H:a[y,x%W]=s
    def trail(x,y,n,c,s=0,h=1):
        for i in range(n):
            v=y+i*s//n
            for j in range(h):put(x+i,v+j,c)
    # Soil rolled outward from the face, fading between the shifts.
    v=p(3,9)
    for x in range(W):
        if x%3==0:v=max(1,min(10,v+p(-3,4)))
        for y in range(v+p(-1,2)):
            put(x,y,1 if p(8) and y>1 else 2)
    for _ in range(p(23,35)):
        x=p(W)
        for i in range(p(7,14)):
            trail(x+p(-14,14),p(1,14),p(2,6),p(1,3),p(-1,2))
    # Four, three, then two lifts. Do not close the rectangular dents.
    def cut(x,y,w,h):
        run=p(-1,2)
        for i in range(w):
            v=y+i*run//w
            for j in range(h):
                c=2
                if i<=1:c=3 if i==0 else 4
                elif j==h-1:c=3 if i<w-3 or p(2) else 2
                elif j==0:c=5 if p(5) else 4
                elif j==1 or p(9)==0:c=4
                if (i+j>0 and i+j<w+h-2) or p(3):put(x+i,v+j,c)
        if p(3):trail(x+p(1,4),y,p(2,5),6)
        if p(3)==1:trail(x+w-1,y+1,1,5,0,p(1,5))
        if p(3):trail(x+p(1,4),y+h,p(2,6),1)
    x=p(8,53)
    while x<W-70:
        n=p(2,5); tall=p(4)==0
        y=p(1,4)
        for k in range(n):
            w=p(8,15)
            if bank:
                h=p(6,10);cut(x,y,w,h)
                if tall and k<2:cut(x+1,y+h+1,w-1,6)
            x+=w+p(0,3)
        # Thin end of a haul. Keep it flat, pointed and well below a plank.
        slide=p(-4,6)
        for j in range(p(3,8)):
            t=p(3,12)
            span=p(8,26)
            trail(x+p(-1,6),t,span,2,slide,p(1,3))
            if p(4)==0:trail(x+p(7,15),t-1,p(3,9),4,slide//2)
        # Loose fibres and fragments, under the scale of an item or print.
        for j in range(p(6,16)):
            u=x+p(-29,19); v=p(1,18)
            trail(u,v,p(1,4),3)
            trail(u-1,v+1,p(1,4),p(4,7))
        if p(5)==0:trail(x-5,p(5,11),p(6,14),7,p(-5,6))
        x+=p(49,139) if bank else p(90,204)
    if not bank:
        # Water receded from the receiving side. Fewer long marks.
        for n in range(17):
            u=p(W);v=p(7)
            trail(u,v,p(3,17),4)
            trail(u+p(-2,4),v+1,p(2,9),5)
    return a

def timber():
    # Fibres stripped off a load on the last turn. Keep the immediate
    # board out of the marks. Their skirts end inside the dry neighbors.
    a=np.zeros((96,W),np.uint8)
    for k in range(24):
        r=Random(4401+k)
        p=r.randrange
        def put(x,y,c):
            if abs(x)>15 or abs(y)>33 or (abs(x)>=8 and abs(y)>23):return
            a[36+y,24+48*k+x]=c
        for x in range(-15,16):
            for y in range(-31,32):
                if abs(x)<8 and abs(y)<12:continue
                q=(x/15)**2+(y/31)**2+p(-4,5)*.045
                if q<.97:put(x,y,1 if q>.62 and p(8) else 2)
                if q<.51 and not p(4):put(x,y,4)
        for end in [-1,1]:
            shift=p(-2,3)
            for j in range(p(2,4)):
                x=-5+j*4+p(2); n=p(8,19)
                for i in range(n):
                    x1=x+i*shift//n
                    y=end*(12+i)
                    if p(10):put(x1,y,3)
                    if i<n-3:put(x1+1,y,5 if p(4) else 4)
            for j in range(p(3,9)):
                x=p(-12,12); y=end*p(10,25)
                for i in range(p(2,6)):
                    put(x+i,y,3);put(x+i,y+1,5 if p(4) else 6)
        for j in range(12):
            x=p(-12,12); y=p(-24,25)
            if abs(x)<8 and abs(y)<14:continue
            for i in range(p(3,9)):
                put(x+i//2,y+i,3);put(x+i//2-1,y+i,p(4,7))
            if not p(3):put(x-1,y,7)
    return a

def sod(out):
    sketch=np.vstack([np.hstack([lift(3*j+i) for i in range(3)]) for j in range(2)])
    mass=palette('c5b595 191e19')[(sketch>0).astype(int)]
    keep=np.hstack([lift(i) for i in (1,3,5)])
    value=palette('242323 584a3a b69468')[np.take([1,1,0,0,1,2,2,2],keep)]
    forms=np.vstack([mass,value,clay[keep]])
    proof(out/'Lift-1x.png',forms)
    proof(out/'Lift.png',forms,4)
    tray=timber()
    proof(out/'Slide.png',clay[tray[:72,0:384][::-1]],3)
    plate=np.vstack([field(4502+i,i<8) for i in range(12)]+[tray])
    proof(out/'Soil.png',clay[plate[0:96,30:550]],3)
    return plate

if __name__=='__main__':
    import sys
    sod(Path(sys.argv[1]))
