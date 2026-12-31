"""Carve one continuous strip along each disclosed bank. Each section is
sixteen pixels deep, eight on either side of the contact. Tangential pixels
run west to east or south to north. The four aspects have six long variations.
The flight atlas has room for these indices without another material or page.
"""
from random import Random
from math import floor
from ink import np, palette, proof

colors=palette('324941 0c1919 141d1e 211b1a 3b2920 603923 92592f 442e1c '
               '22291a 354321 59632d 82903b 2b411e 727f2e 9e9141 708072 '
               '417277 495025 28312b')
W=1152

def ink(direction,row):
    # Increasing depth goes into the water. On the far bank the roots
    # hang into the moving liquid. On the near bank bent stems reach up.
    r=Random(165+direction*10879+row*710093)
    pick=r.randrange
    a=np.zeros((16,W),np.uint8)
    def put(x,depth,color):
        if -8<=depth<8:a[depth+8,x%W]=color
    def drift(step):
        n=round(W/step)
        p=[r.uniform(-1,1) for k in range(n)]
        def wave(x):
            z=(x%W)*n/W
            u=z-floor(z)
            return p[floor(z)]+(p[(floor(z)+1)%n]-p[floor(z)])*u
        return wave
    broad=drift(27)
    snag=drift(6)
    root=drift(2)
    sunny=drift(15)
    chop=drift(3)
    # Only the compressed outer edge. Never run under the middle of a boot.
    def lip(x):
        return round(2*broad(x)+1.49*snag(x)+.59*root(x))
    far=direction==0
    near=direction==1
    for x in range(W):
        start=lip(x)
        warmth=sunny(x)+.40*root(x)
        wear=chop(x)
        face=max(1,round((3.8 if far else 1.38 if near else 2.2)+1.18*warmth+.76*wear))
        # Two tones of root mat. Keep the gaps as important as the lit rim.
        for y in range(start-3,min(8,start+face+2)):
            offset=y-start
            if offset<-2 and wear<.49:continue
            if offset<0:
                if offset==-1 and warmth>.49 and wear>-.2:k=11
                elif wear>.12:k=10
                elif offset==-2:k=9
                else:k=8
            elif offset==0:k=7 if far and warmth>-.41 else 8
            elif offset<face:
                k=4+int(warmth>.04 and offset<3)+int(warmth>.67 and wear>-.28 and offset==1)
                if offset+1>=face and wear<0:k=3
            elif offset==face:k=1
            else:k=2 if wear>.06 else 0
            put(x,y,k)
    # Small laps cross exposed soil, never ten identical highlight dashes.
    for j in range(51):
        x=pick(W)
        y=lip(x)+pick(3 if not far else 5,8)
        n=pick(2,8)
        for i in range(n):
            if y>6 or a[y+8,(x+i)%W]>=3:continue
            put(x+i,y,15 if i+2<n and pick(5)==1 else 16)
        if pick(3)==0:put(x-1,y+2,16)
    def fibre(x,offset,run,rise,body,tip):
        length=max(abs(run),abs(rise))
        for i in range(length+1):
            t=i/length
            u=x+round(run*t)
            y=offset+round(rise*t+min(1,abs(run)*.19)*t*(1-t)*2)
            if i<length*.75:put(u,y+1,1 if y>=0 else 8)
            put(u,y,tip if i==length else body)
    # Large gaps between patches, then groups of clumps with common lean.
    for j in range(14):
        origin=pick(W)
        for k in range(pick(1,5)):
            x=origin+pick(-16,17)
            lean=pick(-2,3)
            if far:
                for _ in range(pick(1,5)):
                    u=x+pick(-2,3)
                    fibre(u,lip(u),pick(-1,2),pick(3,8),3 if pick(4) else 5,1)
            else:
                for _ in range(pick(3,8)):
                    u=x+pick(-4,5)
                    run=lean+pick(-3,4) if near else pick(-6,6)
                    rise=pick(2,8) if near else pick(1,5)
                    if run==0 and rise>5:run=-1
                    fibre(u,lip(u)-1,run,rise,pick(9,11),11 if pick(3) else 14)
    # Separated flecks in the still pockets. Preserve dark open lengths.
    for j in range(9):
        p=pick(W)
        for i in range(pick(2,9)):
            x=p+pick(-14,14)
            y=pick(3,8)
            if a[y+8,x%W] and a[y+8,x%W]!=2:continue
            put(x,y,17)
            if pick(3):
                put(x+1,y,13)
                put(x+2,y,12)
            if pick(4)==0:put(x-1,y-1,18)
    return a

def strand(output):
    all_edges=np.vstack([ink(d,k) for d in range(4) for k in range(6)])
    assert all_edges.shape==(384,1152)
    plate=all_edges.reshape(4,96,W)[:,:,300:590]
    plate=np.vstack([p if i==0 else p[::-1] for i,p in enumerate(plate)])
    tone=np.take([1,0,0,0,0,1,2,1,0,1,1,2,1,2,2,2,1,1,0],plate)
    proof(output/'Shore-1x.png',np.hstack([palette('121d21 515831 a7a65c')[tone],colors[plate]]))
    proof(output/'Shore.png',colors[plate],3)
    return all_edges
