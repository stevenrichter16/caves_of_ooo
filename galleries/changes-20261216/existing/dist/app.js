'use strict';
const $=id=>document.getElementById(id);
const el=(tag,cls,text)=>{const e=document.createElement(tag);if(cls)e.className=cls;if(text!=null)e.textContent=text;return e};
const mobile=matchMedia('(max-width:900px)');
const normalize=s=>s.toLowerCase().replace(/[’']/g,'').replace(/[^a-z0-9]+/g,' ').trim();
const searchText=fixes.map(f=>normalize([f.title,f.topic,f.before,f.fix,f.example,f.ref,...f.pics.map(p=>p[1])].join(' ')));
const topicNames={'Gathering, fishing, gardening and camp':'Gathering & camp','Water, rain and weather':'Water & weather','Reading, travel and getting around':'Reading & travel','Fire, food and portable light':'Fire, food & light','Pack, storage and recovery':'Pack & storage','People, repairs and trade':'People & trade'};
for(const t of [...new Set(fixes.map(f=>f.topic))].sort())$('topic').add(new Option(topicNames[t]||t,t));
let period='dec16',current=103,photo=0,filtered=fixes,mode='reader',tiles=[],shown=0,photos=[],photoIndex=0,opener;
const inPeriod=f=>period==='all'||(period==='dec16'?f.id>102:f.id<=102);
const route=(id,idx=0)=>'#fix'+id+(idx?'-'+(idx+1):'')+(period==='all'?'-all':'');
const groupRoute=view=>'#'+view+(period==='all'?'':'-'+period);
const meta=f=>f.topic+(f.time?' · Dec 16, '+f.time+' CT':'');
const availability=f=>f.build==='mac'?'Included in the Dec 16 combat and recovery Mac build':'Tested in a private Mac build · On main, awaiting the next Mac release';
function renderList(){
 const label=period==='dec16'?'December 16':period==='earlier'?'December 14–15':'All changes';
 document.title=label+' · Caves of Ooo';
 $('listTitle').textContent=label;
 const included=filtered.filter(f=>f.build==='mac').length;
 const length=filtered.reduce((n,f)=>n+f.pics.length,0);
 $('listInfo').textContent=[included&&included+' in the Dec 16 combat and recovery Mac build',filtered.length>included&&(filtered.length-included)+' tested privately',length+(length===1?' screenshot':' screenshots')].filter(Boolean).join('  ·  ');
 const frag=document.createDocumentFragment();
 for(const f of filtered){
   const card=el('article','summaryCard'),top=el('div','cardmeta'),head=el('h2'),link=el('a',null,f.title);
   link.href=route(f.id);head.append(link);
   top.append(el('span',null,'#'+f.id+'   ·   '+meta(f)),el('span','status '+f.build,f.build==='mac'?'Mac build':'Private test'));
   const wrap=el('div','cardrow'),body=el('div','cardtext'),media=el('div','cardmedia');
   for(const [name,value] of [['Before',f.before],['Fix',f.fix],['Example',f.example]]){
     const p=el('p');p.append(el('strong',null,name+' '),document.createTextNode(value));body.append(p);
   }
   const i=f.lead||0,[src,caption]=f.pics[i],hero=el('a','tilepic'),img=new Image(),all=el('a','allpics','View fix and '+f.pics.length+(f.pics.length===1?' screenshot':' screenshots')+' ›');
   hero.href=src;img.alt=caption;img.src=src;img.loading='lazy';img.width=1280;img.height=800;
   hero.onclick=e=>{if(normalClick(e)){e.preventDefault();openSeries(f,i,hero)}};
   hero.append(img);all.href=route(f.id);
   media.append(hero,el('p',null,caption),all);wrap.append(body,media);card.append(top,head,wrap);frag.append(card);
 }
 $('listEntries').replaceChildren(frag)
}
function openSeries(f,i,opener){openPhoto(f.pics.map((p,n)=>({f,i:n,p})),i,opener)}
function filter(){
 const q=$('query').value.trim(),num=/^#?\d+$/.test(q)?Number(q.replace('#','')):null;
 const words=normalize(q).split(' '),topic=$('topic').value,build=$('build').value;
 const matches=fixes.filter(inPeriod);
 const topics=new Set(matches.map(f=>f.topic));
 for(const opt of $('topic').options)if(opt.value)opt.hidden=!topics.has(opt.value);
 for(const btn of document.querySelectorAll('[data-period]'))btn.setAttribute('aria-pressed',String(btn.dataset.period===period));
 $('build').querySelector('[value=new]').disabled=period==='earlier';
 filtered=matches.filter(f=>(!topic||f.topic===topic)&&(!build||build===f.build)&&(num===null?words.every(w=>searchText[f.id-1].includes(w)):num===f.id));
 $('reset').hidden=!(topic||q||build);
 $('count').textContent=filtered.length+' of '+matches.length+' fixes';
 $('items').replaceChildren(...filtered.map(f=>{
   const a=el('a','row');a.href=route(f.id);a.id='row'+f.id;
   a.append(el('span',null,'#'+f.id),document.createTextNode(f.title));
   return a;
 }));
}
function reset(){for(const i of ['query','topic','build'])$(i).value='';filter()}
function go(id,idx=0,view='reader',replace=false,scroll=true){
 const prev=current;
 current=id;photo=idx;mode=view;
 const loc=view==='reader'?route(id,idx):groupRoute(view);
 if(location.hash!==loc)history[replace?'replaceState':'pushState'](null,'',loc);
 render(prev!==current||scroll);if(scroll)window.scrollTo(0,0)
}
function filterChanged(){
 filter();
 if(filtered.length&&!filtered.some(f=>f.id===current)){current=filtered[0].id;photo=0}
 go(current,photo,mode,true,false);
 if(!document.body.classList.contains('locked'))window.scrollTo(0,0);
 $('items').scrollTop=0;
}
function paintPhoto(){
 const f=fixes[current-1],[src,cap]=f.pics[photo];
 $('picture').src=src;$('picture').alt=cap;$('big').href=src;
 $('caption').textContent=cap;$('photoCount').textContent=(photo+1)+' / '+f.pics.length;
 [...$('strip').children].forEach((b,i)=>b.setAttribute('aria-pressed',i===photo));
}
function changePhoto(idx){
 if(!fixes[current-1].pics[idx])return;
 photo=idx;paintPhoto();
 if(!$('lightbox').open)history.replaceState(null,'',route(current,photo));
}
function render(scroll){
 const f=fixes[current-1],gal=mode==='gallery',list=mode==='list',idx=filtered.indexOf(f),empty=!filtered.length;
 $('empty').hidden=!empty;$('entry').hidden=gal||list||empty;$('list').hidden=!list||empty;$('gallery').hidden=!gal||empty;
 $('readTab').href=route(current,photo);
 $('galleryTab').href=groupRoute('gallery');$('listTab').href=groupRoute('list');
 for(const [tab,view] of [['readTab','reader'],['galleryTab','gallery'],['listTab','list']]){
   if(view===mode)$(tab).setAttribute('aria-current','page');else $(tab).removeAttribute('aria-current');
 }
 $('position').textContent=gal||list?filtered.length+(filtered.length===1?' fix':' fixes'):empty?'':(idx+1)+' / '+filtered.length;
 document.querySelector('.step').hidden=gal||list||empty;$('previous').disabled=idx<1;$('next').disabled=idx>=filtered.length-1;
 const prior=document.querySelector('.row[aria-current]');
 if(prior)prior.removeAttribute('aria-current');
 const row=$('row'+current);
 if(row&&!gal&&!list){row.setAttribute('aria-current','page');if(scroll&&!mobile.matches)revealRow(row)}
 if(empty)return;
 document.title=(gal?'Screenshots':f.title)+' · Caves of Ooo';
 if(list){renderList();return}
 if(gal){
  tiles=filtered.flatMap(f=>f.pics.map((p,i)=>({f,i,p})));shown=0;
  $('shotCount').textContent=' · '+tiles.length+' '+(tiles.length===1?'image':'images');
  $('tiles').replaceChildren();addTiles();return
 }
 $('num').textContent='Fix #'+current;$('category').textContent=meta(f);
 for(const k of ['title','before','fix','example'])$(k).textContent=f[k];
 $('strip').hidden=f.pics.length<2;
 $('strip').replaceChildren(...f.pics.map(([src,cap],i)=>{
   const b=el('button','thumb'),img=new Image();img.alt='';img.src=src;b.append(img);
   b.setAttribute('aria-label','Screenshot '+(i+1)+'. '+cap);b.title=cap;b.onclick=()=>changePhoto(i);return b
 }));
 paintPhoto();
 $('buildText').textContent=availability(f);
 $('report').open=false;$('record').innerHTML=notes[f.id-1];$('record').append(el('p',null,'Game revision '+f.ref));
 const next=filtered[idx+1];
 $('another').hidden=!next;$('another').href=next?route(next.id):'#';
 $('another').textContent=next?'Next fix · '+next.title:'';
}
function addTiles(){
 const end=Math.min(shown+36,tiles.length),frag=document.createDocumentFragment();
 for(let j=shown;j<end;j++){
  const {f,i,p:[src,cap]}=tiles[j];
  const tile=el('div','tile'),a=el('a','tilepic'),img=new Image(),link=el('a','link','#'+f.id+' · '+f.title);
  img.loading='lazy';img.width=1280;img.height=800;img.src=src;img.alt=cap;a.href=src;
  a.onclick=e=>{if(!normalClick(e))return;e.preventDefault();openPhoto(tiles,j,a)};
  link.href=route(f.id,i);a.append(img);tile.append(a,el('p',null,cap),link);frag.append(tile)
 }
 $('tiles').append(frag);shown=end;$('more').hidden=shown===tiles.length
}
function revealRow(row){
 const parent=$('items'),rect=row.getBoundingClientRect(),pr=parent.getBoundingClientRect();
 if(rect.top<pr.top||rect.bottom>pr.bottom)parent.scrollTop+=rect.top-pr.top-40
}
function drawer(active){
 document.body.classList.toggle('locked',active);$('shade').hidden=!active;
 $('browse').setAttribute('aria-expanded',active);$('index').inert=mobile.matches&&!active;
 document.querySelector('main').inert=active;document.querySelector('header').inert=active;
 if(active){
  const row=$('row'+current);if(row)revealRow(row);
  $('query').focus({preventScroll:true})
 }else if(mobile.matches)$('browse').focus({preventScroll:true})
}
function step(n){const f=filtered[filtered.indexOf(fixes[current-1])+n];if(f)go(f.id)}
const singleHash=/^#fix(\d+)(?:-(\d+))?(-all)?$/;
const groupHash=/^#(list|gallery)(?:-(dec16|earlier))?$/;
function readHash(){
 const m=location.hash.match(singleHash),group=location.hash.match(groupHash);
 const id=m&&fixes[+m[1]-1]?+m[1]:null;
 const desired=group?(group[2]||'all'):id?(m[3]?'all':id<=102?'earlier':'dec16'):'dec16';
 if(period!==desired){period=desired;reset()}else filter();
 if(id&&!filtered.some(f=>f.id===id))reset();
 const selected=id||(filtered.some(f=>f.id===current)?current:filtered[0]?.id)||current;
 const i=id&&fixes[id-1].pics[+m[2]-1]?+m[2]-1:0;
 go(selected,i,group?group[1]:'reader',true)
}
function normalClick(e){return !e.metaKey&&!e.ctrlKey&&!e.altKey&&!e.shiftKey&&e.button===0}
document.addEventListener('click',e=>{
 const a=e.target.closest('a[href^="#"]');if(!a||!normalClick(e))return;
 e.preventDefault();if(document.body.classList.contains('locked'))drawer(false);
 const m=a.hash.match(singleHash),group=a.hash.match(groupHash);
 if(m){
  if(a.classList.contains('row')&&/^#?\d+$/.test($('query').value.trim())){$('query').value='';filter()}
  go(+m[1],m[2]?+m[2]-1:0)
 }else if(group)go(current,photo,group[1])
});
for(const button of document.querySelectorAll('[data-period]'))button.onclick=()=>{
 if(period===button.dataset.period)return;
 period=button.dataset.period;reset();$('items').scrollTop=0;go(filtered[0].id,0,mode)
};
$('previous').onclick=()=>step(-1);$('next').onclick=()=>step(1);
$('browse').onclick=()=>drawer(true);$('shade').onclick=$('dismiss').onclick=()=>drawer(false);
$('topic').onchange=$('build').onchange=$('query').oninput=filterChanged;
$('query').onkeydown=e=>{if(e.key==='Enter'&&filtered.length){$('row'+filtered[0].id).click();$('query').blur()}};
$('reset').onclick=$('emptyClear').onclick=()=>{reset();filterChanged()};
$('more').onclick=addTiles;
mobile.addEventListener('change',()=>drawer(false));
function display(index){
 if(!photos[index])return;photoIndex=index;
 const {f,i,p:[src,cap]}=photos[index];
 $('large').src=src;$('large').alt=cap;$('original').href=src;
 $('screenTitle').textContent='#'+f.id+' · '+f.title;$('screenCaption').textContent=cap;
 $('progress').textContent=(index+1)+' / '+photos.length;
 $('prevPhoto').disabled=index===0;$('nextPhoto').disabled=index===photos.length-1;
 zoom(false);if(mode==='reader')changePhoto(i)
}
function openPhoto(series,idx,button){
 photos=series;opener=button;
 if(!$('lightbox').open){
  history.pushState({show:true},'',location.href);document.body.classList.add('popping');$('lightbox').showModal();
 }
 display(idx)
}
function openCurrent(idx,button){
 const f=fixes[current-1];
 openPhoto(f.pics.map((p,i)=>({f,i,p})),idx,button)
}
function closePhoto(){
 if(!$('lightbox').open)return;
 $('lightbox').close();document.body.classList.remove('popping');
 if(mode==='reader')history.replaceState(null,'',route(current,photo));
 opener?.focus({preventScroll:true})
}
$('big').onclick=e=>{if(normalClick(e)){e.preventDefault();openCurrent(photo,$('big'))}};
$('record').onclick=e=>{const a=e.target.closest('a[data-src]');if(!a||!normalClick(e))return;const idx=fixes[current-1].pics.findIndex(p=>p[0]===a.dataset.src);if(idx>=0){e.preventDefault();openCurrent(idx,a)}};
function back(){if(history.state?.show)history.back();else closePhoto()}
$('lightbox').oncancel=e=>{e.preventDefault();back()};
$('close').onclick=back;$('prevPhoto').onclick=()=>display(photoIndex-1);$('nextPhoto').onclick=()=>display(photoIndex+1);
function zoom(on,pt){
 const s=$('stage'),rect=$('large').getBoundingClientRect();
 const k=Math.min(rect.width/1280,rect.height/800);
 const x=pt?(pt.clientX-rect.left-rect.width/2)/(k*1280)+.5:.5,y=pt?(pt.clientY-rect.top-rect.height/2)/(k*800)+.5:.5;
 s.classList.toggle('zoomed',on);$('zoom').textContent=on?'Zoom out':'Zoom in';
 s.scrollLeft=on?x*s.scrollWidth-s.clientWidth/2:0;
 s.scrollTop=on?y*s.scrollHeight-s.clientHeight/2:0
}
$('zoom').onclick=()=>zoom(!$('stage').classList.contains('zoomed'));
$('large').onclick=e=>zoom(!$('stage').classList.contains('zoomed'),e);
function swipe(node,move){
 let origin;
 node.addEventListener('touchstart',e=>{origin=e.touches.length===1?e.touches[0]:null},{passive:true});
 node.addEventListener('touchcancel',()=>{origin=null});
 node.addEventListener('touchend',e=>{
  if(!origin||e.touches.length||node.classList.contains('zoomed')||window.visualViewport?.scale>1)return;
  const dx=e.changedTouches[0].clientX-origin.clientX,dy=e.changedTouches[0].clientY-origin.clientY;origin=null;
  if(Math.abs(dx)>42&&Math.abs(dx)>2*Math.abs(dy)){if(e.cancelable)e.preventDefault();move(dx<0?1:-1)}
 },{passive:false})
}
swipe($('stage'),n=>display(photoIndex+n));swipe($('big'),n=>changePhoto(photo+n));
document.addEventListener('keydown',e=>{
 if(e.altKey||e.metaKey||e.ctrlKey)return;
 if(e.key==='Escape'&&document.body.classList.contains('locked')){drawer(false);return}
 if(e.target.matches('select,input')||document.body.classList.contains('locked'))return;
 const n=e.key==='ArrowLeft'?-1:e.key==='ArrowRight'?1:0;
 if(!n)return;
 if($('lightbox').open){if(!$('stage').classList.contains('zoomed')){e.preventDefault();display(photoIndex+n)}}
 else if(mode==='reader'&&filtered.length){e.preventDefault();changePhoto(photo+n)}
});
window.addEventListener('popstate',()=>{
 if($('lightbox').open){closePhoto();return}
 if(history.state?.show){history.replaceState(null,'',location.href);return}
 if(document.body.classList.contains('locked'))drawer(false);readHash()
});
$('index').inert=mobile.matches;
readHash();
