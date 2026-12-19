#!/usr/bin/env python3
"""Build a searchable player that works from a local folder, including offline."""
import argparse
import json
from pathlib import Path

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("folder", type=Path)
folder = parser.parse_args().folder
volumes = {name: json.loads((folder / (name + ".json")).read_text())
           for name in ("Tools", "Magic")}
for rows in volumes.values():
    for row in rows:
        media = folder / "Clips" / (row["id"] + ".mp4")
        if not media.is_file():
            raise FileNotFoundError(media)

html = """<!DOCTYPE html>
<html lang="en">
<meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>Caves of Ooo · Field guide</title>
<link rel="icon" href="data:,">
<style>
:root{color-scheme:dark;--gold:#ffd68c;--green:#a2e4bf;--muted:#a7bac7;--line:#293949;--panel:#111c28}
*{box-sizing:border-box}
body{margin:0 auto;max-width:1460px;padding:clamp(16px,3vw,46px);background:#0a1019;color:#fff5dc;font:16px/1.45 system-ui,sans-serif}
header,footer,nav,.row{display:flex;gap:12px;align-items:center;flex-wrap:wrap}
header,footer,.row{justify-content:space-between}
header{padding-bottom:20px;border-bottom:1px solid var(--line)}
h1,h2,p{margin:0}
h1,h2{font:normal clamp(26px,3vw,40px)/1.15 Georgia,serif}
h2{font-size:clamp(23px,2vw,32px)}
small,dt,.tag{font:600 12px/1.6 ui-monospace,monospace;text-transform:uppercase;letter-spacing:.1em;color:var(--gold)}
a{color:var(--green);text-underline-offset:4px}
main{display:grid;grid-template-columns:minmax(0,1fr) minmax(270px,26%);gap:clamp(18px,3vw,40px);margin:24px 0}
video{display:block;width:100%;aspect-ratio:16/9;background:black;image-rendering:pixelated;outline:1px solid var(--line);margin:16px 0}
label,footer,#count{font-size:14px;color:var(--muted)}
button,input{border:1px solid var(--line);background:var(--panel);color:inherit;padding:10px 14px;font:inherit;border-radius:6px;cursor:pointer}
input[type=search]{display:block;cursor:text;width:100%;margin:12px 0}
input[type=checkbox]{accent-color:var(--green)}
button:hover,button[aria-pressed=true]{color:var(--gold);border-color:var(--gold)}
:focus-visible{outline:2px solid var(--green);outline-offset:2px}
#filters{display:flex;gap:6px}
#filters button{flex:1;font-size:15px}
#list{overflow:auto;max-height:62vh;scrollbar-color:#394858 var(--panel);margin-top:8px}
#list button{display:flex;align-items:baseline;text-align:left;gap:12px;width:100%;padding:11px;border:0;background:transparent;border-radius:0;border-bottom:1px solid var(--line)}
#list button:hover,#list button[aria-current=true]{background:#1b3040;color:var(--green)}
#list small{color:var(--muted);font-size:11px}
dl{display:grid;grid-template-columns:repeat(3,1fr);gap:18px;margin:18px 0 0}
dl div{padding-top:12px;border-top:1px solid var(--line)}
dd{margin:5px 0 0}
dl div:last-child dt{color:var(--green)}
footer{border-top:1px solid var(--line);padding-top:14px}
@media(max-width:820px){main{grid-template-columns:1fr}dl{grid-template-columns:1fr;gap:6px}dl div{display:grid;grid-template-columns:90px 1fr;padding:8px 0}dd{margin:0}#list{max-height:42vh}button{padding:8px 10px}}
</style>
<header>
 <div><small>Caves of Ooo</small><h1>Field guide</h1></div>
 <nav aria-label="Full movies"><a href="Tools.mp4">Tools · 6:00</a><a href="Magic.mp4">Magic · 6:06</a></nav>
</header>
<main>
 <section aria-label="Selected lesson">
  <div class="row"><div><div class="tag" id="tag"></div><h2 id="title"></h2></div>
   <nav aria-label="Step through clips"><button id="prev" aria-label="Previous clip">←</button><button id="next" aria-label="Next clip">→</button></nav>
  </div>
  <video id="movie" playsinline controls loop preload="auto" aria-label="Field demonstration"></video>
  <div class="row"><label><input type="checkbox" id="advance"> Play next automatically</label><a id="download" download>Save clip with sound ↓</a></div>
  <dl><div><dt>Prepare</dt><dd id="setup"></dd></div><div><dt>Action</dt><dd id="action"></dd></div><div><dt>Result</dt><dd id="result"></dd></div></dl>
 </section>
 <aside aria-label="Chapters">
  <div id="filters"><button>All</button><button>Tools</button><button>Magic</button></div>
  <input type="search" id="search" placeholder="Search by name, target or effect" aria-label="Search chapters">
  <div id="count" role="status"></div>
  <div id="list"></div>
 </aside>
</main>
<footer><span>Scripted Unity demonstrations · 6 seconds each · 1080p stereo</span><span>Use ← and → to browse</span></footer>
<script>
'use strict';
const data=__DATA__;
const rows=Object.entries(data).flatMap(([group,items])=>items.map((item,i)=>({...item,group,no:i+1})));
const el=id=>document.getElementById(id);
const movie=el('movie'),list=el('list'),filters=[...el('filters').children];
const pad=n=>String(n).padStart(2,'0');
let group='All',shown=rows,selected;
function render(){
 const query=el('search').value.trim().toLowerCase();
 shown=rows.filter(r=>(group==='All'||r.group===group)&&Object.values(r).join(' ').toLowerCase().includes(query));
 filters.forEach(b=>b.setAttribute('aria-pressed',b.textContent===group));
 el('count').textContent=shown.length ? shown.length+' of '+rows.length+' clips' : 'No matches. Try a different search.';
 list.replaceChildren(...shown.map(r=>{
  const button=document.createElement('button'),num=document.createElement('small');
  num.textContent=r.group[0]+pad(r.no);
  button.append(num,r.name);
  button.setAttribute('aria-current',r===selected);
  button.onclick=()=>select(r,true);
  return button;
 }));
 el('next').disabled=el('prev').disabled=!shown.length;
}
function select(row,play){
 if(!row)return;
 selected=row;
 el('title').textContent=row.name;
 el('tag').textContent=[row.group,pad(row.no),row.group==='Magic'?row.id.split('_')[0]:''].filter(Boolean).join(' · ');
 for(const key of ['setup','action','result'])el(key).textContent=row[key];
 el('download').href=movie.src='Clips/'+row.id+'.mp4';
 movie.setAttribute('aria-label',row.name);
 if(play)movie.play().catch(()=>{});
 Array.from(list.children).forEach((b,i)=>b.setAttribute('aria-current',shown[i]===row));
 const button=list.children[shown.indexOf(row)];
 if(button){
  const top=button.getBoundingClientRect().top-list.getBoundingClientRect().top;
  if(top<0||top+button.offsetHeight>list.clientHeight)list.scrollTop+=top-list.clientHeight/2;
 }
}
function step(dir){
 const i=shown.indexOf(selected);
 if(shown.length)select(shown[(i<0?(dir===1?0:shown.length-1):(i+dir+shown.length)%shown.length)],true);
}
filters.forEach(b=>b.onclick=()=>{group=b.textContent;render();list.scrollTop=0;if(shown.length&&!shown.includes(selected))select(shown[0],!movie.paused)});
el('search').oninput=()=>{render();list.scrollTop=0};
el('advance').onchange=()=>movie.loop=!el('advance').checked;
movie.onended=()=>{if(!movie.loop)step(1)};
el('next').onclick=()=>step(1);
el('prev').onclick=()=>step(-1);
document.addEventListener('keydown',event=>{
 if(event.target.matches('input,video')||event.altKey||event.ctrlKey||event.metaKey)return;
 if(['ArrowLeft','ArrowRight'].includes(event.key)){event.preventDefault();step(event.key==='ArrowLeft'?-1:1)}
});
render();
select(rows.find(r=>r.id===location.hash.slice(1))||rows[0],false);
</script>
</html>
"""
payload = json.dumps(volumes, ensure_ascii=True).replace("<", r"\u003c")
(folder / "index.html").write_text(html.replace("__DATA__", payload), encoding="utf-8")
