import json, math, os, re
from reportlab.pdfgen import canvas
from reportlab.pdfbase import pdfmetrics as fm
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.colors import HexColor
from reportlab import rl_config
rl_config.useA85=0
from reportlab.lib.utils import ImageReader
root='/System/Library/Fonts/Supplemental/'
for n,f in [('main','Georgia'),('it','Georgia Italic'),('bold','Georgia Bold'),('s','Trebuchet MS'),('b','Trebuchet MS Bold')]:
 fm.registerFont(TTFont(n,root+f+'.ttf'))
d=json.load(open('script.json')); pages=d['pages']
inds={p['key']:i+2 for i,p in enumerate(pages)}
inds.update(cover=1,index=102,notes=103)
W,H=624,826
plum='#2D1731';damson='#77284B';rose='#F3ABC4';gold='#F8C887';paper='#FBF6EB';fg='#2C2331';forest='#175951';muted='#514655';linecol='#D4C5B9';ice='#AADECA'
c=canvas.Canvas('The-Early-Laugh.pdf',pagesize=(W,H),pageCompression=1)
c.setTitle('The Early Laugh   /   A visit to Earfold')
c.setAuthor('Caves of Ooo    •    Grovelands village studies')
c.setSubject('An illustrated branching dialogue script in 100 scenes')
c.setCreator('Earfold | Reading copy')

id=''
sw=fm.stringWidth
def txt(x,y,t,z=16,f='s',col=fg,sp=0,align=0):
 w=sw(t,f,z)+sp*(len(t)-1)
 x-=align*w
 if x<0 or x+w>W+0.1 or y<0 or y+z>H:print('range',id,t[:50],x,y,w)
 o=c.beginText(x,H-y-z*.8);o.setFont(f,z);o.setCharSpace(sp);o.setFillColor(HexColor(col));o.textOut(t);o.setCharSpace(0);c.drawText(o)
def rect(x,y,w,h,col):
 c.setFillColor(HexColor(col));c.rect(x,H-y-h,w,h,fill=1,stroke=0)
def rule(y,x=36,end=W-36,col=linecol,w=.8):
 rect(x,y,end-x,w,col)
def lab(x,y,t,col=damson,z=10.5,sp=1.28,align=0):
 txt(x,y,t.upper(),z,'b',col,sp,align)
def wrap(t,w,z,f):
 ls=[]
 for word in t.split():
  if not ls or sw(ls[-1]+' '+word,f,z)>w: ls.append(word)
  else:ls[-1]+=' '+word
 if len(ls)>1 and len(ls[-1])<9 and len(ls[-2].split())>2:
  left,last=ls[-2].rsplit(' ',1)
  if sw(last+' '+ls[-1],f,z)<=w:ls[-2]=left;ls[-1]=last+' '+ls[-1]
 return ls
def par(x,y,t,w,z=16,f='main',col=fg,k=1.35,draw=True):
 for l in wrap(t,w,z,f):
  if draw:txt(x,y,l,z,f,col)
  y+=z*k
 return y
def photo(art,x,y,w):
 im=ImageReader('images/'+art+'.png')
 c.drawImage(im,x,H-y-2*w/3,w,2*w/3)
def link(dest,x,y,w,h):
 c.linkAbsolute('',dest,(x,H-y-h,x+w,H-y),thickness=0)
def new(key,name,bg=paper):
 global id
 if id:c.showPage()
 id=key
 rect(0,0,W,H,bg);c.bookmarkPage(key)
 if key in d['chapters'] or key in ('cover','notes','index'): c.addOutlineEntry('%02d    '%inds[key]+name,key)
def foot(key):
 rule(774)
 lab(36,792,'The early laugh',muted,9.7);link('cover',25,779,145,44)
 lab(280,792,'Scene guide',damson,9.7,1,0.5);link('index',212,779,137,44)
 lab(456,792,'Sources',muted,9.7,1,.5);link('notes',404,779,108,44)
 txt(586,789,str(inds[key]).zfill(2),15,'main',damson,0,1)
new('cover','A visit to Earfold',plum)
photo('02-onion',0,0,W)
rect(0,416,W,3,gold)
lab(36,449,'CAVES OF OOO     /     THE GROVELANDS',rose,11)
txt(33,485,'The Early Laugh',52,'main',paper)
txt(36,557,'A visit to Earfold',23,'it',gold)
par(36,608,'Choose a line or an action to turn to its scene. On paper, follow the page numbers. Some replies depend on things you’ve heard or done. Skip any you haven’t earned.',552,16,'s',paper,1.38)
rule(698,col='#755071')
for i,(key,t,col) in enumerate([('gate','Enter Earfold',gold),('index','Browse the whole script',rose)]):
 y=715+i*52;txt(36,y,t,18,'bold',col);txt(W-38,y,str(inds[key]).zfill(2),18,'main',col,0,1)
 link(key,22,y-14,580,50)
