from collect import *
def known(w,ident,tag):
 d=approach(w,ident);n.step(w,'tap C;tap '+d+';wait 0.25');rows=n.snap(w,tag+'-contact')
 if 'chat' not in rows and any('everything here' in t for t in rows):
  n.pick(w,rows,'everything here');rows=n.snap(w,tag+'-pile');a=read(n.cur);bp=next(v[1] for v in a['entries'].values() if v[0]==ident);n.pick(w,rows,bp);rows=n.snap(w,tag+'-person')
 n.pick(w,rows,'chat');return waittalk(w,tag)
def buyunits(w,name,qty,tag):
 rows=n.snap(w,tag+'wares');items=[s for i,s in enumerate(rows[:-2]) if re.fullmatch('×[0-9]+',rows[i+1])]
 if name not in items:raise RuntimeError((name,items))
 j=items.index(name)
 if j:n.step(w,'rep '+str(j)+' Down')
 n.step(w,'tap Enter;wait 0.3');rows=n.snap(w,tag+'-quote');print('quantity/confirm',rows[-14:],flush=True)
 return rows
def take():
 w='oil-trip';start(w,'../StumpFoundingTrust20261214/return-to-kelmra')
 rows=known(w,'69310','kelmra');rows=chooseLine(w,rows,'something wrong','before-dim');print(rows,flush=True)
 rows=chooseLine(w,rows,"see to it",'job');close(w);n.archive(w,'oil-job')
 rows=known(w,'69310','kelmra-stock');rows=chooseLine(w,rows,'Trade','shelf');print('shelf',rows[:55],flush=True);buyunits(w,'pale-salt',2,'salt')
if __name__=='__main__':take()
