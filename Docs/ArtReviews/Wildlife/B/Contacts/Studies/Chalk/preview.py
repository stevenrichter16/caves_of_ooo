"""Forecast the common moth on the three matched native BR9 captures."""
from PIL import Image
from pathlib import Path
from statistics import median
HERE=Path(__file__).resolve().parent

def forecast():
    board=Image.open(HERE/'Native.png')
    baseline=Image.open(HERE/'Original.png')
    small=Image.new("RGB",(560,408),(26,24,26))
    focus=Image.new('RGB',(268,100),(26,24,26))
    for row in range(3):
        ref=baseline.crop((0,row*66,560,row*66+66))
        for version in (0,1):
            projected=ref.copy()
            for col,pose in enumerate(([0,1,2,3] if row<2 else [5,6,2,3]),1):
                def screen(x,y):
                    return (80*col+24+(31-x if row==1 else x)+int(row==2 and col<=3),17+y)
                def src(x,y,v=0):
                    return board.getpixel((32*(pose+1)+x,32*v+y))
                def pix(x,y):
                    return ref.getpixel(screen(x,y))
                # Sample neighboring ink in the same recorded pose. Occluded
                # forefeet disappear behind the pack and stay covered here.
                shadows=[(x,y) for x in range(32) for y in range(32)
                         if src(x,y)[0]==22 and pix(x,y)[1]>=63]
                highlights=[(x,y) for x in range(32) for y in range(32)
                            if src(x,y)[0]==239 and pix(x,y)[1]>=160]
                def local(x,y,points):
                    near=sorted(points,key=lambda p:(p[0]-x)**2+(p[1]-y)**2)[:3]
                    return tuple(median(c) for c in zip(*(pix(*p) for p in near)))
                if version:
                    for x in range(32):
                        for y in range(32):
                            before,after=src(x,y),src(x,y,1)
                            if before==after:continue
                            actual=pix(x,y)
                            if row==1 and col<3 and x<=6:continue
                            dark,light=local(x,y,shadows),local(x,y,highlights)
                            blend=[(l-d)/s for l,d,s in zip(light,dark,(217,208,169))]
                            anchor,original=(dark,(22,27,24)) if after[0]<120 else (light,(239,235,193))
                            rgb=tuple(round(v+q*(a-o)) for v,q,a,o in zip(anchor,blend,after,original))
                            projected.putpixel(screen(x,y),rgb)
                if col==4:continue
                left=26 if row==1 else 10
                cut=projected.crop((80*col+left,17,80*col+left+44,49))
                focus.paste(cut,((col-1)*90+44*version,row*34))
            small.paste(projected,(0,row*138+66*version))
    small.save(HERE/'Projection.png')
    focus.resize((1072,400),Image.Resampling.NEAREST).save(HERE/'ProjectionDetail.png')

if __name__=='__main__': forecast()
