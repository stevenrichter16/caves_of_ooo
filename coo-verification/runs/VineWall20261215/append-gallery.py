from pathlib import Path
import html,base64,hashlib,json,re,io
from PIL import Image
g=Path.home()/'coo-verification/galleries/overnight-20261214-15'
s=(g/'screenshots-through-stairs.html').read_text()
assert s.count('<figure>')==240 and s.count('<h2 ')==56
photos=json.loads(Path('gallery-photos.json').read_text())
n=62
title='A path through the vines'
s=s.replace('</nav>',f'<a href="#s{n}">{title} <small>({len(photos)})</small></a></nav>')
block=f'<h2 id="s{n}">{title}</h2><section>'
for fn,c in photos:
 u=base64.b64encode(Path(fn).read_bytes()).decode()
 c=html.escape(c,quote=True)
 block+=f'<figure><button type="button" class="open"><img loading="lazy" alt="{c}" src="data:image/png;base64,{u}"></button><figcaption>{c}</figcaption></figure>'
block+='</section><a class="top" href="#index">Back to the index ↑</a>'
s=s.replace('<dialog>',block+'<dialog>')
s=s.replace('240 screenshots across 56 checks',f'{240+len(photos)} screenshots across 57 checks')
assert s.count('<figure>')==s.count('<figcaption>')==s.count('class="open"')==240+len(photos) and s.count('<h2 ')==57
unique=set()
for f in s.split('<figure>')[1:]:
 f=f.split('</figure>')[0]
 cap=re.search('<figcaption>(.+?)</figcaption>',f,re.S).group(1)
 assert cap.strip() and 'alt="'+cap+'"' in f
 data=base64.b64decode(f.split('base64,')[1].split('"')[0],validate=True)
 Image.open(io.BytesIO(data)).verify()
 unique.add(hashlib.sha256(data).digest())
assert len(unique)==240+len(photos)
p=g/'screenshots-through-vines.html'
p.write_text(s);print(p,len(unique),p.stat().st_size)
