from pathlib import Path
from PIL import Image, ImageDraw, ImageFont,ImageStat
from collections import defaultdict
import html,base64,hashlib,json,math
r=Path.home()/'coo-verification/runs';d=Path('Docs/Verification/MachineSystems');dest=r.parent/'galleries'/'expected-actions-20261214';dest.mkdir(parents=True,exist_ok=True)
names='WellmeetKeeper CarriedKnitmoss PackStorageCategories ArchiveFirstQuestions StoredRemedies CarriedKeys AffordableTrade TakeOne GroundRecipeBooks SillRepairManuals WholeStackReadout VillageRepairNews ReadingKnotflaxCord UnstakeCordSnare LooseFood'.split()
original={}
# Keep numbering stable if further evidence is committed.
for base in [d,r]:
 for name in names:
  if base==d and name=='LooseFood':continue
  for p in sorted((base/(name+'20261214')).rglob('*.png')):
   im=Image.open(p)
   if im.size!=(1280,800): continue
   h=hashlib.sha256(im.convert('RGB').tobytes()).digest()
   if h not in original: original[h]=p.resolve()
source=list(original.values())
groups=[
('Wellmeet and its keeper',[(2,'Explaining the visit'),(1,'Dovrek names the recipient'),(3,'Reporting back to Varrik'),(37,'Returning after an earlier payment')]),
('Medicine inside a satchel',[(38,'Knitmoss in the earlier bag menu'),(4,'Applying one knitmoss pad'),(39,'The remaining pad in the bag'),(11,'Sumpsieve pad before the change'),(12,'The action for treating gas poisoning')]),
('Finding and using things in the pack',[(40,'Earlier Containers filter'),(5,'Field satchel in Containers'),(7,'Opening the satchel'),(6,'Selecting the stored key'),(44,'The key after Continue'),(13,'Opening the iron strongbox'),(42,'Looking for lamp oil by category'),(8,'Lamp oil in the Reagents filter')]),
('Meeting the archivists',[(41,'Earlier first greeting'),(9,'Asking Hollin about her map'),(10,'Asking Teodra about the ledger')]),
('Buying and selling at Sill',[(43,'Offering a stack to the farmer'),(16,'The earlier quote for all four'),(48,'The unaffordable offer is refused'),(14,'The quantity Ostrel can afford'),(45,'The quote explains the shortfall'),(46,'Two portions for six drams'),(49,'The same offer with a funded buyer'),(15,'Buying a single seed')]),
('Taking one item from a stack',[(47,'Earlier pickup options'),(19,'Taking one from the ground'),(53,'Choosing a portion in the world menu'),(52,'The direct pickup choice'),(18,'Taking one from a crate'),(50,'Using the crate quantity control'),(17,'The carried portion after Continue')]),
('Checking what fits in the pack',[(58,'The earlier pickup details'),(27,'Weight of the ground stack'),(26,'Weight of the crate stack'),(28,'Details for the final piece')]),
('Reading books on the ground',[(51,'Finding a book within reach'),(20,'Reading the master book at Cinderhold'),(54,'The learned recipes after Continue'),(55,'Reading a regional recipe'),(21,'The original recipe paper at Sill'),(22,'Ward oil in the recipe list')]),
('Village repair manuals',[(59,'Examining the well guide'),(25,'Materials for the well repair'),(24,'Dovrin after the repair'),(56,'Examining the oven guide'),(23,'Materials for the oven repair'),(57,'Returning to the oven after Continue'),(60,'The farmer after the work')]),
('Asking about finished village work',[(61,'Visiting the elder again'),(31,'The elder on the well'),(30,'The elder on the rebuilt oven'),(29,'Who cares for the watch lantern')]),
('Knotflax and the unused cord snare',[(62,'The earlier cord description'),(32,'What two coils can do'),(33,'Inspecting the newly laid loop'),(36,'Taking down the untriggered loop'),(35,'Why the coil will not fit'),(34,'Clearing a loop from an older save'),(65,'After the snare menu closes (UI capture)')]),
('Eating food within reach',[(63,'Inspecting the ground near the rations'),(64,'The earlier menu for loose food'),(68,'Eating the singleton underfoot'),(70,'Eating one of two dried meats'),(67,'Selecting the cooked meat from a pile'),(66,'After the food menu closes (UI capture)'),(71,'Eating the wrapped field meal'),(69,'Eating the brewed mending morsel')])]
allnums=[i for _,g in groups for i,_ in g];assert sorted(allnums)==list(range(1,72)),(len(source),allnums)
assert source[0].name=='addressed-receipt.png' and source[70].parent.name=='wrapped'
font=ImageFont.truetype('/System/Library/Fonts/Helvetica.ttc',32)
out=['<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Caves of Ooo · Expected actions</title><style>*{box-sizing:border-box}body{background:#101b17;color:#e7eddf;font:17px system-ui;margin:0 auto;max-width:1550px;padding:20px}h1{font-size:1.8rem}h2{margin-top:2.4rem}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(385px,100%),1fr));gap:14px}figure{margin:0}button{background:none;border:0;color:inherit;padding:0;text-align:left;cursor:zoom-in;width:100%;font:inherit}img{width:100%;height:auto}figcaption{padding:4px 0 12px}dialog{width:min(98vw,1370px);background:#112019;color:#fcfcf2;border:1px solid #72876a;padding:12px}dialog button{cursor:pointer;width:auto;padding:8px}dialog::backdrop{background:#000c}</style><h1>Caves of Ooo · Expected player actions</h1><p>December 14, 2026 · Click a screenshot to open the original. Use the arrow keys to browse and Escape to close.</p>']
for ix,(header,items) in enumerate(groups,1):
 sheet=Image.new('RGB',(2*1280+32,math.ceil(len(items)/2)*858+8),'#10201a');draw=ImageDraw.Draw(sheet)
 out.append('<h2>'+html.escape(header)+'</h2><section>')
 for j,(num,title) in enumerate(items):
  p=source[num-1];photo=Image.open(p).convert('RGB')
  x=8+(j%2)*1296;y=6+(j//2)*858
  draw.text((x+8,y+3),title,font=font,fill='#f1ead1');sheet.paste(photo,(x,y+47))
  alt=html.escape(title,quote=True);uri='data:image/png;base64,'+base64.b64encode(p.read_bytes()).decode()
  out.append('<figure><button type="button" class="open"><img loading="lazy" alt="'+alt+'" src="'+uri+'"></button><figcaption>'+alt+'</figcaption></figure>')
 out.append('</section>');sheet.save(dest/f'{ix:02}.png',optimize=True)
out.append('''<dialog><button id="left">← Previous</button> <button id="right">Next →</button> <button id="closeView">Close</button><img id="large"><div id="caption"></div></dialog><script>const buttons=[...document.querySelectorAll('.open')],box=document.querySelector('dialog'),large=document.getElementById('large'),cap=document.getElementById('caption');let idx=0;function show(i){idx=(i+buttons.length)%buttons.length;const im=buttons[idx].querySelector('img');large.src=im.src;large.alt=im.alt;cap.textContent=(idx+1)+' / '+buttons.length+' · '+im.alt;if(!box.open)box.showModal()}buttons.forEach((b,i)=>b.onclick=()=>show(i));document.getElementById('left').onclick=()=>show(idx-1);document.getElementById('right').onclick=()=>show(idx+1);document.getElementById('closeView').onclick=()=>box.close();document.addEventListener('keydown',e=>{if(!box.open)return;if(e.key==='ArrowLeft'){e.preventDefault();show(idx-1)}if(e.key==='ArrowRight'){e.preventDefault();show(idx+1)}})</script></html>''')
(dest/'gallery.html').write_text(''.join(out))
print(dest,len(source),len(allnums))
