"""Build the offline screening page from the actual delivery folder.
Run python3 -B Review/gallery.py DELIVERY metadata.jsonl. Pictures and movies stay put.
"""
from html import escape
import json
from pathlib import Path
import sys

films=[
    ("Tour","A second walk","Four clearings","A 54-second tour at game speed with stereo sound. Four quick cuts at the wall skip the action menus."),
    ("Crossing","Into the fen","Grove → Tendril Fen","One continuous walk east from the compressed bank at 6.3 into the water at 7.3. No cuts."),
    ("Nave","Watch the floor","Grove","Stop near the spring. A gap high in the canopy moves from column to column."),
    ("Water","The broken image","Tendril Fen","The dark fork belongs to the water. A footfall opens it and the surface closes again."),
    ("Opening","Make a passage","Fruiting Wall","Four blows interrupt a run of shelves at the south bend. Walk through the opening and back."),
    ("Pocket","The last row","Composting Field","Climb beside the old rows, search a pocket for gold and return to the saved step."),
    ("Offering","The offering","A visit to the Choir","Watch the hand on the stalk before the offer, during the reply and after a reload."),
    ("Lash","Contact in the water","Night fight","Follow the hooked silhouette over the dark reflections. The hood and the point of contact share a narrow strip of water."),
    ("Bells","Past the warning","Night fight · seed 234","An approach under the bells. The hulk emerges from cover on the northern line.")
]
locations=[
    ("Grove","Grove","0.5","The long opening and the columns"),
    ("Fen","Tendril Fen","7.3","The root reflected in open water"),
    ("Wall","Fruiting Wall","3.9","The bend in the shelves"),
    ("Field","Composting Field","1.1","Work along the cart lane")
]
def seconds(length):
    m,s=divmod(round(length),60)
    return f"{m}:{s:02d}"

def page(destination,summary):
    folder=destination/"Walks"
    data={row["file"]:row for row in map(json.loads,summary.read_text().splitlines())}
    menu=[]
    for i,(name,title,place,description) in enumerate(films,1):
        slug=name+".mp4"
        if not (folder/slug).is_file() or data[slug]["fps"]!=60: raise ValueError(slug)
        current="true" if i==1 else "false"
        menu.append(f"""<li><button data-file="Walks/{slug}" data-text="{escape(description)}"
                      aria-controls="player" aria-current="{current}">
          <span class="counter">{i:02}</span>
          <span><span class="head">{escape(title)}</span><span class="place">{escape(place)}</span></span>
          <span class="clock">{seconds(data[slug]['seconds'])}</span>
        </button></li>""")
    pairs=[]
    for stem,name,site,title in locations:
        for hour in ("Day","Night"):
            for kind in ("Close","Comparisons"):
                if not (destination/kind/(stem+hour+".png")).is_file(): raise ValueError((kind,stem,hour))
        pairs.append(f"""<figure class="pair" data-stem="{stem}">
          <figcaption class="line"><div><span class="eyebrow">{name} / {site}</span>
            <h3>{title}</h3></div>
            <div class="linkrow"><a class="crop" href="Close/{stem}Day.png">Open crop</a>
            <a class="large" href="Comparisons/{stem}Day.png">Full HUD</a></div>
          </figcaption>
          <img loading="lazy" src="Close/{stem}Day.png" alt="{title} in daylight, earlier build on the left and new build on the right">
        </figure>""")
    body=f"""<!doctype html>
<html lang="en">
<head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<meta name="color-scheme" content="dark"><title>The Grovelands · A second walk</title>
<style>{STYLE}</style></head>
<body>
<header><div class="eyebrow">Caves of Ooo</div><nav><a href="#walk">Walks</a><a href="#pairs">Before &amp; after</a></nav></header>
<main>
<div class="intro" id="walk"><h1>The Grovelands</h1>
 <p>Watch the floor in the long aisle. When you reach the water, follow the shape that breaks underfoot.</p></div>
<div class="lead">
  <div class="watch"><video controls playsinline preload="metadata" id="player" src="Walks/Tour.mp4" poster="Walks/Porch.jpg" aria-label="A second walk"></video>
    <div class="caption line"><p id="caption" aria-live="polite">{films[0][-1]}</p>
    <a id="grab" href="Walks/Tour.mp4" download>Download MP4 ↓</a></div>
  </div>
  <ul id="playlist">{''.join(menu)}</ul>
</div>
<section id="pairs">
  <div class="sectionhead"><div><div class="eyebrow">Same route, same hour</div>
   <h2>Four clearings</h2><p>Earlier build on the left. New art on the right. Each pair uses the same unscaled crop. Open the full frame to see the HUD and both edges of the view.</p></div>
    <div class="switch" role="group" aria-label="Lighting"><button class="tab" data-hour="Day" aria-pressed="true">Day</button><button class="tab" data-hour="Night" aria-pressed="false">Night</button></div>
  </div>
  <div class="pairs">{''.join(pairs)}</div>
</section>
</main>
<footer><span class="eyebrow">Field notes</span><p class="note">Standalone Unity player · Flat16x24 · ordinary sight and HUD · default camera · 1920 × 1080 · 60 fps stereo replays. Seed 65 except the bells. Performance was measured separately, with the recorder off.</p></footer>
<script>{SCRIPT}</script></body></html>"""
    if not (folder/"Porch.jpg").is_file(): raise ValueError("Missing poster")
    (destination/"index.html").write_text(body)


