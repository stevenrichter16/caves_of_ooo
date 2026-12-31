"""Paint the inverted sky and the island turf. Four independent point-sampled channels.
Run python3 -B Tools/Sodden/weather.py PROOFS [--write] with numpy installed.
Coordinates rise from the bottom left, as in the map mesh. No artist image inputs.
"""
import argparse
from sward import sward
from night import stars
from ink import ART, Path, np, proof, png, color, palette

W,H=1536,768
SUNSET=palette('0b1a21 192532 363342 674551 b56758 e99770 ffc786 ffe2ae')
NOON=palette('0a221f 123336 1c4646 366568 547b7c 709595 aac1b3 e5e6bf')
MOSS=palette('191d25 262426 382f29 41402b 465136 636531 79833e b7ad58')

# Six separate arrangements of the light under a traveler's feet, in silhouette.
def sketches(folder):
    y,x=np.indices((68,132))
    sky=np.full((2,3,68,132),.11)
    a=np.zeros((6,68,132),bool)
    a[0]=abs(y-32-5*np.sin(.05*x))<np.maximum(0,10-np.abs(x-48)*.13)
    a[1]=((x-60)**2+(y-37)**2<26**2) & (y%11!=4)
    a[2]=y-18-.06*x<10*np.sin(x*.05)+6*np.sin(.17*x+.8)+2*np.sin(.39*x)
    for u,v,r,h in ((18,26,14,9),(56,36,33,14),(73,21,22,8),(105,35,15,7)):
        a[3]|=((x-u)/r)**2+((y-v)/h)**2<1
    a[4]=np.abs((y+.29*x)%25-10)<np.where(x>72,3,5)
    for u,v,r,h in ((-8,20,37,18),(30,19,36,21),(57,29,30,23),(85,37,21,9),(115,27,31,12),(133,20,23,18)):
        a[5]|=((x-u)/r)**2+((y-v)/h)**2<1
    v=np.zeros((2,3,72,136),np.uint8)
    v[:,:,2:-2,2:-2]=a.reshape(sky.shape)
    proof(folder/'Sky-shapes.png',palette('121d22 eed8b5')[v.transpose(0,2,1,3).reshape(144,408)],3)
    p=[]
    for j in (1,3,5):
        k=a[j]
        line=k & ~np.roll(k,-4,axis=0)
        view=np.where(k,.6,.13)
        view[line]=.97
        if j==1:
            view+=(y>48)*.55*np.maximum(0,1-np.abs(x-62)/25)*(y%4==0)
        if j==3:view[k & (x<60)]-=.2
        if j==5:view[k & (y<19)]-=.22
        p.append(np.vstack([palette('1b272f 86524c fbd4a0')[(k.astype(int)+line.astype(int))],color(view,SUNSET)]))
    proof(folder/'Sky-values.png',np.hstack(p),3)

