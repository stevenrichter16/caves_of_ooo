from pathlib import Path
import html,base64,hashlib,json,re,io
from PIL import Image
g=Path.home()/'coo-verification/galleries/overnight-20261214-15'
s=(g/'screenshots-through-coals.html').read_text()
assert s.count('<figure>')==231
for n,f,title in ((60,'FerrySlate20261215','Reading the ferry slate and straining frog oil'),(61,'CaveStairs20261215','Climbing from the interaction menu')):
 p=Path.cwd().parent/f
 photos=json.loads((p/'gallery-photos.json').read_text())
 a=f'<a href="#s{n}">{title} <small>({len(photos)})</small></a>'
 s=s.replace('</nav>',a+'</nav>')
 block=f'<h2 id="s{n}">{title}</h2><section>'
 for fn,c in photos:
  u=base64.b64encode((p/fn).read_bytes()).decode()
  c=html.escape(c,quote=True)
  block+=f'<figure><button type="button" class="open"><img loading="lazy" alt="{c}" src="data:image/png;base64,{u}"></button><figcaption>{c}</figcaption></figure>'
 block+='</section><a class="top" href="#index">Back to the index ↑</a>'
 s=s.replace('<dialog>',block+'<dialog>')
s=s.replace('231 screenshots across 54 checks','240 screenshots across 56 checks')
assert s.count('<figure>')==s.count('<figcaption>')==s.count('class="open"')==240 and s.count('<h2 ')==56
unique=set()
for f in s.split('<figure>')[1:]:
 f=f.split('</figure>')[0]
 cap=re.search('<figcaption>(.+?)</figcaption>',f,re.S).group(1)
 assert cap.strip() and 'alt="'+cap+'"' in f
 data=base64.b64decode(f.split('base64,')[1].split('"')[0],validate=True)
 Image.open(io.BytesIO(data)).verify();unique.add(hashlib.sha256(data).digest())
assert len(unique)==240
p=g/'screenshots-through-stairs.html'
p.write_text(s);print(p,len(unique),p.stat().st_size)
