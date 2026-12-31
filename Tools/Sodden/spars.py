"""Native snags. Each control knot gives x, y and width in square pixels.
The solid foot and the trunk in the lower row fit the middle 16 px exactly.
"""
import argparse
from ink import ART, Path, np, proof, png, color, palette
from random import Random

# Root paths run towards the tips. Both short stumps stay below row one.
TREES=[
    # Saw cut with a single split, hollow inside.
    ([(24,41,9),(23,36,9),(25,29,8)],[(22,38,4),(20,34,2),(19,31,1)]),
    # Splayed fork with a swept left crotch.
    ([(24,42,10),(22,36,7),(22,30,7),(24,23,6),(21,17,5),(15,13,4),(11,8,2),(10,4,1)],
     [(23,24,5),(29,19,4),(34,11,3),(34,6,2),(36,3,1)],
     [(32,14,2),(39,11,1),(42,7,1)],[(15,13,2),(10,13,2),(6,10,1)]),
    # An upright cleft. The broken shard stands apart from the mast.
    ([(23,42,10),(26,36,8),(23,30,7),(23,20,8),(21,17,6),(21,7,6),(18,4,4)],
     [(26,33,4),(27,25,3),(26,17,3),(27,10,1)],
     [(20,19,3),(15,13,3),(14,7,1)],
     [(15,13,2),(11,11,1)],
     [(24,26,4),(29,23,3),(34,18,1)]),
    # Wind-thrown head with a long fringe.
    ([(24,41,10),(22,32,8),(24,28,6),(21,23,6),(15,17,6),(7,16,4),(3,12,2)],
     [(22,26,5),(26,22,4),(26,17,3),(24,13,2),(25,10,1)],
     [(16,18,4),(15,14,3),(17,8,2),(16,4,1)],
     [(15,14,2),(9,10,1)],
     [(9,16,2),(4,19,1)]),
    # Flood-split lightning blade, little left of the crown.
    ([(23,41,9),(24,35,7),(23,29,5),(22,26,6),(24,20,5),(23,15,4),(26,9,4),(25,2,1)],
     [(24,20,3),(18,18,3),(14,14,1)],[(23,29,3),(27,26,2),(28,23,1)]),
    # A low cove, a broken paddle and a dropped elbow.
    ([(24,41,10),(25,36,7),(23,29,6),(25,22,6),(20,17,5),(18,12,4)],
     [(24,24,5),(32,20,4),(38,20,3),(41,16,2)],
     [(21,18,3),(14,19,2),(9,16,1)]),
    # High bent hip, light along the underside of the turn.
    ([(24,41,10),(27,33,6),(26,27,7),(27,21,5),(34,18,5),(41,12,4),(40,6,2),(37,5,1)],
     [(27,24,3),(25,17,3),(26,10,2),(24,8,1)],
     [(37,16,3),(39,19,2),(43,21,1)],
     [(38,15,3),(34,14,2),(31,10,1)]),
    # Uprooted half shell.
    ([(23,41,10),(22,36,9),(21,31,6),(23,26,4)],
     [(24,38,5),(28,32,4),(28,28,2)]),
    # Bowed to the left, broken off just above the old fork.
    ([(24,41,9),(23,35,7),(20,29,5),(21,24,6),(15,17,4),(9,15,3),(4,9,2),(4,5,1)],
     [(12,16,4),(13,12,2),(19,11,2),(22,6,2),(24,5,1)],
     [(7,12,2),(9,6,1)],
     [(21,27,4),(24,20,3),(24,17,1)]),
    # Severed core with a second crooked sapling.
    ([(24,41,11),(22,34,8),(24,29,7),(23,22,7),(19,14,5),(19,10,4)],
     [(23,30,4),(27,26,3),(30,17,3),(34,14,2),(34,9,1)],
     [(20,17,3),(14,15,2),(10,10,2),(9,7,1)],[(31,16,2),(39,17,1)]),
    # One peeled, broken antler. A dark, deep crook beneath it.
    ([(24,41,9),(24,34,8),(22,29,6),(23,23,5),(27,19,4),(35,15,4),(38,11,2),(43,9,1)],
     [(23,25,4),(20,19,4),(20,15,3)],[(35,15,3),(34,9,2),(36,4,1)]),
    # Wide dead crown in three directions.
    ([(24,41,9),(25,36,8),(22,28,6),(22,21,6),(23,15,5),(20,9,3),(21,3,2)],
     [(22,22,6),(31,16,4),(37,15,3),(40,10,2),(39,7,1)],
     [(22,24,4),(16,17,4),(11,13,3),(9,8,2)],[(11,13,2),(6,12,1),(4,10,1)],
     [(31,16,3),(30,11,2),(33,7,1)],[(21,12,2),(26,8,1)]),
]
WARM='0c111c 271d29 462d2c 694135 93593d b77b4c d9a66b f2ca86 ffe3ae'
PALE='0e1421 29232b 42363a 655149 877562 ab997a d2bf90 f2dcac ffeec3'
GREY='0c1520 25212b 3b3235 5f4f49 706454 968268 b4a37c d2c79c fae4aa'
MOSS='1a2524 364331 53613a 788347 a9a950'
GROUPS=(WARM,PALE,GREY,WARM,PALE,WARM,PALE,GREY,GREY,PALE,WARM,PALE)
def paint(v):
    rng=Random(110+v)
    bits=np.zeros((48,48),np.uint8)
    Y,X=np.indices(bits.shape)
    def dab(x,y,k):
        if 0<=x<48 and 0<=y<48:bits[y,x]=k
    def line(knots,shade=0):
        for (x,y,w),(a,b,l) in zip(knots,knots[1:]):
            length=(a-x)**2+(b-y)**2
            t=np.clip(((X-x)*(a-x)+(Y-y)*(b-y))/length,0,1)
            h,k=X-x-t*(a-x),Y-y-t*(b-y)
            r=(w+t*(l-w))*.5
            mask=h*h+k*k<=(r+.2)**2
            # A splinter of the high left edge, strips of torn pale wood.
            normal=(-(b-y)*h+(a-x)*k)/length**.5/(r+.06)
            if b>y:normal=-normal
            values=5.25-3.1*normal+shade-(Y>31)-(Y>37)
            values+=np.where(((X+Y//7+v)%4==2)&(r>2),-1.4,0)
            values+=np.where((normal<-.3)&(Y<20),.95,0)
            bits[mask]=np.clip(np.rint(values[mask]),2,9)
    for branch in TREES[v][1:]:
        line(branch,-.5)
    line(TREES[v][0])
    # Hand-cut scars. Open cores are black, the split catches the light.
    def cut(x,y,w):
        for j in range(w):
            h=y+(j==0 or j==w-1)-(j%4==0)
            for i in range(-3,3):dab(x+j,h+i,0 if i<0 else 9 if i==0 else 7 if i==1 else 4)
        if w>=5:
            for j in range(1,w-1):dab(x+j,y,2 if j>1 else 4)
            dab(x+w-1,y-2,7)
            dab(x+w-1,y-1,8)
    if v in (0,5,7,9,2):
        upper=TREES[v][0][-1]
        cut(upper[0]-upper[2]//2,upper[1]-1,upper[2]+1)
    if v in (2,4,9):
        for j in range(6):dab(23+(j>3),26+j,1);dab(24+(j>3),25+j,2)
        dab(22,26,8);dab(24,32,6)
    # Buttress flares. Keep their inside gaps out of the lower outline.
    for branch in (
        [(24,31+v%4,5),(21,38,4),(18,42,2)],
        [(25,34,4),(27,40-v%3,4),(30,42,1)],
        [(23,35,3),(22,41,2),(21,43,1)]):
        line(branch,-.55)
    for i in range(3,22):
        x,y=rng.randrange(16,32),rng.randrange(16,41)
        if 3<=bits[y,x]<=8:
            dab(x,y,int(bits[y,x])-1)
            if bits[y+1,x]>1:dab(x,y+1,int(bits[y+1,x])-1)
    # Moss catches where an elbow pools water. Irregular, never a canopy.
    seats={0:(20,30,6),1:(10,13,5),2:(16,15,3),3:(6,16,9),5:(30,20,8),6:(28,18,7),
           7:(19,31,6),8:(11,15,6),10:(30,17,6),11:(11,14,4)}
    if v in seats:
        x,y,w=seats[v]
        for j in range(w):
            top=y+rng.randrange(-1,2)-(j//3 if v in (10,3) else 0)
            a=np.nonzero(bits[max(top-3,0):top+4,x+j])[0]
            if a.size:top=top-3+a[0]+1
            length=rng.choice([2,2,3,4,5,7])+(4 if j==1 and v in (3,8) else 0)
            for i in range(length):
                dab(x+j,top+i,max(10,13-int(i*.78)+rng.choice([-1,0,0,1])))
    bits[24:,:17]=0;bits[24:,31:]=0
    # Two torn-off roots. Keep the low silhouettes off-center.
    if v in (0,4,6,10):
        bits[38:44,29:]=0;bits[41:44,26:]=0
    if v in (1,3,5,7):
        bits[37:40,:20]=0;bits[40:44,:19]=0
    bits[:2]=0
    if v in (0,7):bits[:25]=0
    body=bits>0
    # A few of the deep roots touch row 47. Pad rather than wrap, or
    # their dark outline floats above the crown on the other side.
    p=np.pad(body,1)
    outline=p[2:,1:-1]|p[:-2,1:-1]|p[1:-1,2:]|p[1:-1,:-2]
    bits[outline & ~body]=1
    for x in range(17,31):
        if x%5==v%5: dab(x,44,0)
        elif bits[43,x]: dab(x,44,1)
    # Water pooled just above the exposed root.
    for x in (18,19,20,26,27,28,29):dab(x,44 if x<22 else 45,15)
    rgb=palette('000000 '+GROUPS[v]+' '+MOSS+' 568387')[bits]
    return np.dstack((rgb,(bits>0)*255)).astype(np.uint8)

def previews(output):
    trees=[paint(v) for v in range(len(TREES))]
    for i,t in enumerate(trees):
        assert not t[0,:,3].any()
        assert not t[24:,:16,3].any() and not t[24:,32:,3].any()
        assert (i in (0,7))== (not t[:24,:,3].any())
    a=np.hstack([trees[v] for v in (7,1,2,3,4,8)])
    strength=np.clip(a[:,:,:3].astype(float)@[.21,.72,.07],0,255)
    k=palette('1c1623 845542 ecd5a0')[np.digitize(strength,[65,148])]
    studies=np.vstack([np.where(a[:,:,3,None]>0,ink,[158,169,164]) for ink in (0,k,a[:,:,:3])])
    proof(output/'Trunk-studies.png',studies,4)
    sheet=np.hstack(trees)
    original=np.where(sheet[:,:,3,None],sheet[:,:,:3],[38,50,57])
    grey=np.mean(original,axis=2).astype(np.uint8)
    proof(output/'Snags-1x.png',np.vstack([original,np.dstack((grey,grey,grey))]))
    return sheet

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('output',type=Path);p.add_argument('--write',action='store_true')
    args=p.parse_args()
    sheet=previews(args.output)
    if args.write:png(ART/'SoddenSnags.png',sheet)
