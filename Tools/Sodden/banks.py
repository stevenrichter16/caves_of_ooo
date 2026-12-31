"""Construction studies in game pixels, prior to the C# atlas painters."""
import sys
from ink import *

def stroke(a,x,y,u,v,c,w=1):
    n=max(1,abs(u-x),abs(v-y))
    for i in range(n+1):
        l=x+(u-x)*i//n
        r=y+(v-y)*i//n
        if 0<=r<len(a):a[r,max(0,l):min(l+w,a.shape[1])]=c

def reed(n):
    a=np.zeros((24,16),int)
    knob=8
    if n==0: ends=[(3,1),(7,9),(12,3)]
    elif n==1: ends=[(2,11),(14,5),(15,11)]
    elif n==2: ends=[(1,4),(7,3),(11,1)]
    elif n==3: ends=[(0,15),(6,6),(12,10),(14,8)]
    elif n==4: ends=[(2,11),(5,3),(12,7),(15,16)]
    else: ends=[(0,13),(12,3)]
    if n in (1,4,5):knob=6
    for i,(x,y) in enumerate(ends):
        k=knob+(i-1)*2
        mid=k+(x-k)//4
        stroke(a,k,21,mid,11,1,2)
        stroke(a,mid,11,x,y+1,1,2)
        stroke(a,k,19,mid,12,2)
        if n==2 and i!=0 or n==4 and i==1 or n==5 and i==1 or n==0:
            stroke(a,x-1,y+2,x,y+6,1,4)
            stroke(a,x,y,x,y+5,3,2)
        else:
            stroke(a,mid,11,x,y,3)
    if n in (1,3,4,5):
        for far,lo in [(1,9),(10,14),(6,17),(13,11)]:
            stroke(a,knob,21,far,lo,1,3)
            stroke(a,knob,20,far,lo,2)
            stroke(a,(far+knob)//2,(21+lo)//2,far,lo,3)
    a[21,3:13]=1
    return a

def cut(n,rim):
    h=48 if rim else 24
    a=np.zeros((h,96),int)
    for x in range(96):
        f=x%32
        lip=h-18
        d=min(x,95-x)
        if n==0: lip+=int(4*np.sin(x/11))
        if n==1: lip-=min(d,7)//3
        if n==2: lip+=2*(x//24%2)-1
        if n==3: lip+=(x%39<7)*3
        if n==4: lip+=int(2*np.sin(x/6))
        if n==5: lip+=1 if 2<f<7 else 0
        k=0 if not rim else (6 if d>2 else 9)
        a[k:lip,x]=2
        a[lip:lip+3,x]=1
        a[lip-2:lip,x]=3
        depth=[11,17,15,13,13,15][n]
        a[lip+2:lip+depth,x]=1
        if n in (1,3,5):a[lip+6:lip+10,x]=2
        if n in (0,2,4):a[lip+7:lip+9,x]=2
        if rim and n>0:
            a[k:k+(1 if n==2 else 2),x]=1
            if d<2:a[k:lip,x]=1
    if n in (0,3,5):
        for x in ([14,33,52,69,81] if n==0 else [6,55,62] if n==3 else [17,69]):
            stroke(a,x,h-18,x+1,h-6,1,3)
            stroke(a,x+2,h-16,x+2,h-7,2)
            stroke(a,x+3,h-9,x-5,h-1,1,2)
            stroke(a,x+1,h-8,x-4,h-2,2)
            stroke(a,x+3,h-10,x+10,h-3,1,3)
            stroke(a,x+3,h-10,x+10,h-3,2)
    if n in (2,4,5):
        for x in range(8,96,23):
            a[h-13:h-6,x:x+2]=1
            a[h-13:h-11,x-5:x]=3
    if rim:
        x=[30,49,15,59,12,28][n]
        for i in range(4):
            a[h-7-i*5:h-2-i*5,x:x+16]=1
            a[h-6-i*5:h-4-i*5,x:x+16]=3
        if n in (1,4,5):
            a[h-24:h-2,x-2:x]=1
            a[h-24:h-2,x+16:x+18]=1
    return a

def plate(dest,name,forms,chosen):
    h,w=forms[0].shape
    t=np.zeros(((h+6)*3,(w+8)*3),int)
    def put(i,a):
        y=(h+6)*(i//3)+3
        x=(w+8)*(i%3)+4
        t[y:y+h,x:x+w]=a
    for i,a in enumerate(forms):put(i,np.minimum(a,1))
    for i,n in enumerate(chosen):put(i+6,forms[n])
    colors=palette('78928d 16212a 624435 eac675')
    grey=palette('999999 1e1e1e 585858 bfbfbf')
    proof(dest/(name+'-1x.png'),grey[t])
    proof(dest/(name+'.png'),colors[t],8 if name=='Reed' else 4)

if __name__=='__main__':
    dest=Path(sys.argv[1])
    plate(dest,'Reed',[reed(i) for i in range(6)],(2,3,5))
    plate(dest,'Cuttings',[cut(i,False) for i in range(6)],(1,3,5))
    plate(dest,'Bog',[cut(i,True) for i in range(6)],(1,4,5))
