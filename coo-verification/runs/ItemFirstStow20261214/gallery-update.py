from pathlib import Path
import base64,html
from PIL import Image,ImageDraw,ImageFont
dest=Path.home()/'coo-verification/galleries/expected-actions-20261214'
src=Path.cwd()/'Docs/Verification/MachineSystems/ItemFirstStow20261214'
pics=[('Putting a loose key in the Sill satchel', 'key-in-sill.png'), ('Choosing where the food goes', 'choose-container.png'), ('The pack stays open after stowing', 'camp-box-packed.png'), ('Choosing the green-labeled pantry', 'choose-pantry.png')]
page=dest/'gallery.html';s=page.read_text();assert s.count('class="open"')==75 and '<dialog>' in s
blocks=['<h2>Putting an item away from its inventory row</h2><section>']
sheet=Image.new('RGB',(2592,1724),'#10201a');draw=ImageDraw.Draw(sheet)
font=ImageFont.truetype('/System/Library/Fonts/Helvetica.ttc',30)
for j,(title,name) in enumerate(pics):
 p=src/name;img=Image.open(p).convert('RGB');assert img.size==(1280,800)
 x=8+(j%2)*1296;y=6+(j//2)*858;draw.text((x+8,y+3),title,font=font,fill='#f1ead1');sheet.paste(img,(x,y+47))
 caption=html.escape(title,quote=True);uri='data:image/png;base64,'+base64.b64encode(p.read_bytes()).decode();blocks.append('<figure><button type="button" class="open"><img loading="lazy" alt="'+caption+'" src="'+uri+'"></button><figcaption>'+caption+'</figcaption></figure>')
blocks.append('</section>');s=s.replace('<dialog>',''.join(blocks)+'<dialog>',1)
assert s.count('class="open"')==79
sheet.save(dest/'14.png',optimize=True)
q=dest/'gallery.next.html';q.write_text(s);q.replace(page)