def dialog(p,y,sz,space,draw=False):
 for k,t in p['body']:
  if k=='*':
   y=par(37,y,t,550,sz*.985,'s',muted,1.31,draw)+space
  elif k=='•':
   if draw:rect(37,y+6,6,6,damson)
   y=par(55,y+1,t,530,sz*.86,'b',forest,1.29,draw)+space
  elif k=='=':
   h=par(53,y+10,t,508,sz*.92,'it',damson,1.32,False)+8
   if draw:
    rect(36,y,552,h-y,'#F2E6D9');rect(36,y,3,h-y,damson)
    par(53,y+10,t,508,sz*.92,'it',damson,1.32)
   y=h+space
  elif k=='+':
   if draw:lab(37,y+2,t,forest,11.6,1.14)
   y+=21+space/2
  else:
   if draw:lab(37,y+sz*.19,k,forest if k=='YOU' else damson,sz*.64,.84)
   y=par(134,y,'“'+t+'”',453,sz,'main',forest if k=='YOU' else fg,1.32,draw)+space
 return y-space
def choices(p,sz,draw=False):
 z=sz*.94;h=[]
 for dest,t,*cond in p['opts']:
  th=len(wrap(t,482,z,'b'))*z*1.22
  if cond:th+=len(wrap(cond[0],477,z*.84,'s'))*z*1.08+4
  h.append(max(th+19,41))
 y=753-sum(h)
 if not draw:return y-27
 lab(36,y-23,'Choose' if len(h)>1 else 'Continue',forest,10.2,1.26)
 lab(587,y-23,'Page',forest,10.2,1.1,1)
 for idx,(dest,t,*cond) in enumerate(p['opts']):
  rule(y,col='#C6C7B7')
  if cond:
   yy=par(47,y+9,cond[0],477,z*.84,'s',muted,1.28)+4
  else:yy=y+10
  par(47,yy,t,482,z,'b',forest,1.22)
  txt(584,yy,str(inds[dest]).zfill(2),z,'main',damson,0,1)
  link(dest,28,y,568,h[idx])
  y+=h[idx]
def scene(p):
 key=p['key'];new(key,p['title'])
 loc=p['loc'].split('  /  ')
 lab(36,27,loc[0],damson,10.6,1.4)
 lab(587,27,loc[1],muted,10.6,1.15,1)
 rule(53)
 sz=34
 while sw(p['title'],'main',sz)>550:sz-=.3
 txt(34,73,p['title'],sz,'main',plum)
 art=p['art']
 width=552 if art else 0
 size=18.9;space=15
 for step in range(200):
  y0=130+(width*2/3+18 if art else 0)
  y1=dialog(p,y0,size,space)
  end=choices(p,size)
  if y1<end-20:break
  if art and width>408 and step%2==0:width-=10
  elif space>9:space-=.65
  elif size>14.6:size-=.18
  elif art and width>276:width-=7
  else:raise ValueError('cannot fit '+key)
 if size<16 or (art and width<470):print('tight',key,round(size,1),width)
 if art:photo(art,(W-width)/2,124,width)
 if not art and end-y1>105:
  space=min(23,space+(end-y1-80)/max(1,len(p['body'])-1))
  y0+=12
 done=dialog(p,y0,size,space,True)
 if done>end-9:print('overflow',key,done,end)
 choices(p,size,True)
 foot(key)
for p in pages:scene(p)
new('index','Scene guide')
lab(36,30,'Reading copy    /    Earfold');rule(53)
txt(34,71,'Scene guide',35,'main',plum)
par(36,129,'Each reading follows just part of the script. Use these shortcuts to compare routes. For a first visit, start on page 02.',540,16,'s',muted)
entries=[('gate','Walk into Earfold'),('intro','Meet Dema and take a part'),('first','Give your first reply'),('cough2','Return for the cough test'),('bare2','Return to the empty stage'),('sell2','Return to a sold-out house'),('board','Examine the stage'),('pole','Listen to Tav’s pole'),('haul','Find Iven at Cinderhold'),('bill','Unfold the tour bill'),('archive','Compare the prompt leaves at Quillhold'),('telling','Hear two accounts in Earfold'),('reveal','Catch the cook in the act'),('decide','Choose a performance'),('liftend','The well crew'),('houseend','The house'),('minute','The first minute'),('coda','What the village keeps'),('resign','Leave the investigation'),('dust','If the gills shed')]
for i,(dest,t) in enumerate(entries):
 y=197+i*27.8
 rule(y)
 txt(38,y+5,t,14.8,'s',forest)
 txt(586,y+5,str(inds[dest]).zfill(2),14.8,'b',damson,0,1)
 link(dest,26,y,571,27.8)
foot('index')
new('notes','Reading notes')
lab(36,30,'Earfold    /    Reading notes');rule(53)
txt(34,71,'Where the words come from',33,'main',plum)
par(36,131,d['note'],551,16,'s',muted)
y=235
for k,source,quote,note in d['source']:
 rule(y)
 txt(36,y+13,k,19,'bold',plum)
 txt(36,y+42,source,13,'b',damson)
 yy=par(36,y+66,quote,548,14.7,'s' if k=='The setting' else 'it',fg)+6
 y=par(36,yy,note,548,14.5,'s',muted)+15
if y>770:print('notes overflow',y)
foot('notes')
c.save()
