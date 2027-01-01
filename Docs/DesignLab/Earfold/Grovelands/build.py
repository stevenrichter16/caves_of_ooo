import json, os, re
from reportlab.pdfgen import canvas
from reportlab.pdfbase import pdfmetrics as pm
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.colors import HexColor
from reportlab.lib.utils import ImageReader
V=json.load(open("villages.json"))
M=json.load(open("earfold.json"))
W,H=1120,810
froot='/System/Library/Fonts/Supplemental/'
for name,file in [('r','Trebuchet MS'),('b','Trebuchet MS Bold'),('i','Georgia Italic'),('h','Georgia'),('bold','Georgia Bold')]:
    pm.registerFont(TTFont(name,froot+file+'.ttf'))
c=canvas.Canvas('Grovelands.pdf',pagesize=(W,H),pageCompression=1)
c.setCreator("Caves of Ooo | Illustrated concept book")
c.setSubject("Five alternative village proposals, ten concept plates and an interactive table of contents")
c.setTitle('Five villages for the Grovelands')
c.setAuthor('Caves of Ooo  /  Design studies')
dark='#102924'; dark2='#163832'; light='#FAF7ED'; green='#82BE9E'; straw='#F4CE86'; fg='#19312C'; muted='#466159'; pale='#C0D6CB'; rule='#BFCBC0'
cw=pm.stringWidth
def rect(x,y,w,h,color):
    c.setFillColor(HexColor(color));c.rect(x,H-y-h,w,h,stroke=0,fill=1)
def line(x,y,x1,y1,col=rule,width=1):
    c.setLineWidth(width);c.setStrokeColor(HexColor(col));c.line(x,H-y,x1,H-y1)
def txt(x,y,s,size=16,col=fg,f='r',align='left',sp=0):
    wid=cw(s,f,size)+sp*(len(s)-1)
    if align=='right':x-=wid
    if align=='center':x-=wid/2
    if x+wid>W-10 or x<-1: print('wide',page,s[:30],round(x+wid,1))
    t=c.beginText(x,H-y-size*.78)
    t.setFont(f,size);t.setCharSpace(sp);t.setFillColor(HexColor(col));t.textOut(s);t.setCharSpace(0);c.drawText(t)
def label(x,y,s,col=muted,sz=12,align='left',sp=1.45):txt(x,y,s.upper(),sz,col,'b',align,sp)
def wrap(s,f,size,w):
    ls=[]
    for word in s.split(' '):
        if not ls or cw(ls[-1]+' '+word,f,size)>w:ls.append(word)
        else:ls[-1]+=' '+word
    if len(ls)>1 and len(ls[-1])<10 and len(ls[-2].split())>2:
        a,b=ls[-2].rsplit(' ',1)
        if cw(b+' '+ls[-1],f,size)<w:ls[-2]=a;ls[-1]=b+' '+ls[-1]
    return ls
def para(x,y,w,s,sz=16,col=fg,f='r',lh=0):
    lh=lh or sz*1.29
    for l in wrap(s,f,sz,w):
        txt(x,y,l,sz,col,f)
        y+=lh
    return y
def fit(x,y,w,h,s,sz=16,col=fg,f='r',ratio=1.29):
    old=sz
    while len(wrap(s,f,sz,w))*sz*ratio>h and sz>10:sz-=.2
    if sz<13.8:print('small',page,round(sz,1),s[:34])
    return para(x,y,w,s,sz,col,f,sz*ratio)
def img(v,x,y,w,e=False):
    path='plates/'+v['id']+('-event' if e else '')+'.png'
    im=ImageReader(path);iw,ih=im.getSize();h=w*ih/iw
    c.drawImage(im,x,H-y-h,w,h)
    return y+h
def link(key,x,y,w,h):
    c.linkAbsolute('',key,(x,H-y-h,x+w,H-y),thickness=0)
page=0
def start(key,title,night=False):
    global page
    if page:c.showPage()
    page+=1
    c.bookmarkPage(key);c.addOutlineEntry(title,key,level=0,closed=False)
    rect(0,0,W,H,dark if night else light)
