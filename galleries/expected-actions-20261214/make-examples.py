from pathlib import Path
from html import escape as e
from collections import Counter
import json, re, base64
exec(Path('fixes-through-flasks.py').read_text().split('# The order')[0].split('assert sorted')[0])
rows=json.load(open('receipt-index-102.json'))
cases=[t.split('|') for t in Path('player-action-stories.txt').read_text().splitlines()]
assert len(cases)==102 and all(len(c)==4 and all(map(str.strip,c)) for c in cases)
assert len({c[0] for c in cases})==102
assert all((a,b)==(k,t) for (a,b),(i,k,t,p,x) in zip(lines,rows))
topics={i:g for g,ns in groups for i in ns}
assert len(topics)==102
out=['''<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Caves of Ooo · 102 player action fixes</title><style>
:root{color-scheme:light;--ink:#142c29;--mint:#006952;--paper:#faf9f4;--line:#ced7cb;--muted:#415a53;--gold:#91530a}
*{box-sizing:border-box}body{background:var(--paper);color:var(--ink);font:17px/1.47 -apple-system,BlinkMacSystemFont,system-ui,sans-serif;margin:0}header{background:#102d28;color:#f8f4e2;border-top:6px solid #ebbc63;padding:33px 0 27px}main,.head{max-width:1040px;margin:auto;padding:0 28px}h1{font:normal clamp(36px,5vw,54px)/1.1 Georgia,serif;letter-spacing:-1px;margin:12px 0 18px}header p{color:#daebe2;max-width:770px;margin:0 0 12px}header small{font-size:13px;letter-spacing:1.8px;color:#f1cc84;font-weight:670}h2{font-size:23px;line-height:1.25;margin:0 0 12px}a,summary{color:var(--mint);text-decoration:underline;text-decoration-thickness:1px;text-underline-offset:3px}header a{color:#ffdb91}header a+a{margin-left:22px}form{display:flex;gap:10px;flex-wrap:wrap;margin:23px 0 14px}input,select,button{background:white;min-width:0;border:1px solid #95afa2;color:var(--ink);font:inherit;font-size:16px;padding:11px;border-radius:6px;max-width:100%}input{flex:auto;min-width:205px}button,summary{cursor:pointer}output{display:block;color:var(--muted);font-size:15px;margin:8px 0}ul{list-style:none;margin:0;padding:0}li{padding:24px 0 22px 60px;position:relative;border-top:1px solid var(--line);break-inside:avoid}li:target{background:#f8f1d7}li[hidden]{display:none}.id{position:absolute;left:0;top:26px;font:600 17px ui-monospace,monospace;color:var(--mint);text-decoration:none}small.scope{display:block;font-size:14px;color:var(--muted);margin-bottom:6px}.badge{font-size:12px;letter-spacing:.7px;text-transform:uppercase;margin-right:12px;color:var(--mint);font-weight:700}.new{color:var(--gold)}dl{display:grid;grid-template-columns:92px 1fr;gap:7px;margin:0 0 13px}dt{font-weight:600;color:var(--muted)}dt.good{color:var(--mint)}dd{margin:0}dd:last-child{color:#704114}details{margin:8px 0}summary{font-size:15px}footer{font-size:14px;color:var(--muted);margin:12px 0 0}footer a{margin-right:16px}.shots{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(310px,100%),1fr));gap:12px;margin:15px 0}figure{margin:0}figure a{display:block}figcaption{font-size:14px}img{width:100%;display:block;border-radius:4px;margin:0 0 6px}nav{font-size:15px}#empty{padding:22px 0}main>footer{padding:16px 0 42px;border-top:1px solid var(--line)}@media(max-width:620px){main,.head{padding:0 18px}li{padding-left:0}.id{position:static;float:left;margin-right:10px;font-size:14px}h2{font-size:21px;clear:both}dl{display:block}dd{margin-bottom:9px}dd:last-child{margin-bottom:0}select{flex:1 1 100%}body{font-size:16px}header a{display:inline-block}header a+a{margin:4px 12px 0 0}nav{display:flex;gap:12px;flex-wrap:wrap;align-items:baseline}}
@media print{header,body{color:black;background:white}header p,header small{color:#333}header{padding:5px 0}nav,form,details,footer,output{display:none}li{padding-top:12px;padding-bottom:10px}body{font-size:11pt}h2{font-size:15pt}.id{top:14px}}
</style></head><body id="top"><header><div class="head"><small>CAVES OF OOO &nbsp; / &nbsp; DECEMBER 14–15, 2026</small>
<h1>102 player action fixes</h1><p>What used to get in the way, what changed, and an example for each. The numbers match the original list. Open any entry’s screenshots to see the game, or its playtest record for the exact setup and limits.</p>
<p><strong>1–82</strong> are in the fieldcraft-and-rest Mac build. <strong>83–102</strong> are newer changes on main. Some examples illustrate a choice. The linked records distinguish normal play, controlled setups and automated tests.</p>
<nav><a href="player-action-fixes.md">Plain bullet list</a><a href="#fix83" onclick="resetAll()">Jump to 83</a><a href="gallery.html">Full gallery</a></nav></div></header>
<main><form onsubmit="return false"><input id="q" type="search" aria-label="Find a fix" placeholder="Search by number, item or action"><select id="topic" aria-label="Topic"><option value="">All topics</option>''']
out.extend(f'<option>{e(g)}</option>' for g,_ in groups)
out.append('''</select><select id="build" aria-label="Build"><option value="">All builds</option><option value="mac">In the Mac build</option><option value="new">Newer on main</option></select><button type="button" onclick="resetAll()">Reset</button></form><output id="n" aria-live="polite">102 of 102 changes</output><p id="empty" hidden>No matching changes. Try another word or reset the filters.</p><ul>''')
md=['# Caves of Ooo · 102 player action fixes','','December 14–15, 2026. Each number matches the original list. Some examples illustrate choices. The playtest records linked in the HTML edition describe the exact setups and limits.','','## In the fieldcraft-and-rest Mac build','']
photos=0
for (i,k,t,p,record),(title,old,change,example) in zip(rows,cases):
 if i==83:md.extend(['## Newer on main, after the Mac build',''])
 md.extend([f'- **{i}. {title}**',f'  - **Before** — {old}',f'  - **Fix** — {change}',f'  - **Example** — {example}',''])
 assert Path(p).is_file()
 grabs=[];seen=set()
 for cap,file in re.findall(r'\[([^\]\n]*)\]\(([^)\n]*?\.png)\)',record):
  im=(Path(p).parent/file).resolve()
  if im in seen or not im.is_file() or im.parent!=Path(p).parent:continue
  seen.add(im);cap=re.sub('[*_\x60]','',cap)
  if not cap or len(cap)>145:cap=im.stem.replace('-',' ')
  grabs.append((im,cap))
 assert grabs,i
 stage,label=('mac','Mac build') if i<=82 else ('new','Newer on main')
 out.append(f'<li data-topic="{e(topics[i])}" data-build="{stage}" id="fix{i}"><a href="#fix{i}" class="id">#{i}</a><small class="scope"><span class="badge {stage}">{label}</span>{e(topics[i])}</small><h2>{e(title)}</h2><dl><dt>Before</dt><dd>{e(old)}</dd><dt class="good">Fix</dt><dd>{e(change)}</dd><dt>Example</dt><dd>{e(example)}</dd></dl><details><summary>View screenshots ({len(grabs)})</summary><div class="shots">')
 for im,cap in grabs:
  photos+=1
  out.append(f'<figure><a href="{im.as_uri()}" target="_blank"><img loading="lazy" src="{im.as_uri()}" alt="{e(cap)}"></a><figcaption>{e(cap)}</figcaption></figure>')
 out.append(f'</div></details><footer><a href="{Path(p).as_uri()}" target="_blank">Playtest record</a><a href="https://github.com/stevenrichter16/caves_of_ooo/commit/{k}" target="_blank">{k[:9]}</a><a href="#top">Back to top</a></footer></li>')
