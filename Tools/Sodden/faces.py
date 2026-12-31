"""Plan the raised peat work at native size. The 22 px section includes
the 18 px rise and turf. The drying mat occupies two 16x24 rows of five.
The C# painters sample their final material inside the actual footprint."""
from ink import np, proof, palette, Path
from math import sin, cos

def line(a,x,y,u,v,pen):
    span=max(1,abs(x-u),abs(y-v))
    for i in range(span+1):
        q=y+round((v-y)*i/span)
        p=x+round((u-x)*i/span)
        if 0<=q<len(a) and 0<=p<a.shape[1]:a[q,p]=pen

def lip(kind):
    a=np.zeros((48,112),int)
    for u in range(4,108):
        cap=23
        row=3+int(3*cos(.09*u)+2*sin(.19*u))
        if kind==0:row=3
        if kind==1:row=4+max(0,int(7*sin(.105*u)))
        if kind==2:row=2+(u//19%3)*3
        if kind==3:row=2+max(0,7-abs(u-62)//3)
        if kind==4:row=1+(u//11%3)
        if kind==5:row=3+int(1.5*cos(.18*u)+sin(.41*u))
        start=cap-7
        if kind==1:start-=int(3*max(0,sin(.105*u)))
        if kind==2:start+=int((u-4)//21%3)*3
        if kind==3:start+=3 if 48<u<76 else 0
        if kind==4:start-=int(2*cos(.3*u))
        if kind==5:start-=(u%7==0 or u%11==1)
        a[start:cap+row,u]=4
        a[cap-1:cap+2,u]=5
        a[cap+row:cap+22,u]=1
        seam=11+int(sin(u*.15)+cos(u*.068)*2)
        band=slice(cap+seam,cap+seam+5)
        a[band,u]=2
        if u%51<37:a[cap+seam+1,u]=3
        if row>4:a[cap+row+1,u]=6
    if kind in (1,3,4,5):
        points={1:[28,82],3:[12,27,30,39,83,89,96],4:[19,28,36,60,68],5:[23,28,31,35,42,65,86]}[kind]
        for u in points:
            h=(u*7)%11+4
            x=u-1-h//3
            line(a,u,19,x,19-h,1);line(a,u+1,19,x+1,19-h,4)
            line(a,u+1,18,u+4,19-h//2,5)
            if kind==4 or u%3:a[17-h:20-h,x-1:x+2]=7
    if kind in (0,2,3,5):
        for u in ([42,46,55,61,90] if kind==5 else [10,55,80]):
            k=u%15+5
            line(a,u,25,u+1,28,2)
            line(a,u+1,28,u-4,25+k,3)
            if u%2:line(a,u-1,30,u+5,28+k//2,2)
    return a

def pad(n):
    a=np.zeros((48,80),int)
    for y in range(4,41):
        for x in range(4,76):
            u=x-40
            v=y-22
            r,s=abs(u),abs(v)
            if n==0: inside=r<29 and s<14
            if n==1: inside=(r<29 and s<14) or (27<=r<31 and s<17) or (r<23 and -18<=v<-13)
            if n==2: inside=3<r<31 and s<16-(u>0)*5
            if n==3: inside=(r<28 and abs(v-u//6)<11) or (u<-19 and r<31 and -17<v<9)
            if n==4: inside=r<30 and 2<s<16
            if n==5: inside=(r<30 and s<15+(u>11)*(x%3)) or (r<32 and s<16 and abs(v)>11) or (r<30 and s<18 and x%13<=1)
            if not inside:continue
            c=5
            if s%4==1:c=2
            if n!=0:
                t=(x+y//3%2)%4
                c=4 if t in (0,1) else 5 if t==2 else 3
                if x%11<2:c=6 if x%11 else 2
                if 9<u<25 and -11<v<1:c=7 if (u+v//2)%4 else 3
            if r>26:c=3
            if x in (10,68) or v in (-12,12):c=1
            if x in (11,69) and n in (1,5):c=7
            a[y,x]=c
    return a

def review(form,keep,pens,out,name):
    all_shapes=[form(i) for i in range(6)]
    ink=np.vstack([np.hstack([np.pad(a,2) for a in all_shapes[j:j+3]]) for j in (0,3)])
    take=np.hstack([np.pad(all_shapes[k],2) for k in keep])
    mass=palette('c5b99e 1a1d19')[(ink>0).astype(int)]
    tone=palette('9e9e98 222426 63635d e7e3d1')[np.take([0,1,1,2,2,3,2,3],take)]
    art=np.vstack([mass,tone,palette(pens)[take]])
    proof(out/(name+'-1x.png'),art)
    proof(out/(name+'.png'),art,3)

if __name__=='__main__':
    import sys
    out=Path(sys.argv[1]);out.mkdir(exist_ok=True)
    review(lip,(1,3,5),'22342c 1a181b 5e2b1a b26832 667431 a2a242 432b2c e7d79e',out,'Crest')
    review(pad,(1,3,5),'475333 271d1b 603421 84512b ba803f d8a657 80502b e7bd72',out,'Drying')