class Weather:
    def __init__(self):
        self.rng=np.random.default_rng(4073)
        self.x=np.arange(W,dtype=np.float32)[None,:]
        self.y=np.arange(H,dtype=np.float32)[:,None]
        self.arm=np.zeros((H,W),np.float32)
    def noise(self,dx,dy):
        # Cyclic interpolation. x and y periods divide the plate, not the cells.
        nx,ny=round(W/dx),round(H/dy)
        a=self.rng.uniform(-1,1,(ny,nx)).astype(np.float32)
        x,y=self.x*(nx/W),self.y*(ny/H)
        i,j=x.astype(int),y.astype(int)
        u,v=x-i,y-j
        u=(u*u*(3-2*u)).astype(np.float32)
        v=(v*v*(3-2*v)).astype(np.float32)
        def row(s):
            return a[s%ny,i]*(1-u)+a[s%ny,(i+1)%nx]*u
        return row(j)*(1-v)+row(j+1)*v
    def mass(self,plates):
        d=np.full((H,W),-200,dtype=np.float32)
        for cx,cy,rx,ry in plates:
            # Slight tilt towards the approaching front. The reflected
            # cumulus grows *down* towards the near side of a pool.
            x=((self.x-cx+W/2)%W-W/2)/rx
            y=((self.y-cy+H/2)%H-H/2)/ry
            field=(1-np.sqrt(x*x+(y+x*.16)**2))*ry
            np.maximum(d,field,out=d)
        return d
    def paint(self):
        # The biggest clear windows lie BETWEEN two irregular ranks.
        big=self.noise(92,55); medium=self.noise(24,14)
        gran=self.noise(4,2); dots=self.noise(2,1); wind=self.noise(18,2.4)
        edge=big*7+medium*5+self.noise(9,5)*2.9+gran*1.4+wind*1.45+dots*.68
        fog=self.noise(168,58)*.8+self.noise(100,22)*.56+medium*.45+wind*.25+gran*.18
        sheet=.092+.046*big+.084*fog+.018*wind
        # Background strata pass behind taller, dark-headed billows.
        sheet+=np.clip((fog-.16)*.26,0,.19)
        sheet+=np.clip((self.noise(91,7)+self.noise(44,4)*.7+.43*wind-.84)*.13,0,.104)
        self.arm=sheet
        def bank(plates,power):
            signed=self.mass(plates)+edge
            recess=self.noise(108,30)*.72+big*.3+medium*.22
            # One sunlit rim on the downward lobes; near the top it is in shade.
            lower=np.roll(signed,-13,axis=0)-signed
            light=np.clip(.44+.062*lower,0,1)
            depth=np.clip(signed,0,72)
            underside=(.19+.12*recess+.13*light+
                       .28*light*np.clip(1-depth/67,0,1)+
                       .22*np.clip(1-depth/19,0,1)*light)
            reflected=power*(underside+light*.12*(depth<3.2+1.1*wind)+.044*wind+.013*dots)
            self.arm=np.where(signed>=0,np.maximum(self.arm*.65,reflected),self.arm)
            self.arm+=np.where((signed<0)&(signed>-27),.14*np.clip(1+signed/27,0,1)*light*power,0)
        bank([(68,472,100,39),(115,476,144,70),(204,450,55,33),(236,415,40,21),
              (291,435,50,22),(385,454,36,13),(450,440,90,26)],.61)
        bank([(304,496,122,29),(458,502,123,54),(541,478,79,59),(617,452,69,56),
              (633,408,46,39),(685,393,56,49),(751,399,38,22),(802,418,51,36),
              (870,440,112,32),(1007,453,72,16),(1099,437,58,18),(1183,407,62,29),
              (1272,394,79,51),(1350,375,49,33),(1415,405,80,31),(1529,428,76,22)],1.1)
        bank([(72,138,104,61),(131,121,72,61),(205,170,88,54),(294,207,100,34),
              (392,186,39,19),(473,177,71,23),(518,192,109,18),(628,203,77,21)],.91)
        bank([(732,240,65,13),(816,242,103,30),(900,212,81,55),(942,186,60,53),
              (971,166,39,48),(1022,142,59,39),(1099,182,91,41),(1170,201,66,26),
              (1292,167,94,37),(1385,119,105,48),(1453,140,57,31),(1513,163,110,31)],1.02)
        bank([(1301,685,146,60),(1371,668,91,68),(1406,616,66,34),(1501,591,53,28),
              (65,632,161,53),(246,661,76,22),(410,698,213,49),(586,688,74,41),(680,698,106,51),
              (808,689,141,49),(933,647,65,49),(999,646,32,36),(1090,650,154,25)],.75)
        # The finest visible mark is horizontal, not a cloud of single-pixel sparkle.
        foam=self.noise(44,1.5)+wind*.45+gran*.3
        streak=np.maximum(0,foam-.95)
        self.arm+=np.clip(streak*.34,0,.2)
        self.arm+=np.clip(foam*.022,-.058,.058)
        # Irregular swards with wide open naps and short clumps at their limits.
        peat=.8*self.noise(185,138)+.64*self.noise(80,42)+.4*self.noise(38,15)+.27*self.noise(12,6)
        loam=peat+.27*gran+.09*wind+.115*dots
        root=self.noise(57,51)*.49+.44*self.noise(13,8)+.64*gran+.30*dots
        encoded=np.stack([np.floor(self.arm*13+.5)/13,.5+.23*foam,.5+.29*loam,.5+.33*root],axis=2)
        return np.rint(np.clip(encoded,0,1)*[40,31,32,31])*([255/40,255/31,255/32,255/31])

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('output',type=Path);p.add_argument('--write',action='store_true')
    a=p.parse_args();a.output.mkdir(exist_ok=True)
    sketches(a.output)
    sky=Weather()
    atlas=np.rint(sky.paint()).astype(np.uint8)[::-1]
    # Fourteen distinct cloud values occupy the high nibble. Preserve
    # their original display bytes exactly, even the half-way cases.
    clouds=atlas[:,:,0].copy()
    rank=np.rint(clouds*(13./255.)).astype(np.uint8)
    assert np.array_equal(clouds,np.rint((3*rank+(rank>6))*(255./40.)).astype(np.uint8))
    atlas[:,:,0]=16*rank+stars(sky,a.output)[::-1]
    roots=np.rint(atlas[:,:,3]* (31./255.)).astype(np.uint8)
    atlas[:,:,3]=roots*8+sward(W,H,a.output)[::-1]
    if a.write:png(ART/'SoddenWeather.png',atlas)
    png(a.output/'Sky.png',color(clouds/255.,SUNSET))
    png(a.output/'Field.png',color(atlas[200:670,400:1190,2]/255.,MOSS))