def frame(tag,night=False,accent=None):
    co=pale if night else muted;cl='#39544B' if night else rule
    label(44,24,'Caves of Ooo    /    The Grovelands',co,11.3)
    label(W-44,24,tag,accent or co,11.3,'right')
    line(44,48,W-44,48,cl)
    line(44,763,W-44,763,cl)
    label(44,780,'Index',co,10.7);link('start',38,765,70,42)
    label(125,780,'Map',co,10.7);link('map',115,765,60,42)
    label(198,780,'The early laugh',co,10.7);link('laugh',186,765,155,42)
    label(365,780,'Sources',co,10.7);link('notes',352,765,103,42)
    label(W-44,780,'Concept studies     /     '+str(page).zfill(2),co,10.7,'right')
def block(x,y,w,h,head,body,ac=muted,co=fg,sz=16):
    label(x,y,head,ac,12.1)
    return fit(x,y+23,w,h-23,body,sz,co)
def title(x,y,t,width,sz=42,col=fg):
    while cw(t,'h',sz)>width:sz-=.25
    txt(x,y,t,sz,col,'h')
gods=['Reader','Wedded','Salted','Bower','Counter','Rooted']
start('start','Five villages for the Grovelands',True)
rect(0,0,1120,400,dark2)
img(V[1],520,0,600)
label(44,43,"Caves of Ooo     /     Place studies",straw,12)
txt(42,102,'Five villages for',54,light,'h')
txt(42,168,'the Grovelands',54,light,'i')
para(45,262,418,'Five alternatives for one new settlement. Each begins with a piece of ground the player can already walk across.',19,pale,'r',26)
label(45,361,'Art pass   ·   72ca5acc4     /     Seed 65',green,11.5)
label(44,428,'Choose a village',pale,11.7)
label(357,428,'What brings you back',pale,11.7)
label(1075,428,'Pages',pale,11.7,'right')
for j,v in enumerate(V):
    y=460+58*j
    line(44,y,1076,y,'#355046')
    txt(44,y+19,'0'+str(j+1),16,v['color'],'b')
    txt(90,y+15,v['name'],24,light,'h')
    txt(357,y+19,v['index'],16.5,pale)
    txt(1076,y+17,str(3+j*3).zfill(2)+' – '+str(5+j*3).zfill(2),17,v['color'],'b','right')
    link(v['id'],40,y,1040,58)
line(44,750,1076,750,'#355046')
label(44,776,'Regional map    02',straw,11);link('map',40,753,210,50)
label(352,776,'An evening in Earfold    18',straw,11);link('laugh',338,753,276,50)
label(1076,776,'Design notes & sources    19',straw,11,'right');link('notes',792,753,288,50)
start('map','Five reaches, five candidate sites')
frame('A guide to the five reaches')
title(42,69,'Around the Stump',670,45)
txt(1075,91,'Northwest survey    /    x, y',16,muted,'i','right')
# Actual authored overworld cells cropped to x 0 through 8, y 0 through 9.
rows=['GGGGGGGGS','GGTTTGGSS','GTTTTTGSS','GTTTTTGGS','GTTTTGGGS','GGTTTTGGS','GGGGGGGSS','GGGTGGSSS','GGGGGSSSS','OOOGSSSSS']
cols={'G':'#355F4F','T':'#73503B','S':'#BCA974','O':'#473C5A'}
mx,my,k=72,164,49
for j,row in enumerate(rows):
    txt(mx-17,my+k*j+17,str(j),12,muted,'b','center')
    for i,t in enumerate(row):
        if j==0:txt(mx+i*k+k/2,my-22,str(i),12,muted,'b','center')
        x=mx+i*k;y=my+j*k
        rect(x,y,k-1,k-1,cols[t])
for v in V:
    i,j=v['xy'];x=mx+i*k;y=my+j*k
    rect(x+3,y+3,k-7,k-7,v['color']);txt(x+k/2,y+14,v['id'][:2],20,dark,'b','center');link(v['id'],x,y,k,k)
for i,j,s in [(3,3,'R'),(5,4,'D'),(3,6,'M'),(6,6,'C'),(4,6,'O'),(5,9,'P'),(7,8,'G')]:
    txt(mx+i*k+24,my+j*k+16,s,16,light if (i,j)!=(5,9) and (i,j)!=(7,8) else dark,'bold','center')
for j,(a,b) in enumerate([('G','Grovelands'),('T','Stump'),('S','Spread'),('O','Overwrit')]):
    rect(72+115*j,671,12,12,cols[a]);txt(90+115*j,671,b,13,fg,'b')
