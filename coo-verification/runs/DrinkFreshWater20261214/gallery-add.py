from pathlib import Path
import base64,html,re,sys,hashlib
from PIL import Image,ImageDraw,ImageFont
g=Path.home()/'coo-verification/galleries/expected-actions-20261214'
p=g/'gallery.html';t=p.read_text();seen={hashlib.sha256(base64.b64decode(u)).digest() for u in re.findall('src="data:image/png;base64,([^"]+)"',t)}; orig=t.count('class="open"')
r=Path(__file__).parent;q=r.parent/'StoredProvisions20261214';s=r.parent/'FurnitureAvailability20261214'
def sheet(title,rows):
 global t
 if '<h2>'+title+'</h2>' in t:return
 entries=[]
 for source,caption in rows:
  data=source.read_bytes();key=hashlib.sha256(data).digest()
  if key in seen:continue
  seen.add(key);entries.append((source,caption,data))
 if not entries:return
 seq=max(int(x.stem) for x in g.glob('[0-9]*.png'))+1
 label=ImageFont.truetype('/System/Library/Fonts/Helvetica.ttc',29)
 sh=Image.new('RGB',(2592,858*((len(entries)+1)//2)+8),'#10201a');draw=ImageDraw.Draw(sh)
 parts=['<h2>'+html.escape(title)+'</h2><section>']
 for j,(f,c,d) in enumerate(entries):
  im=Image.open(f).convert('RGB');assert im.size==(1280,800)
  x=8+1296*(j%2);y=6+858*(j//2);draw.text((x+8,y),c,font=label,fill='#f1ead1');sh.paste(im,(x,y+45))
  h=html.escape(c,quote=True);u=base64.b64encode(d).decode();parts.append(f'<figure><button type="button" class="open"><img loading="lazy" alt="{h}" src="data:image/png;base64,{u}"></button><figcaption>{h}</figcaption></figure>')
 parts.append('</section>');t=t.replace('<dialog>',''.join(parts)+'<dialog>',1);sh.save(g/f'{seq:02d}.png',optimize=True)
 tmp=g/'gallery.next.html';tmp.write_text(t);tmp.replace(p)
 print(seq,len(entries),title)
if len(sys.argv)==1:
 sheet('Drinking from the flask and the well',[(r/'drink-in-sill/water-instructions.png','Instructions on the Sill flask'),(r/'drink-at-wellmeet/drink-option.png','Drink water from the refilled tonic flask'),(r/'last-sip-continue/refill-original-glass.png','Refill the same glass after Continue'),(r/'read-draw-at-the-well/two-water-actions.png','Earlier wording at the well'),(r/'read-drink-here/two-water-actions.png','Choose between drinking here and filling the flask')])
 sheet('Eating from a carried pantry',[(r/'food-in-the-chest/food-in-the-chest.png','Earlier menu for food in a chest'),(q/'eat-in-chest/eat-from-container.png','Eat one from the wooden chest'),(q/'eat-in-campbox/eat-from-container.png','Eat one from the camp box'),(q/'use-the-named-pantry/selection-after-one-portion.png','One portion remains selected in the pantry')])
else:
 import json
 sheet('Using village chairs and beds',[(s/f,c) for f,c in json.loads((s/'gallery-photos.json').read_text())])
print('gallery entries',t.count('class="open"'))
