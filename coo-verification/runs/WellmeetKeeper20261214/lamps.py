from light import *
def holdings(src):
 a=read(r/src);f=a['field_ref']
 return {i:(bp,f(b,'StackCount') or 1) for i,bp,b in a['entries'].values() if f(b,'InInventory')==a['pid'] and bp in ('GrimoireCopy','LanternOilRecipe','WardOil')}
def warden():
 w='repaired-watch';start(w,'../WardOil20261214/steady-continued')
 rows=known(w,'52928','greeting')
 assert 'reforge' not in ' '.join(rows).lower() and 'lantern is out' not in ' '.join(rows).lower(), rows
 rows=chooseLine(w,rows,'repair holding up','ask');print('warden',rows,flush=True)
 assert 'grimoire copy to keep' in ' '.join(rows).lower()
 capture(w,'advice');close(w);n.step(w,'quit')
def educate():
 w='teach-the-watch';start(w,'met-scribe');rows=known(w,'52928','teacher')
 assert 'reforge' not in ' '.join(rows).lower() and any('teach you' in x for x in rows)
 rows=chooseLine(w,rows,'teach you','lesson');print(rows,flush=True)
 rows=chooseLine(w,rows,'this copy','learned');print(rows,flush=True)
 close(w);n.archive(w,'trained-warden');n.step(w,'quit')
 before=holdings('met-scribe');after=holdings('trained-warden');print('before and after training',before,after,flush=True)
 assert before.pop('53069')[0]=='GrimoireCopy' and before==after
def unbound():
 w='quiet-road-lamp';start(w,'../WardOil20261214/dim-continued');d=approach(w,'69304');rows=n.cm(w,d,'contact')
 if not any(s=='examine' for s in rows):raise RuntimeError(rows)
 n.pick(w,rows,'examine');rows=n.snap(w,'description');print('other lantern',rows,flush=True);txt=' '.join(rows).lower()
 assert 'guarded lamp' in txt and 'warden' not in txt and 'lasting repair' not in txt and 'needs repair' not in txt
 close(w);n.step(w,'quit')
if __name__=='__main__':
 inspect('visible-before','lamp-before-at-post','52884','guttering')
 inspect('visible-steady','lamp-stable-at-post','52884','lasting repair')
 warden();educate();inspect('visible-trained','trained-warden','52884','warden knows how to maintain')
 unbound()
