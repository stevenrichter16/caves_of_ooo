from pathlib import Path
import json,re,sys,html,urllib.parse,hashlib,shutil,struct
out=Path(sys.argv[1])/'dist'
images=out/'screens';images.mkdir(exist_ok=True)
docs=Path.home()/'caves-of-ooo/Docs/Verification/MachineSystems'
s=Path('player-action-fixes.html').read_text()
receipts=json.load(open('receipt-index-102.json'))
parts=re.findall(r'<li data-topic="([^"]+)" data-build="([^"]+)" id="fix(\d+)">(.*?)</li>',s,re.S)
assert len(parts)==len(receipts)==102
rows=[];hashes={};notes=[]
def record(text,assets):
 def inline(m):
  label,fn=m.groups()
  if fn not in assets:return label
  return f'<a href="{assets[fn]}" data-src="{assets[fn]}">{label or "Screenshot"}</a>'
 def convert(t):
  t=html.escape(t)
  t=re.sub(r'!?\[([^\[\]]*)\]\(([^)]+)\)',inline,t)
  t=re.sub(r'\*\*([^*]+)\*\*',r'<strong>\1</strong>',t)
  return re.sub(r'\x60([^\x60]+)\x60',r'<code>\1</code>',t)
 result=[]
 text=re.sub(r'~/coo-verification/[^\s\x60]+','the private verification folder',text)
 text=re.sub(r'(?m)^!\[[^\n]*\]\([^\n]*png\)\s*$','',text)
 for block in re.split(r'\n\s*\n',text.strip()):
  lines=block.strip().splitlines()
  if not lines:continue
  if lines[0].startswith('|'):
   section=[]
   for line in lines:
    if re.fullmatch(r'[ |:\-]+',line):continue
    cells=[x.strip() for x in line.strip().strip('|').split('|')]
    tag='td' if section else 'th'
    section.append('<tr>'+''.join(f'<{tag}>{convert(c)}</{tag}>' for c in cells)+'</tr>')
   result.append('<div class="tablewrap"><table>'+''.join(section)+'</table></div>')
  elif lines[0].startswith(('* ','- ')):
   result.append('<ul>'+''.join('<li>'+convert(z.strip())+'</li>' for z in re.split(r'(?m)^[*-] ',block) if z.strip())+'</ul>')
  elif lines[0].startswith('#'):
   result.append('<h3>'+convert(lines[0].lstrip('# '))+'</h3>')
   if len(lines)>1:result.append('<p>'+convert(' '.join(lines[1:]))+'</p>')
  else:result.append('<p>'+convert(' '.join(lines))+'</p>')
 return ''.join(result).replace('../','')
for (topic,build,num,ent),(i,commit,subject,rp,raw) in zip(parts,receipts):
 assert i==int(num)==len(rows)+1
 t=html.unescape(re.search(r'<h2>(.+?)</h2>',ent)[1])
 before,fix,example=[html.unescape(x) for x in re.findall(r'<dd>(.+?)</dd>',ent)]
 assert all([t,before,fix,example])
 snaps=[];refs={}
 for j,(uri,cap) in enumerate(re.findall(r'<img loading="lazy" src="([^"]+)" alt="[^"]*"></a><figcaption>(.+?)</figcaption>',ent),1):
  path=Path(urllib.parse.unquote(urllib.parse.urlparse(html.unescape(uri)).path)).resolve()
  assert docs in path.parents and path.parent==Path(rp).parent and path.suffix=='.png'
  b=path.read_bytes()
  assert b[:8]==b'\x89PNG\r\n\x1a\n' and struct.unpack('>II',b[16:24])==(1280,800)
  url=f'screens/{i:03}-{j}.png'
  (out/url).write_bytes(b)
  hashes[url]=hashlib.sha256(b).hexdigest()
  refs[path.name]=url;snaps.append([url,html.unescape(cap)])
 assert len(snaps)==ent.count('<figure>')>0
 rows.append(dict(id=i,topic=html.unescape(topic),build=build,title=t,before=before,fix=fix,example=example,pics=snaps,ref=commit[:9]))
 notes.append(record(raw,refs))
assert len(hashes)==400
for name,payload in [('fixes',rows),('notes',notes)]:
 script='const '+name+' = '+json.dumps(payload,ensure_ascii=False,separators=(',',':'))+';\n'
 assert not re.search(r'file:|/Users/|/private/|\.\./|~/',script),[(m.group(0),script[m.start()-45:m.end()+62]) for m in re.finditer(r'file:|/Users/|/private/|\.\./|~/',script)][:2]
 (out/(name+'.js')).write_text(script)
(out.parent.parent/'102-integrity.json').write_text(json.dumps(hashes))
print(len(rows),len(hashes),len(set(hashes.values())),sum(p.stat().st_size for p in images.iterdir()))
