from pathlib import Path
from html import escape
import subprocess as sp
repo=Path.home()/'caves-of-ooo'
def git(*a):return sp.check_output(['git','-C',str(repo),*a],text=True)
def rows(r):
 return [x.split('|') for x in git('log','--reverse','--format=%H|%s',r,'--','Assets/Scripts','Assets/Resources/Content').splitlines()]
lines=rows('feee8d979^..3bf88b2c2')
build=rows('feee8d979^..d6a71f6fe')
assert len(lines)==102 and len(build)==82 and lines[:82]==build
groups=[
('Pack, storage and recovery',[2,3,5,6,8,11,15,17,18,31,45,49,69,70,75,85,96]),
('People, repairs and trade',[1,4,7,10,12,16,19,20,76]),
('Reading, travel and getting around',[9,24,36,51,52,58,60,61,62,64,66,78,87,92,95,97,100]),
('Water, rain and weather',[22,27,28,32,34,39,41,46,53,55,56,57,65,89,98,102]),
('Fire, food and portable light',[21,33,47,48,59,63,67,71,72,73,74,77,79,80,82,83,84,86,88,91]),
('Gathering, fishing, gardening and camp',[13,14,23,25,26,29,30,35,37,38,40,42,43,44,50,54,68,81,90,93,94,99,101])]
assert sorted(n for _,nums in groups for n in nums)==list(range(1,len(lines)+1))
import re
files=git('log','--reverse','--format=@%H','--name-only','feee8d979^..3bf88b2c2','--','Docs/Verification').split('@')
receipts={}
for group in files:
 if not group:continue
 k,*docs=group.splitlines()
 choices=[f for f in docs if f.endswith('/README.md')]
 if choices:receipts[k]=choices[0]
ids={n:True for _,a in groups for n in a}
h=['''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Caves of Ooo • Player action fixes</title>
<style>*{box-sizing:border-box}body{background:#071612;color:#edeee1;font:17px/1.45 system-ui;margin:0 auto;padding:32px 5vw 90px;max-width:1100px}a{color:#a2ddc3;text-underline-offset:3px}header{color:#ffd077;letter-spacing:2px;font-size:13px;font-weight:750}h1{font: bold clamp(32px,5vw,53px)/1.1 Georgia;margin:18px 0}h2{color:#f6ce81;font-size:24px;margin:40px 0 14px}p{max-width:780px;color:#c6d6cc}small,code{font-size:13px}div{display:flex;align-items:center;gap:12px;border-bottom:1px solid #284238;padding:13px 0}div span{flex:auto}div strong{color:#8dd5b0;min-width:65px;font-size:13px}div strong.new{color:#ffcf7d}nav,form{display:flex;flex-wrap:wrap;gap:9px;margin:18px 0}input,select,nav a{background:#142c25;color:#dcf2e4;border:1px solid #355749;padding:9px 12px;font:inherit;font-size:15px;border-radius:6px}input{flex:auto}div[hidden],section[hidden]{display:none}footer{margin-top:38px;color:#bbcfc3}@media(max-width:650px){div{flex-wrap:wrap;gap:7px}div span{width:100%;flex:auto;order:-1}body{font-size:16px}}</style>
<header>CAVES OF OOO &nbsp; / &nbsp; DEC 14–15, 2026</header><h1>What changed for players</h1>
<p>102 changes to the game since the first update to the player action audit on December 14. Each entry represents one change to game code or content. Some add an action, others explain a choice or fix its cost. Tests, build records and checks that found no problem are excluded.</p>
<p><b>82 in the Mac build</b> through the rest timing change. <b>20 newer changes on main</b> through the flask directions fix. This list describes the fieldcraft-and-rest build, which you may have to open separately from an older copy.</p>
<nav><a href="gallery.html">Playtest screenshots</a>''']
for i,(title,_) in enumerate(groups):h.append(f'<a href="#s{i}">{title}</a>')
h.append('''</nav><form onsubmit="return false"><input type=search id=q placeholder="Find a fix, e.g. campfire, basket, rental" aria-label="Search updates"><select aria-label="Filter by build" id=b><option value="">All changes</option><option value="mac">In the Mac build</option><option value="new">Newer on main</option></select></form><output id="count" aria-live="polite"></output>''')
for i,(title,nums) in enumerate(groups):
 h.append(f'<section id="s{i}"><h2>{title}</h2>')
 for n in nums:
  k,subject=lines[n-1]
  stage,label=('mac','Mac') if n<=82 else ('new','Newer')
  proof=f'<a href="{(repo/receipts[k]).as_uri()}"><small>Evidence</small></a>' if k in receipts else ''
  h.append(f'<div data-build="{stage}"><strong class="{stage}">{label}</strong><span>{escape(subject)}</span>{proof}<a href="https://github.com/stevenrichter16/caves_of_ooo/commit/{k}"><code>{k[:9]}</code></a></div>')
 h.append('</section>')
h.append('''<footer>The first entry is Wellmeet’s commission, feee8d979. The Mac build ends at d6a71f6fe. The final entry is 3bf88b2c2. Evidence links open local playtest records. The screenshot gallery also includes comparison shots and checks where the original behavior already worked.</footer><script>const q=document.querySelector('#q'),b=document.querySelector('#b');function filter(){let n=0;document.querySelectorAll('section').forEach(s=>{let m=0;s.querySelectorAll('div').forEach(d=>{d.hidden=!!((b.value&&d.dataset.build!==b.value)||!d.textContent.toLowerCase().includes(q.value.toLowerCase().trim()));if(!d.hidden)m++});s.hidden=m===0;n+=m});document.querySelector('#count').textContent=n+' of 102 changes'}q.oninput=filter;b.onchange=filter;filter()</script></html>''')
s=''.join(h);assert s.count('data-build="mac"')==82 and s.count('data-build="new"')==20
Path('player-action-fixes.html').write_text(s)
print('mac',len(build),'newer',len(lines)-len(build),'proofs',s.count('>Evidence<'),'broken',sum(not(repo/f).is_file() for f in receipts.values()))
