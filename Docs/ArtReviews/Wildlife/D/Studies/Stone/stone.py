"""Draw only studies here. Run Python -B with Pillow and WILD_SRC at D5 Profiles."""
from pathlib import Path
import os, sys
from PIL import Image, ImageDraw, ImageFont
HERE=Path(__file__).resolve().parent
sys.path.insert(0,os.environ['WILD_SRC'])
import aviary, amphibians, talons, throat
K=aviary.BROCCHINIA_SENTINEL[0]
F=amphibians.BODIES['SummitSinger'][0]

# Top left origin, 16 x 16, support rows 14 and 13.
def drawing(y,rows):
    out=['.'*16]*y
    for r in rows.split():
        assert len(r)<=16,(r,len(r))
        out.append(r.ljust(16,'.'))
    assert len(out)<=16
    return tuple(out+['.'*16]*(16-len(out)))

bodies={
'K0':aviary.BROCCHINIA_SENTINEL[1],
'K1':drawing(5,"""
..........kkkk
.........kmppmk
........kpmkyykk
k....kkkmtmkakmk
kp.kkpmppmmfffmk
.kppmtmtppdkkkk
..kmmmpmmmk
...kpmkkpmk
..kpmk..kpmk
..kmmmk..kmpk
"""),
'K2':drawing(5,"""
..........kkk
........kkppmk
.....kkkmmkyykk
...kkpmtptmkammk
..kppmpmtmdfffmk
.kpmkmmpppmkkkk
kpmk.ktmmkpmk
kmk.kpmkkkdmk
kk.kpmk..kpmk
...kmmk..kmpmk
"""),
'K3':drawing(4,"""
...........kkk
.........kkppmk
........kpmkyykk
.......kmtmkammk
......kptmpffmk
....kkpptmdkkk
..kkpmtmpmmk
kkppmtmmdkpmk
kmmkkpmkk.kmk
kk.kpmk..kpmk
...kmmk..kmpmk
"""),
'F0':amphibians.BODIES['SummitSinger'][1],
'F1':drawing(2,"""
.........kkk
........kfwfk
.....kkklfkkfk
...kklllmlllllk
.kklllllllmkkkkk
klklllllklkfwwfk
klkllkllklkffggk
kllklklklmlkgglk
kllkklkkmmlkllk
.kllmlmlkmlkkk
..klmkk.kmlk
.lflk..klflk
"""),
'F2':drawing(2,"""
......kkk
.....kwffk.kkk
....klfkkllfwfk
..kkllllmllkklk
.klklllklmlllllk
.klklklklkkkkkk
kllklklklkfwwffk
klmlklklmkffgglk
klmllllkskggglk
.kllkkkmlkkllmk
..kmk.kmlk.kmk
.lflk.lflk.kflk
"""),
'F3':drawing(2,"""
......kkk..kk
.....kwffkkfwk
...kkfkklllkflk
..klllllmlmllmlk
.klklllklkkkkkk
.klklklklkfwwfk
klmlklklmkffgglk
klmmlllkmkfggglk
klmkkmkmlkggglk
.kllkmkmlkllkmk
..kmk.kmlkk.kmk
.lflk.lflk.klfk
"""),
}

def paint(rows,ink):
    im=Image.new('RGBA',(16,16))
    assert len(rows)==16 and all(len(r)==16 for r in rows)
    im.putdata([(*bytes.fromhex(ink[s]),255) if s!='.' else (0,)*4 for row in rows for s in row])
    return im
def glyph(n):return paint(bodies[n],K if n[0]=='K' else F)
def norm(im):
    b=Image.new('RGBA',(32,32))
    b.paste(im,(8,8))
    return b
def form(pic,kind):
    frame=Image.new('RGBA',pic.size)
    for y in range(pic.height):
        for x in range(pic.width):
            r,g,b,a=pic.getpixel((x,y))
            if not a:continue
            c=(r,g,b)
            if kind=='mask':c=(0,0,0)
            if kind=='gray':c=(round(.299*r+.587*g+.114*b),)*3
            if kind in ['brick','mist']:
                factor,extra=(.54,0) if kind=='brick' else (.31,86)
                c=tuple(round(u*factor+extra) for u in c)
            frame.putpixel((x,y),(*c,255))
    return frame