para(72,699,463,'R  Root     D  Deepest Cathedral     M  Morrowfast     C  Cinderhold',13,muted,'r',18)
para(72,719,463,'O  Olderdeep below ground     P  Posy     G  Gantry',13,muted,'r',18)
for j,v in enumerate(V):
    x=565;y=148+j*83
    line(x,y,1076,y)
    txt(x,y+15,v['id'][:2]+'     '+v['name'],20,v['ink'],'bold')
    txt(1075,y+17,'(%d, %d)'%tuple(v['xy']),17,muted,'b','right')
    txt(x,y+47,v['reach']+'    /    '+v['form']+'    /    '+v['site'],15.4,fg)
    link(v['id'],x,y,510,80)
line(565,563,1076,563)
block(565,584,510,164,'How to read the plates','The coloured squares mark surveyed wilderness on seed 65. Pick one to become a village. Each pair shows an ordinary day and a local emergency. The full plans compress the game’s wide 80 × 25 floor so you can see a whole settlement. The prints suggest paths and sightlines. A playable version would still need a tile plan and visibility checks.',muted,fg,16.2)

for j,v in enumerate(V):
    ac=v['ink'];bright=v['color'];tag=v['id'][:2]+'   /   '+v['name']
    start(v['id'],v['name']+'  /  Ground plan',True)
    frame(tag+'     /     Ground plan',True,bright)
    title(41,64,v['name'],460,49,light)
    label(1077,73,v['reach']+'     /     '+v['form']+'     /     (%d, %d)'%tuple(v['xy']),bright,11.5,'right')
    txt(1076,100,v['line'],16.8,pale,'i','right')
    img(v,44,139,645)
    x=719;w=357
    block(x,141,w,149,'Primary feature',v['primary'],bright,light,16)
    block(x,297,w,147,'Secondary features',v['secondary'],bright,light,16)
    block(x,453,w,123,'Everyday services',v['basic'],bright,light,16)
    line(44,588,1076,588,'#436255')
    block(44,607,638,145,'Founding    /    '+v['gen'],v['found'],bright,light,16)
    block(x,607,w,145,'Trade & table',v['trade'],bright,light,15.7)
    start(v['id']+'-people',v['name']+'  /  People, services and the Six')
    frame(tag+'     /     Life in the village',False,ac)
    title(42,68,v['civic'],760,41)
    txt(1075,88,'The thirty-sixth generation',16,muted,'i','right')
    fit(44,137,486,99,v['clash'],17)
    rect(562,129,514,115,dark)
    q=fit(581,144,474,64,v['quote'],17.6,light,'i',1.21)
    txt(582,216,v['who'],13.1,bright,'b')
    line(44,265,1076,265)
    txt(44,284,'Three local services',25,ac,'h')
    txt(574,284,'The Six at home',25,ac,'h')
    line(548,280,548,741,rule)
    for i,(name,desc) in enumerate(v['services']):
        y=338+137*i
        txt(44,y,'0'+str(i+1),15.5,ac,'b')
        txt(80,y-2,name,18.5,fg,'bold')
        fit(80,y+26,444,104,desc,15.55,fg,'r',1.26)
    for i,body in enumerate(v['gods']):
        y=336+54*i
        txt(574,y,gods[i],14.7,ac,'b')
        fit(652,y,423,50,body,14.5,fg,'r',1.17)
    line(574,662,1076,662)
    block(574,676,502,80,'A local superstition',v['rites'],ac,fg,15)
    start(v['id']+'-event',v['name']+'  /  '+v['event'])
    frame(tag+'     /     Threats & quests',False,ac)
    title(42,68,v['event'],835,42)
    label(1076,91,'Recurring incident',ac,11.3,'right')
    img(v,44,138,621,True)
    block(694,138,382,148,'What to watch for',v['hazard'],ac,fg,16)
    rect(692,297,384,104,dark)
    fit(708,308,350,62,v['plea'],16.7,light,'i',1.23)
    txt(708,378,v['caller'],13.6,bright,'b')
    block(694,416,382,151,'If you intervene',v['response'],ac,fg,16)
    line(44,576,1076,576)
    for i,(name,body) in enumerate(v['quests']):
        x=44+527*i
        label(x,595,('Local request','On a later visit')[i],ac,11.3)
        txt(x,617,name,20.2,fg,'bold')
        fit(x,649,498,104,body,15.7,fg,'r',1.245)

