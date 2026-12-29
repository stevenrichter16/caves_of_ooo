from pathlib import Path
import json,shutil,html
G=Path(__file__).parent.resolve()
old=G/'original'
D=G/'existing/.sites-checkout/dist'
S=G/'site/dist'
def data(f): return json.loads(f.read_text().split(' = ',1)[1].strip().removesuffix(';'))
orig=data(D/'fixes.js')
assert len(orig)==102 and sum(len(f['pics']) for f in orig)==400
rows=data(S/'changes.js')
assert len(rows)==51 and rows[-1]['sha']=='9288fa630' and rows[28]['sha']=='d77ca9942'
new=[];notes=[]
for row in rows:
    i=row['id']+len(orig)
    images=[];idx=[]
    for n,(src,cap,w,h) in enumerate(row['pics'],1):
        target='screens/'+str(i)+'-'+str(n)+Path(src).suffix
        shutil.copyfile(S/src,D/target)
        images.append([target,cap])
        idx.append(f'<li><a href="{target}" data-src="{target}">{html.escape(cap)}</a></li>')
    notes.append('<h3>In the screenshots</h3><ol>'+''.join(idx)+'</ol>')
    new.append(dict(id=i,topic=row['topic'],title=row['title'],before=row['issue'],fix=row['fix'],example=row['example'],pics=images,lead=row['lead'],time=row['time'],ref=row['sha'],build='mac' if row['inApp'] else 'new'))
assert sum(len(f['pics']) for f in new)==238
def encode(x):return json.dumps(x,ensure_ascii=False,separators=(',',':'))
(D/'dec16.js').write_text("""// The December 16 Mac build includes the entire earlier journal.
for (const fix of fixes) fix.build='mac';
fixes.push(..."""+encode(new)+");\nnotes.push(..."+encode(notes)+");\n")
h=(old/'index.html').read_text()
h=h.replace("all 102 player action fixes","153 player action fixes").replace("400 screenshots","638 screenshots").replace('Dec 14–15, 2026','Dec 14–16, 2026')
h=h.replace('src="app.js"','src="dec16.js"></script><script defer src="app.js"')
h=h.replace('href="#fix1"','href="#fix103"').replace('Fixes <span>102</span>', 'Fixes <span>153</span>').replace('Screenshots <span>400</span>','Screenshots <span>638</span>')
h=h.replace('  <a id="galleryTab"', '''  <a id="listTab" href="#list-dec16"><svg viewBox="0 0 20 20" aria-hidden="true"><path d="M2 3h16v5H2zM2 12h16v5H2z"/></svg>List</a>
  <a id="galleryTab"''')
h=h.replace('  <div class="topline">','''  <div id="periods" role="group" aria-label="Journal dates">
   <button type="button" data-period="dec16">Dec 16 <span>51</span></button>
   <button type="button" data-period="earlier">Dec 14–15 <span>102</span></button>
   <button type="button" data-period="all">All dates <span>153</span></button>
  </div>
  <div class="topline">''')
h=h.replace('   <div id="items">','   <div id="items">')
h=h.replace('  <section id="gallery"', '''  <section id="list" hidden aria-label="List of matching changes">
   <h1 id="listTitle"></h1><p id="listInfo"></p><div id="listEntries"></div>
  </section>
  <section id="gallery"''')
h=h.replace('>Newer on main<','>Private tests<').replace('>What changed<','>What changed<')
(D/'index.html').write_text(h)
css=(old/'style.css').read_text()+(G/'add.css').read_text()
(D/'style.css').write_text(css)
a=(old/'app.js').read_text()
def sub(src,dst):
    global a
    assert a.count(src)==1,src
    a=a.replace(src,dst)
def piece(start,end,insert):
    global a
    i=a.index(start);j=a.index(end,i);a=a[:i]+insert+a[j:]
piece('for(const t of Object.keys(topicNames)','function filter(){',(G/'dates.part').read_text())
sub("filtered=fixes.filter(f=>","""const matches=fixes.filter(inPeriod);
 const topics=new Set(matches.map(f=>f.topic));
 for(const opt of $('topic').options)if(opt.value)opt.hidden=!topics.has(opt.value);
 for(const btn of document.querySelectorAll('[data-period]'))btn.setAttribute('aria-pressed',String(btn.dataset.period===period));
 $('build').querySelector('[value=new]').disabled=period==='earlier';
 filtered=matches.filter(f=>""")
sub("filtered.length+' of 102 fixes'","filtered.length+' of '+matches.length+' fixes'")
sub("const loc=view==='gallery'?'#gallery':route(id,idx);","const loc=view==='reader'?route(id,idx):groupRoute(view);")
sub("gal=mode==='gallery',idx=", "gal=mode==='gallery',list=mode==='list',idx=")
sub("$('entry').hidden=gal||empty;","$('entry').hidden=gal||list||empty;$('list').hidden=!list||empty;")
piece(" for(const tab of ['readTab','galleryTab'])"," $('position').textContent=", """ $('galleryTab').href=groupRoute('gallery');$('listTab').href=groupRoute('list');
 for(const [tab,view] of [['readTab','reader'],['galleryTab','gallery'],['listTab','list']]){
   if(view===mode)$(tab).setAttribute('aria-current','page');else $(tab).removeAttribute('aria-current');
 }
""")
sub("$('position').textContent=gal?","$('position').textContent=gal||list?")
sub("document.querySelector('.step').hidden=gal||empty","document.querySelector('.step').hidden=gal||list||empty")
sub("if(row&&!gal)","if(row&&!gal&&!list)")
sub(" if(gal){\n  tiles=", " if(list){renderList();return}\n if(gal){\n  tiles=")
sub("$('category').textContent=f.topic;","$('category').textContent=meta(f);")
piece(" $('buildText').textContent="," $('report').open", " $('buildText').textContent=availability(f);\n")
piece('function readHash(){', "$('previous').onclick=", (G/'navigation.part').read_text())
sub("if(mode==='reader')changePhoto(i)","if(mode==='reader')changePhoto(i)")
sub('filter();readHash();','readHash();')
(D/'app.js').write_text(a)
