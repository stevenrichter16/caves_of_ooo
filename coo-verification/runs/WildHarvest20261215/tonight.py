from pathlib import Path
import re,base64,html,hashlib,io
from PIL import Image
g=Path.home()/'coo-verification/galleries/expected-actions-20261214'
s=(g/'gallery.html').read_text()
sections=re.findall('<h2>(.*?)</h2><section>(.*?)</section>',s,re.S)
assert len(sections)>=52
sections=sections[5:]
d=g.parent/'overnight-20261214-15';d.mkdir(exist_ok=True)
out=d/'screenshots.html'
pics=set();subheads=[];body=[]
for idx,(title,section) in enumerate(sections,6):
 figures=re.findall('<figure>(.*?)</figure>',section,re.S);assert figures
 for fig in figures:
  raw=base64.b64decode(re.search(r'src="data:image/png;base64,([^"]+)"',fig)[1],validate=True)
  with Image.open(io.BytesIO(raw)) as pic:pic.verify()
  cap=re.search(r'<figcaption>(.*?)</figcaption>',fig,re.S)[1];assert cap.strip()
  pics.add(hashlib.sha256(raw).hexdigest())
 subheads.append(f'<a href="#s{idx}">{title} <small>({len(figures)})</small></a>')
 body.append(f'<h2 id="s{idx}">{title}</h2><section>'+section+'</section><a class="top" href="#index">Back to the index ↑</a>')
assert len(pics)==sum(x.count('<figure>')for x in body)
head=s[:s.index('<h1>')].replace('Expected actions','Overnight playtests').replace('</style>','a{color:#e4cc8a;text-decoration:none}a:hover{text-decoration:underline}nav{display:grid;grid-template-columns:repeat(auto-fill,minmax(min(330px,100%),1fr));gap:10px 20px;padding:18px 0}small,.top,p{color:#a6c5b4}summary{cursor:pointer;color:#e4cc8a}h2{scroll-margin:12px}figcaption{line-height:1.45}dialog img{display:block;max-height:78vh;object-fit:contain}#caption{padding:6px 10px}figure{background:#12241f;border:1px solid #2b4739;border-radius:4px;overflow:hidden}figcaption{padding:10px 12px}section{margin-bottom:10px}</style>')
intro=f'<h1 id="index">Caves of Ooo · Overnight playtests</h1><p>December 14–15, 2026 · Chicago time · {len(pics)} screenshots across {len(body)} checks</p><p>Open an image to see it at full size. Use ← and → to browse, and Esc to close. Earlier screens are included for comparison.</p><details open><summary>Jump to a check</summary><nav>'+''.join(subheads)+'</nav></details>'
out.write_text(head+intro+''.join(body)+s[s.index('<dialog>'):])
print(out,len(body),len(pics),out.stat().st_size)