out.append('''</ul><footer>One entry per change to game code or content. Build records, test-only changes and checks that found no issue are excluded. The first entry is feee8d979. The Mac build ends at d6a71f6fe. The last entry is 3bf88b2c2. Screenshots and records open from the local project.</footer></main><script>
const find=id=>document.getElementById(id),q=find('q'),topic=find('topic'),build=find('build'),items=Array.from(document.querySelectorAll('li'));
function filter(){const s=q.value.trim().toLowerCase();let n=0;for(const row of items){const hit=/^#?[0-9]+$/.test(s)?row.id==='fix'+s.replace('#',''):s.split(/\s+/).every(term=>row.querySelector('h2').textContent.toLowerCase().includes(term)||row.querySelector('dl').textContent.toLowerCase().includes(term)||row.querySelector('footer').textContent.toLowerCase().includes(term));row.hidden=!hit||!!(topic.value&&row.dataset.topic!==topic.value)||!!(build.value&&row.dataset.build!==build.value);if(!row.hidden)n++}find('n').textContent=n+' of 102 changes';find('empty').hidden=n>0}
function resetAll(){q.value=topic.value=build.value='';filter()}q.oninput=filter;topic.onchange=build.onchange=filter;filter()
</script></body></html>''')
html=''.join(out)
assert html.count('<dt>Before</dt>')==html.count('<dt>Example</dt>')==html.count('>Fix</dt>')==102
assert html.count('data-build="mac"')==82 and html.count('data-build="new"')==20
Path('player-action-fixes.md').write_text('\n'.join(md))
Path('player-action-fixes.html').write_text(html)
print(len(rows),'fixes',photos,'linked shots',len(html),'characters')