STYLE="""
*{box-sizing:border-box}
:root{color-scheme:dark;--gold:#f5c279;--cream:#f2ead3;--mist:#a1b8ad;--soft:#7fc6aa;--moss:#193229;--line:#305145;--ash:#101f1a}
html{background:#0a1311;color:var(--cream);font:16px/1.5 -apple-system,BlinkMacSystemFont,system-ui,sans-serif}
body{max-width:1510px;padding:0 clamp(18px,4vw,68px);margin:auto}
a{color:inherit;text-decoration-color:var(--line);text-underline-offset:.27em}
a:hover,button:hover{color:white}
:focus-visible{outline:2px solid var(--gold);outline-offset:4px}
button{font:inherit;color:inherit;background:transparent;border:0;cursor:pointer}
header,nav,.line,.switch,.linkrow{display:flex;align-items:center;justify-content:space-between;gap:18px}
header{font-size:13px;padding:21px 0;border-bottom:1px solid var(--line);color:var(--mist)}
nav{gap:24px}
.eyebrow,.counter,.tab{font:600 12px/1.35 ui-monospace,SFMono-Regular,Menlo,monospace;letter-spacing:.09em;text-transform:uppercase}
.eyebrow{color:var(--soft)}
h1,h2,h3,p,figure,ul{margin:0}
h1,h2,h3{font-family:Georgia,'Times New Roman',serif;font-weight:400;letter-spacing:-.03em;line-height:1.08;text-wrap:balance}
h1{font-size:clamp(44px,5vw,78px)}
h2{font-size:clamp(32px,3.7vw,57px)}
h3{font-size:28px}
.intro,.sectionhead{display:flex;align-items:end;justify-content:space-between;gap:20px}
.intro{padding:38px 0 25px}
.intro p,.sectionhead p{max-width:34em;padding-bottom:5px;color:var(--mist);text-wrap:pretty}
.lead{display:grid;grid-template-columns:minmax(0,1fr) minmax(226px,26%);gap:28px}
.watch{min-width:0}
video{display:block;object-fit:contain;width:100%;aspect-ratio:16/9;background:#000;outline:1px solid var(--line);image-rendering:pixelated}
#playlist{list-style:none;padding:0;border-top:1px solid var(--line);display:flex;flex-direction:column}
#playlist li{flex:1;display:flex}
#playlist button{display:grid;grid-template-columns:2em 1fr auto;align-items:center;width:100%;gap:6px;padding:10px 12px 10px 4px;border-bottom:1px solid var(--line);text-align:left;background:transparent}
#playlist button:hover{background:var(--ash)}
#playlist button[aria-current=true]{background:var(--moss);color:var(--gold)}
#playlist button[aria-current=true] .counter{color:var(--gold)}
.counter{text-align:center;color:var(--mist)}
.clock{font:12px ui-monospace,SFMono-Regular,Menlo,monospace;color:var(--mist)}
.head{font:22px/1.16 Georgia,serif;letter-spacing:-.02em}
.place{display:block;color:var(--mist);font-size:12px;margin-top:3px}
.caption{min-height:95px;align-items:baseline;padding:15px 0;font-size:15px;color:var(--mist)}
.caption strong{color:var(--cream);font-weight:500}
.caption a{white-space:nowrap;color:var(--gold)}
section{padding:42px 0;border-top:1px solid var(--line)}
.sectionhead{margin-bottom:25px}
.sectionhead h2,.pair h3{margin-top:7px}
.switch{gap:0;border:1px solid var(--line)}
.tab{padding:10px 16px;color:var(--mist)}
.tab[aria-pressed=true]{background:var(--cream);color:var(--ash)}
.pairs{display:grid;gap:38px}
.pair figcaption{margin-bottom:12px;align-items:end}
.linkrow{font-size:14px;color:var(--soft);gap:20px}
.pair img{width:100%;display:block;image-rendering:pixelated;outline:1px solid var(--line)}
.note{font-size:14px;line-height:1.6;color:var(--mist);max-width:76ch;margin-top:10px}
footer{padding:24px 0 70px;border-top:1px solid var(--line);font-size:13px;color:var(--mist)}
@media(max-width:1040px){.intro,.sectionhead{align-items:start;flex-direction:column;gap:12px}.intro p,.sectionhead p{max-width:50em}.lead{grid-template-columns:1fr;gap:0}.caption{min-height:74px}#playlist{display:grid;grid-template-columns:1fr 1fr;column-gap:12px}.head{font-size:20px}}
@media(max-width:580px){nav{gap:10px}header{font-size:12px}.eyebrow{font-size:11px}#playlist{grid-template-columns:1fr}.caption,.pair figcaption{align-items:start;flex-direction:column;gap:6px}.intro{padding-top:24px}.caption{font-size:14px}.sectionhead{margin-bottom:16px}}
"""
SCRIPT="""
const playlist=document.getElementById('playlist')
const screenPlayer=document.getElementById('player')
function switchMovie(item){
 const current=playlist.querySelector('[aria-current="true"]')
 if(current===item){if(screenPlayer.paused)screenPlayer.play().catch(()=>{});return}
 if(current)current.setAttribute('aria-current','false')
 item.setAttribute('aria-current','true')
 screenPlayer.removeAttribute('poster')
 screenPlayer.src=item.dataset.file
 screenPlayer.setAttribute('aria-label',item.querySelector('.head').textContent)
 document.getElementById('grab').href=item.dataset.file
 document.getElementById('caption').textContent=item.dataset.text
 screenPlayer.play().catch(()=>{})
}
playlist.querySelectorAll('button').forEach(item=>item.addEventListener('click',()=>switchMovie(item)))
function setHour(time){
 document.querySelectorAll('[data-hour]').forEach(el=>el.setAttribute('aria-pressed',String(el.dataset.hour===time)))
 document.querySelectorAll('.pair').forEach(row=>{
  let shot=row.dataset.stem+time+'.png'
  let img=row.querySelector('img')
  img.src='Close/'+shot
  img.alt=row.querySelector('h3').textContent+' '+(time==="Day"?"in daylight":"at night")+', earlier build on the left and new build on the right'
  row.querySelector('.large').href='Comparisons/'+shot
  row.querySelector('.crop').href=img.src
 })
}
document.querySelectorAll('[data-hour]').forEach(button=>button.addEventListener('click',()=>setHour(button.dataset.hour)))
"""

if __name__=="__main__":
    page(Path(sys.argv[1]),Path(sys.argv[2]))
