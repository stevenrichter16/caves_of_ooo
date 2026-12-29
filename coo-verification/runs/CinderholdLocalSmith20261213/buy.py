from pathlib import Path
import sys,runpy,json
r=Path(__file__).resolve().parent;sys.argv=['','buy']
h=runpy.run_path(str(r/'counter-shift.py'))
t=h['t'];moss=h['moss'];ore=h['ore'];keys=h['keys'];read=h['read'];archive=h['archive'];start=h['start']
assert (t/ore).exists() and not (t/moss).exists()
(t/ore).rename(r/'buy-ore-slot')
w='shop-purchase';start(w,r/'witness-after-store')
print(keys(w,'tap C;tap A;tap C;wait 2.3;tap C;wait 0.3;rep 18 Down;labels selected-sword')[-700:],flush=True)
state=(r/w/'selected-sword.labels.txt').read_text();assert 'flame-quenched long sword' in state.lower(),state[-1200:]
s=keys(w,'tap Tab;rep 10 Down;wait 0.2;labels sale')
print((r/w/'sale.labels.txt').read_text()[-390:],flush=True)
assert 'camp still' in (r/w/'sale.labels.txt').read_text().split('God Recipe Book')[-1]
s=keys(w,'tap Enter;wait 0.3;tap Y;wait 0.3;tap Tab;wait 0.2;labels ready-to-buy')
text=(r/w/'ready-to-buy.labels.txt').read_text()
print(text[-580:],flush=True);assert '60 drams' in text and 'flame-quenched long sword' in text.lower()
s=keys(w,'tap Enter;wait 0.35;tap Y;wait 0.35;tap Escape;wait 0.3')
archive(w,'bought-sword');a=read(r/'bought-sword');print('purchase',a,flush=True);assert a['money']==3 and any(i[0]=='30807' and i[2]=='2699' for i in a['rows'])
keys(w,'quit');w='purchase-return'
h['call']('start',w,str(r/'bought-sword'));s=keys(w,'wait 0.6;tap C;wait 1.1');assert 'hp=42 drams=3' in s;archive(w,'bought-continued');b=read(r/'bought-continued');assert a==b
keys(w,'quit');(r/'purchase.json').write_text(json.dumps(b,indent=2)+'\n');(t/moss).rename(r/'buy-moss-slot');(r/'buy-ore-slot').rename(t/ore)