ac=V[1]['ink'];bright=V[1]['color']
start('laugh','Earfold  /  The early laugh')
frame('Earfold     /     A longer mystery',False,ac)
title(42,67,'The early laugh',675,42)
txt(1075,86,'Earfold, Cinderhold and Quillhold',16.5,muted,'i','right')
rect(44,126,1032,112,dark)
label(60,141,'First performance',bright,11.3)
fit(60,166,497,62,M['start'],16.4,light,'r',1.22)
txt(590,141,M['reply'],17.2,bright,'i')
fit(590,166,463,62,M['stage'],16.4,light,'r',1.22)
label(44,257,'Your first reply',ac,11.8)
label(364,257,'Dema on your return',ac,11.8)
label(758,257,'What you can try',ac,11.8)
for i,row in enumerate(M['choices']):
    y=281+88*i;line(44,y,1076,y)
    a,b,d,e=row
    z=fit(44,y+10,302,37,a,15,fg,'b',1.18)
    fit(44,z+5,298,(y+83)-(z+5),b,14.5,muted,'r',1.16)
    fit(364,y+10,367,73,d,15.2,ac,'i',1.19)
    fit(758,y+10,313,72,e,15.1,fg,'r',1.2)
line(44,545,1076,545)
for i,(head,body) in enumerate(M['clues']):
    x=44+350*i
    txt(x,562,head,18.3,fg,'bold')
    fit(x,589,327,90,body,14.45,fg,'r',1.19)
rect(44,687,1032,65,'#EEE1DA')
fit(58,694,1002,53,M['end'],14.6,fg,'r',1.17)
start('notes','Design notes and reading list',True)
frame('Scope & reading list',True,straw)
title(42,68,'What carries over',890,42,light)
fit(45,132,1016,78,'My pick is Earfold. The player can take a part in a farce, hear an empty seat laugh and arrange the next performance in a single visit. The same wall makes the room, carries the voices and puts the audience in danger. Throughbole is the stronger choice if you want family loyalties to drive the story.',19,light,'h',1.3)
line(44,222,1076,222,'#436255')
left=[
('Common ground','All five are alternatives for one village in Choir country. The ground provides a seep, living light and old singing. Ordinary people brought the cloth, tools and trade. No village charges for the seep, digs a cellar or depends on an open fire. Ordinary compost rows remain walkable.'),
('What is new','The names, people, incidents, economies, local rites, dialogue and service effects are proposals. Generation dates locate fictional founders in established history. The three local services per village are new designs after a review of town offerings. No playtest or exhaustive runtime comparison was performed.'),
('What the player knows',M['guard']),
('What the art shows','Ten original ImageGen studies use the right-hand second-pass captures as visual references. Weather, shutter positions, furniture and sightlines vary between plates. The giant fallen tree is a local tree. It carries no claim about the Tree that was felled.')]
right=[
('01    Canon and culture','Lore/10_Bible.md §IV, 11_SecondSpine.md §C4 and MYSTERY-LEDGER.md. See also Voices/VOICE-CARDS.md, History/08_MaterialCulture.md, Codex/11_ChoirGroveSign.md and the faction studies on the Choir, Recension, Curation, Concord, Bower, village kin, Tent-Right and Driving Bloom.'),
('02    Map and second art pass','At feature/grovelands-second-art-pass, 72ca5acc4. See WorldMapAuthoring.cs, GrovelandsAtlas.cs, Docs/Verification/FrameStudy/Forest/Region/Sites.tsv and Docs/ArtReviews/Grovelands/Screening/Close. FenDay, WallDay, FieldDay and GroveDay supplied the art references.'),
('03    What the wood already does','Docs/GROVELANDS-COMPOSITION.md and GROVELANDS-LANDMARKS.md, Objects.json, GroveLaw.cs, GrovelandsLandmarks.cs, BloomGoal.cs, Noise.cs and Conversations/RotChoir.json. The fifth event also uses Signs/BellsBoth.png as a reference for the flower.'),
('04    Existing settlement services','VillagePopulationBuilder.cs, SecondExplorationServices.cs, TradeServicePart.cs, the local conversations, place profiles and regional exchanges. Examples include rental desks, copied books, normal freight, lodging, repairs, aid and the Choir’s early Bloom intervention.')]
for x,items in [(44,left),(575,right)]:
    for i,(title1,body) in enumerate(items):
        block(x,242+i*128,493,122,title1,body,straw if x==44 else green,light if x==44 else pale,15.25)
c.save()
print('pages',page)