def swatch(im,kind,scale):
    bg={'mask':'#efe5cc','gray':'#545759','mist':'#8e7563','brick':'#744e3e'}.get(kind,'#27332f')
    cell=Image.new('RGB',(im.width+8,im.height+6),bg)
    d=ImageDraw.Draw(cell)
    if kind=='brick':
        for x in [0,cell.width-4]:
            d.rectangle((x,0,x+3,15),'#74412e')
            d.rectangle((x,7,x+3,8),'#975944')
            d.rectangle((x,12,x+3,14),'#562d24')
            d.rectangle((x,15,x+3,15),'#3a211e')
    if kind=='mist':
        for y in range(cell.height):
            d.line((0,y,cell.width,y),fill=(135-y//2,109-y//2,89-y//2))
    img=form(im,kind)
    cell.paste(img,(4,3),img)
    return cell.resize((cell.width*scale,cell.height*scale),Image.Resampling.NEAREST)
# Selected profile notes. All coordinates count from zero, top left.
landmarks={
 'K1':dict(eye=(12,7),snout=(15,8),chin=(14,9),jaw_hinge=(10,9),
           shoulder=(9,10),hip=(5,11),tail_root=(4,10),tail_tip=(0,8),
           hind_pad=(4,14),fore_pad=(11,14)),
 'F2':dict(pupil=(12,5),near_pupil=(8,4),snout=(15,6),jaw=(11,7),
           throat=(11,9),shoulder=(8,9),wrist=(7,12),near_web=(7,13),
           hock=(3,12),rear_web=(2,13),far_web=(12,13),fold=(5,7)),
}
singer_samples=dict(k=(16,12),s=(16,18),m=(15,19),l=(12,13),
                    g=(18,18),f=(18,16),w=(14,11))
# Make attack spans from the original authored poses, preserving exact jaw,
# throat reach, planted near heel and original timing. No bitmap edits.
def skink():
    # Legs share the same heel through every cel. The far forefoot folds
    # behind the near. Keep the original high/low jaw openings.
    fore={
      'long':(16,17,'..kkk/.kppmk/kmtdk/kpmk/kpmk/.kmpk'),
      'bent':(16,18,'..kkk/.kpmmk/kpmk/kpmk/.kmpk'),
      'rest':(16,18,'..kkk/kpmmk/kpmk/kpmk/.kmpk'),
      'brace':(16,19,'..kpmk/kpmk/kpmk/.kmpk'),
    }
    jaw={n:d.replace('ya','yy').replace('tmmkkkmmk','tmmkakmmk').replace(
        'tmmkkmmmk','tmmkakmmk').replace('tmmkkmmk','tmmkakmk').replace(
        'tmmkkjo','tmmkajo').replace('tmmkkjff','tmmkajff')
        for n,d in talons.JAW.items()}
    jaw["blink"]=talons.JAW["blink"]
    for i,(tail,back,legs,front,head,hx,hy) in enumerate(talons.LIZARD_POSES[0]):
        p=talons.Cel(talons.MOSS)
        if i==4:
            p.paint(8,8,'/'.join(bodies['K1']))
            p.paint(7,15,'kk/kmk/.kpp')
        else:
            p.paint(*talons.CURL[tail])
            p.paint(*talons.SPINE[back])
            p.paint(*talons.HIND[legs])
            p.paint(10,22,'kmmmk')
            p.paint(*fore.get(front,talons.FRONT[front]))
            p.paint(hx,hy,jaw[head])
        yield p.image

# The Singer turns its brow with the throat, keeping one pupil higher.
# Leave the silhouette and strongest throat highlight at the D5 contact
# points. The folded dorsal W contracts by one row in foreshortened poses.
def singer():
    pal={s:(*bytes.fromhex(c),255) for s,c in F.items()}
    eye={
     0:(11,'17:kkk 16:kwffk.kkk 15:klfkkllfwfk 13:kkkllllllkklk'),
     1:(12,'16:kkk 15:kwffk.kkk 14:klfkkllfwfk 12:kkkllllllkklk'),
     5:(11,'15:kkk 14:kwffkkfk 13:klfkkllfwk 11:kllmllllkllk'),
     6:(12,'14:kkk 13:kwffkkfk 12:klfkkllfwk 10:kllmllllkllk'),
     7:(6, '18:kk....kk 17:kwfk..klmk 16:klfkkllfwfk 15:klmllllkklmk'),
     8:(13,'17:kkk 15:kkwffk.kkk 13:klllfkkllfwfk 11:kkkllllllkkllk'),
     9:(8, '15:kkk 14:kwffk.kkk 13:klfkkllfwfk 12:klmllllkkllmk'),
    }
    # Rim of paler brown isolates the ink from the dark shoulder.
    W={
      0:(12,15),1:(12,16),5:(11,15),6:(11,16),
      7:(12,15),8:(12,16),9:(12,15),
    }
    for i in range(10):
        if i in (2,3,4):
            rows=list(bodies['F2'][2:14])
            if i==2:
                rows[4]='.klklllklmlllk..'
                rows[5]='.klklklklkkkkk..'
                rows[6]='kllklklklkfwwfk.'
                rows[7]='klmlklklmkffggk.'
                rows[8]='klmllllkskgggllk'
            if i==3:
                rows[4]='.klklllklmlllk..'
                rows[6]='kllklklklkfwwfk.'
                rows.insert(10,'..klkkkmlkkllk..')
                rows[7]='klmlklklmkfggglk'
                rows[8]='klmllllkskggglk.'
            if i==4:
                rows[6]='kllklklklkfwwflk'
            yield throat._pose(pal,9 if i==3 else 10,' '.join('8:'+r for r in rows))
            continue
        start,source=throat._SINGER_CHECK[i]
        newstart,face=eye[i]
        assert start==newstart
        lines=face.split()+source.split()[4:]
        x,y=W[i]
        marks=['klllk','klklk','klklk','lklkl']
        if i in [1,6,8,7,9]:marks.pop(2)
        for j,mark in enumerate(marks):
            pos=y-start+j
            u,r=lines[pos].split(':')
            offset=x-int(u)
            assert offset>0 and offset+len(mark)<len(r),(i,j,u,offset,mark,r)
            if offset==1 and i in (0,1,5,6,8):
                r='kl'+r[1:]
                u=str(int(u)-1)
                offset+=1
            lines[pos]=u+':'+r[:offset]+mark+r[offset+len(mark):]
        yield throat._pose(pal,start,' '.join(lines))

def attacks(q):
    return list(skink() if q=='K1' else singer())
def d5(n):
    if n=='K1':return talons.frames('brocchinia_sentinel',norm(glyph('K0')),0)
    return throat.frames('summit_singer',norm(glyph('F0')),0)

def export():
    import json
    pack={}
    for n in ['K1','F2']:
        pal=talons.MOSS if n=='K1' else F
        inv={(*bytes.fromhex(v),255):k for k,v in pal.items()} | {(0,0,0,0):'.'}
        primary=glyph(n)
        assert all(primary.getpixel(p)[3] for p in landmarks[n].values())
        if n=='F2':assert all(bodies[n][y-8][x-8]==c for c,(x,y) in singer_samples.items())
        occ=amphibians.region(primary)
        pack[n]={'rows':bodies[n],'bounds':primary.getbbox(),'landmarks':landmarks[n],
                 'palette':K if n=='K1' else F,'strike_palette':pal,'strikes':[]}
        if n=='F2':pack[n]['samples']=singer_samples
        for i,(a,b) in enumerate(zip(attacks(n),d5(n))):
            pixels=amphibians.region(a)
            assert set(a.getchannel('A').tobytes())=={0,255}
            assert a.getbbox()==b.getbbox() or i==4
            assert ((12,22) if n=='K1' else (10,21)) in pixels
            forward={(x,y) for x,y in pixels if x>=22 and not b.getpixel((x,y))[3]}
            assert not forward or i==4,(n,i,forward)
            if i in (0,1,7,8,9):
                leading=a.getbbox()[2]-1
                assert all(a.getpixel((leading,y))==b.getpixel((leading,y)) for y in range(32))
            if i==4:
                last=norm(primary)
                changed={(x,y) for y in range(32) for x in range(32)
                         if a.getpixel((x,y))!=last.getpixel((x,y))}
                assert len(changed)==(6 if n=='K1' else 1)
            lo=a.getbbox()[1]
            rows=[]
            for y in range(lo,a.getbbox()[3]):
                line=''.join(inv[a.getpixel((x,y))] for x in range(32))
                rows.append(str(len(line)-len(line.lstrip('.')))+':'+line.strip('.'))
            data=' '.join(rows)
            assert throat._pose({s:(*bytes.fromhex(v),255) for s,v in pal.items()},lo,data).tobytes()==a.tobytes()
            pack[n]['strikes'].append((lo,data))
        print(n,primary.getbbox(),len(occ),len(pack[n]['strikes']))
    (HERE/'Selected.json').write_text(json.dumps(pack,indent=2)+'\n')

BASE='#142220'
HONEY='#fbaa49'
CREAM='#faf0d8'
MINT='#98c9ac'
SAGE='#b6c2b9'
RULE='#475750'
def note(im,x,y,msg,size=15,color=SAGE,strong=False,center=False,serif=False):
    face='Georgia' if serif else 'Arial Bold' if strong else 'Arial'
    font=ImageFont.truetype('/System/Library/Fonts/Supplemental/'+face+'.ttf',size)
    ImageDraw.Draw(im).text((x,y),msg,font=font,fill=color,anchor='mm' if center else 'lm')
def banner(im,name,title,sub):
    note(im,32,25,'C A V E S   O F   O O O     /     W I L D L I F E   D',13,HONEY,True)
    note(im,im.width-287,25,name,13,MINT,True)
    note(im,32,65,title,34,CREAM,serif=True)
    note(im,32,106,sub,17)
    ImageDraw.Draw(im).line((32,131,im.width-32,131),fill=RULE)
def lineup():
    names=['F3','K1','F1','K0','F2','K3','F0','K2']
    im=Image.new('RGB',(384,120),BASE)
    for j,kind in enumerate(['paper','brick','mist']):
        for i,n in enumerate(names):
            im.paste(swatch(glyph(n),kind,1),(12+48*i,9+j*40))
    im.save(HERE/'Lineup.png')
def study():
    im=Image.new('RGB',(1240,870),BASE)
    banner(im,'01    /    SOURCE STUDY     ·     16 × 16','A low tail and a folded back',
        'Compare the upper row at 100%. The last two rows simulate dim stone and cloud. Terrain and interaction outlines still need a replay in the game.')
    names=['D5','K1   Low','K2   Long tail','K3   Raised','D5','F1   Profile','F2   Turned','F3   Wide']
    for group,t in enumerate(['W17    /    BROCCHINIA SENTINEL','W18    /    SUMMIT SINGER']):
        left=158+group*540
        note(im,left,158,t,14,MINT,True)
    kinds=['paper','gray','mask','brick','mist']
    notes=['Source','Grayscale','Silhouette','Stone test','Cloud test']
    note(im,32,225,'Native      1×',14,SAGE,True)
    for j,tag in enumerate(notes):
        note(im,32,304+j*113,tag,15,CREAM,True)
        note(im,32,325+j*113,'5×',13,SAGE)
    for i,n in enumerate(bodies):
        x=158+i*132+(12 if i>=4 else 0)
        note(im,x+60,192,names[i],15,HONEY if n in ['K1','F2'] else SAGE,True,True)
        for j,kind in enumerate(kinds):
            im.paste(swatch(glyph(n),kind,1),(x+j*24,214))
            im.paste(swatch(glyph(n),kind,5),(x,250+j*113))
    note(im,32,843,'K1 hides the far foreleg and widens the eye. F2 lowers the far eye and opens a five-pixel span for the W. Gold labels mark proposals for replay.',16)
    im.save(HERE/'Study.png')
def trace():
    im=Image.new('RGB',(1518,1060),BASE)
    banner(im,'02    /    FRAME STUDY     ·     32 × 32','The bite and the throat strike',
      'Read the first six columns as one hit, from the standing pose through recovery. The remaining columns show separate attack slots. All positions are local to the frame.')
    names=['Standing','0   Contact','1   Compress','2   Release','3   Overshoot','4   Settle','5   Miss','6   Withdraw','7   High','8   Low','9   High return']
    for i,caption in enumerate(names):
        x=152+i*120+(12 if i>=6 else 0)
        note(im,x+60,157,caption,14,HONEY if i in [1,6,8,9] else SAGE,True,True)
    for k,n in enumerate(['K1','F2']):
        y=185+421*k
        now=[norm(glyph(n)),*attacks(n)]
        prior=[norm(glyph(n[0]+'0')),*d5(n)]
        note(im,32,y+9,'W17    /    SENTINEL' if k==0 else 'W18    /    SINGER',14,MINT,True)
        note(im,32,y+42,n+'    ·    1×',15,CREAM,True)
        for rank,(poses,tag,kind) in enumerate([(prior,'D5    ·    3×','paper'),(now,n+'    ·    3×','paper'),(now,'Mask    ·    3×','mask')]):
            note(im,32,y+125+115*rank,tag,15,HONEY if rank==1 else SAGE,True)
            for i,pic in enumerate(poses):
                x=152+i*120+(12 if i>=6 else 0)
                if rank==1:im.paste(swatch(pic,'paper',1),(x+40,y+21))
                im.paste(swatch(pic,kind,3),(x,y+66+115*rank))
        ImageDraw.Draw(im).line((32,y+412,im.width-32,y+412),fill=RULE)
    note(im,32,1034,'Source poses follow the D5 sequence. Replay hits, misses and the return to rest with the interaction outline visible on each side.',16)
    im.save(HERE/'Attack.png')
if __name__=='__main__':
    export()
    lineup()
    study()
    trace()
